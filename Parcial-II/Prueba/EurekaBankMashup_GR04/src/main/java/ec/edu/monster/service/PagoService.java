package ec.edu.monster.service;

import ec.edu.monster.config.JpaUtil;
import ec.edu.monster.model.*;
import ec.edu.monster.repository.PagoRepository;
import jakarta.persistence.EntityManager;
import jakarta.persistence.LockModeType;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.time.LocalDateTime;
import java.util.List;
import java.util.UUID;

/**
 * Procesamiento transaccional ACID de pagos QR (RN01-RN12) y anulación auditada (RF21).
 */
public class PagoService {

    private final PagoRepository pagoRepository;

    public PagoService() {
        this(new PagoRepository());
    }

    public PagoService(PagoRepository pagoRepository) {
        this.pagoRepository = pagoRepository;
    }

    public List<Pago> listarPorCliente(Long idCliente) {
        return pagoRepository.listarPorCliente(idCliente);
    }

    public Pago obtenerComprobanteAutorizado(String referencia, Long idCliente) {
        if (referencia == null || referencia.isBlank() || idCliente == null) {
            return null;
        }
        return pagoRepository.buscarPorReferenciaYCliente(referencia.trim(), idCliente);
    }

    public String procesarPago(
            Long idCliente,
            Long idCuentaOrigen,
            String tokenQR,
            BigDecimal importe,
            String claveIdempotencia
    ) {
        validarImporte(importe);
        if (idCliente == null || idCuentaOrigen == null
                || tokenQR == null || tokenQR.isBlank()
                || claveIdempotencia == null || claveIdempotencia.isBlank()) {
            throw new IllegalArgumentException("Datos del pago incompletos");
        }

        BigDecimal monto = importe.setScale(2, RoundingMode.HALF_UP);
        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();

            // 1. Control de idempotencia (RN11)
            Pago pagoExistente = em.createQuery(
                    "SELECT p FROM Pago p WHERE p.claveIdempotencia = :clave",
                    Pago.class
            )
            .setParameter("clave", claveIdempotencia.trim())
            .getResultStream()
            .findFirst()
            .orElse(null);

            if (pagoExistente != null) {
                throw new IllegalStateException("La solicitud de pago ya fue procesada anteriormente");
            }

            // 2. Recuperar y validar el código QR y el establecimiento (RN02, RN03, RN04)
            CodigoQR qr = em.createQuery(
                    "SELECT q FROM CodigoQR q "
                            + "JOIN FETCH q.establecimiento e "
                            + "JOIN FETCH e.cuentaReceptora "
                            + "WHERE q.token = :token",
                    CodigoQR.class
            )
            .setParameter("token", tokenQR.trim())
            .getResultStream()
            .findFirst()
            .orElse(null);

            if (qr == null) {
                throw new IllegalArgumentException("Código QR no encontrado");
            }
            if (!"ACTIVO".equalsIgnoreCase(qr.getEstado())) {
                throw new IllegalArgumentException("Código QR inactivo");
            }
            if (qr.getFechaExpiracion() != null && qr.getFechaExpiracion().isBefore(LocalDateTime.now())) {
                throw new IllegalArgumentException("Código QR expirado");
            }

            Establecimiento comercio = qr.getEstablecimiento();
            if (comercio == null || !"ACTIVO".equalsIgnoreCase(comercio.getEstado())) {
                throw new IllegalArgumentException("Establecimiento comercial inactivo");
            }

            Long idCuentaDestino = comercio.getCuentaReceptora().getIdCuenta();

            // 3. Impedir pago a la misma cuenta
            if (idCuentaOrigen.equals(idCuentaDestino)) {
                throw new IllegalArgumentException("La cuenta de origen y destino no pueden ser iguales");
            }

            // 4. Bloquear ambas cuentas en orden ascendente para evitar deadlocks (RN12)
            Long primero = Math.min(idCuentaOrigen, idCuentaDestino);
            Long segundo = Math.max(idCuentaOrigen, idCuentaDestino);

            Cuenta cuentaPrimera = em.find(Cuenta.class, primero, LockModeType.PESSIMISTIC_WRITE);
            Cuenta cuentaSegunda = em.find(Cuenta.class, segundo, LockModeType.PESSIMISTIC_WRITE);

            Cuenta origen = idCuentaOrigen.equals(primero) ? cuentaPrimera : cuentaSegunda;
            Cuenta destino = idCuentaDestino.equals(primero) ? cuentaPrimera : cuentaSegunda;

            // 5. Validar cuentas y propiedad (RN05, RN06, RN07)
            if (origen == null || destino == null) {
                throw new IllegalArgumentException("No se encontraron las cuentas bancarias");
            }
            if (!origen.getCliente().getIdCliente().equals(idCliente)) {
                throw new SecurityException("La cuenta de origen no pertenece al cliente autenticado");
            }
            if (!"ACTIVA".equalsIgnoreCase(origen.getEstado())) {
                throw new IllegalArgumentException("La cuenta de origen está inactiva");
            }
            if (!"ACTIVA".equalsIgnoreCase(destino.getEstado())) {
                throw new IllegalArgumentException("La cuenta receptora del establecimiento está inactiva");
            }

            // 6. Verificar coincidencia de monedas (RN10)
            if (!origen.getMoneda().equalsIgnoreCase(destino.getMoneda())) {
                throw new IllegalArgumentException("Las monedas de las cuentas no coinciden");
            }
            if (!"USD".equalsIgnoreCase(origen.getMoneda())) {
                throw new IllegalArgumentException("Moneda no habilitada para pagos QR");
            }

            // 7. Verificar saldo disponible (RN09)
            if (origen.getSaldo().compareTo(monto) < 0) {
                throw new IllegalArgumentException("Saldo insuficiente para completar el pago QR");
            }

            // 8. Actualizar saldos
            BigDecimal saldoOrigen = origen.getSaldo().subtract(monto);
            BigDecimal saldoDestino = destino.getSaldo().add(monto);
            origen.setSaldo(saldoOrigen);
            destino.setSaldo(saldoDestino);

            // 9. Crear referencia única
            String referencia = "EB-" + UUID.randomUUID().toString().substring(0, 18).toUpperCase();

            // 10. Registrar pago
            Pago pago = new Pago();
            pago.setReferencia(referencia);
            pago.setCliente(em.getReference(Cliente.class, idCliente));
            pago.setCuentaOrigen(origen);
            pago.setEstablecimiento(comercio);
            pago.setCodigoQR(qr);
            pago.setImporte(monto);
            pago.setMoneda(origen.getMoneda());
            pago.setEstado("CONFIRMADO");
            pago.setClaveIdempotencia(claveIdempotencia.trim());
            pago.setFechaPago(LocalDateTime.now());
            em.persist(pago);

            // 11. Registrar débito al cliente
            Movimiento debito = new Movimiento();
            debito.setCuenta(origen);
            debito.setTipo("PAGO_QR_SALIDA");
            debito.setValor(monto);
            debito.setDescripcion("Pago QR a " + comercio.getNombre() + " (" + referencia + ")");
            debito.setSaldoResultante(saldoOrigen);
            em.persist(debito);

            // 12. Registrar crédito al comercio
            Movimiento credito = new Movimiento();
            credito.setCuenta(destino);
            credito.setTipo("PAGO_QR_ENTRADA");
            credito.setValor(monto);
            credito.setDescripcion("Pago QR recibido: " + referencia);
            credito.setSaldoResultante(saldoDestino);
            em.persist(credito);

            // 13. Confirmar toda la transacción atómicamente
            em.getTransaction().commit();
            return referencia;
        } catch (RuntimeException e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw e;
        } catch (Exception e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw new RuntimeException("Error interno al procesar el pago QR", e);
        } finally {
            em.close();
        }
    }

    /**
     * RF21: Anulación/reversión auditada de un pago QR confirmado perteneciente al cliente.
     */
    public void anularPago(String referencia, Long idCliente) {
        if (referencia == null || referencia.isBlank() || idCliente == null) {
            throw new IllegalArgumentException("Referencia de pago inválida");
        }

        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();

            Pago pago = em.createQuery(
                    "SELECT p FROM Pago p "
                            + "JOIN FETCH p.cuentaOrigen "
                            + "JOIN FETCH p.establecimiento e "
                            + "JOIN FETCH e.cuentaReceptora "
                            + "WHERE p.referencia = :ref",
                    Pago.class
            )
            .setParameter("ref", referencia.trim())
            .getResultStream()
            .findFirst()
            .orElse(null);

            if (pago == null) {
                throw new IllegalArgumentException("Pago no encontrado");
            }
            if (!pago.getCliente().getIdCliente().equals(idCliente)) {
                throw new SecurityException("No está autorizado para anular este pago");
            }
            if (!"CONFIRMADO".equalsIgnoreCase(pago.getEstado())) {
                throw new IllegalArgumentException("Solo se pueden anular pagos en estado CONFIRMADO");
            }

            Long idCuentaCliente = pago.getCuentaOrigen().getIdCuenta();
            Long idCuentaComercio = pago.getEstablecimiento().getCuentaReceptora().getIdCuenta();

            Long primero = Math.min(idCuentaCliente, idCuentaComercio);
            Long segundo = Math.max(idCuentaCliente, idCuentaComercio);

            Cuenta c1 = em.find(Cuenta.class, primero, LockModeType.PESSIMISTIC_WRITE);
            Cuenta c2 = em.find(Cuenta.class, segundo, LockModeType.PESSIMISTIC_WRITE);

            Cuenta ctaCliente = idCuentaCliente.equals(primero) ? c1 : c2;
            Cuenta ctaComercio = idCuentaComercio.equals(primero) ? c1 : c2;

            BigDecimal monto = pago.getImporte();
            if (ctaComercio.getSaldo().compareTo(monto) < 0) {
                throw new IllegalArgumentException("La cuenta del comercio no tiene saldo suficiente para revertir");
            }

            BigDecimal nuevoSaldoComercio = ctaComercio.getSaldo().subtract(monto);
            BigDecimal nuevoSaldoCliente = ctaCliente.getSaldo().add(monto);
            ctaComercio.setSaldo(nuevoSaldoComercio);
            ctaCliente.setSaldo(nuevoSaldoCliente);

            pago.setEstado("ANULADO");

            Movimiento revCliente = new Movimiento();
            revCliente.setCuenta(ctaCliente);
            revCliente.setTipo("REVERSO_PAGO_QR");
            revCliente.setValor(monto);
            revCliente.setDescripcion("Anulación pago QR " + pago.getReferencia());
            revCliente.setSaldoResultante(nuevoSaldoCliente);
            em.persist(revCliente);

            Movimiento revComercio = new Movimiento();
            revComercio.setCuenta(ctaComercio);
            revComercio.setTipo("REVERSO_PAGO_QR");
            revComercio.setValor(monto);
            revComercio.setDescripcion("Reverso débito pago QR " + pago.getReferencia());
            revComercio.setSaldoResultante(nuevoSaldoComercio);
            em.persist(revComercio);

            em.getTransaction().commit();
        } catch (RuntimeException e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw e;
        } finally {
            em.close();
        }
    }

    private void validarImporte(BigDecimal importe) {
        if (importe == null || importe.compareTo(BigDecimal.ZERO) <= 0 || importe.scale() > 2) {
            throw new IllegalArgumentException("Importe inválido: debe ser mayor que cero con máximo 2 decimales");
        }
    }
}
