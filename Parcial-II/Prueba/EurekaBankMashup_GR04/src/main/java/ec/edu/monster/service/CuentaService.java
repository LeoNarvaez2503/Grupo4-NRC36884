package ec.edu.monster.service;

import ec.edu.monster.config.JpaUtil;
import ec.edu.monster.model.Cuenta;
import ec.edu.monster.model.Movimiento;
import ec.edu.monster.repository.CuentaRepository;
import jakarta.persistence.EntityManager;
import jakarta.persistence.LockModeType;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.util.List;

public class CuentaService {

    private final CuentaRepository cuentaRepository;

    public CuentaService() {
        this(new CuentaRepository());
    }

    public CuentaService(CuentaRepository cuentaRepository) {
        this.cuentaRepository = cuentaRepository;
    }

    public List<Cuenta> listarPorCliente(Long idCliente) {
        return cuentaRepository.listarPorCliente(idCliente);
    }

    public Cuenta buscarPorId(Long idCuenta) {
        return cuentaRepository.buscarPorId(idCuenta);
    }

    public boolean perteneceAlCliente(Long idCuenta, Long idCliente) {
        if (idCuenta == null || idCliente == null) {
            return false;
        }
        return cuentaRepository.perteneceAlCliente(idCuenta, idCliente);
    }

    public void depositar(Long idCuenta, BigDecimal valor) {
        depositar(idCuenta, valor, "Depósito bancario");
    }

    public void depositar(Long idCuenta, BigDecimal valor, String descripcion) {
        validarValor(valor);
        BigDecimal monto = valor.setScale(2, RoundingMode.HALF_UP);
        String desc = (descripcion == null || descripcion.isBlank()) ? "Depósito bancario" : descripcion.trim();

        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();

            Cuenta cuenta = em.find(Cuenta.class, idCuenta, LockModeType.PESSIMISTIC_WRITE);
            validarCuenta(cuenta);

            BigDecimal nuevoSaldo = cuenta.getSaldo().add(monto);
            cuenta.setSaldo(nuevoSaldo);

            Movimiento movimiento = new Movimiento();
            movimiento.setCuenta(cuenta);
            movimiento.setTipo("DEPOSITO");
            movimiento.setValor(monto);
            movimiento.setDescripcion(desc);
            movimiento.setSaldoResultante(nuevoSaldo);

            em.persist(movimiento);
            em.getTransaction().commit();
        } catch (IllegalArgumentException e) {
            rollbackSeguro(em);
            throw e;
        } catch (Exception e) {
            rollbackSeguro(em);
            throw new RuntimeException("Error al realizar el depósito", e);
        } finally {
            em.close();
        }
    }

    public void retirar(Long idCuenta, BigDecimal valor) {
        retirar(idCuenta, valor, "Retiro bancario");
    }

    public void retirar(Long idCuenta, BigDecimal valor, String descripcion) {
        validarValor(valor);
        BigDecimal monto = valor.setScale(2, RoundingMode.HALF_UP);
        String desc = (descripcion == null || descripcion.isBlank()) ? "Retiro bancario" : descripcion.trim();

        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();

            Cuenta cuenta = em.find(Cuenta.class, idCuenta, LockModeType.PESSIMISTIC_WRITE);
            validarCuenta(cuenta);

            if (cuenta.getSaldo().compareTo(monto) < 0) {
                throw new IllegalArgumentException("Saldo insuficiente para realizar el retiro");
            }

            BigDecimal nuevoSaldo = cuenta.getSaldo().subtract(monto);
            cuenta.setSaldo(nuevoSaldo);

            Movimiento movimiento = new Movimiento();
            movimiento.setCuenta(cuenta);
            movimiento.setTipo("RETIRO");
            movimiento.setValor(monto);
            movimiento.setDescripcion(desc);
            movimiento.setSaldoResultante(nuevoSaldo);

            em.persist(movimiento);
            em.getTransaction().commit();
        } catch (IllegalArgumentException e) {
            rollbackSeguro(em);
            throw e;
        } catch (Exception e) {
            rollbackSeguro(em);
            throw new RuntimeException("Error al realizar el retiro", e);
        } finally {
            em.close();
        }
    }

    /**
     * Transfiere un monto entre dos cuentas de EurekaBank en una sola transacción ACID
     * con bloqueo pesimista ordenado por id_cuenta para evitar deadlocks.
     */
    public void transferir(Long idCuentaOrigen, String numeroCuentaDestino, BigDecimal valor, String descripcion) {
        validarValor(valor);
        if (idCuentaOrigen == null) {
            throw new IllegalArgumentException("La cuenta de origen es obligatoria");
        }
        if (numeroCuentaDestino == null || numeroCuentaDestino.isBlank()) {
            throw new IllegalArgumentException("Debe ingresar el número de cuenta de destino");
        }

        BigDecimal monto = valor.setScale(2, RoundingMode.HALF_UP);
        String destinoNum = numeroCuentaDestino.trim();
        String nota = (descripcion == null || descripcion.isBlank()) ? "" : " - " + descripcion.trim();

        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();

            Cuenta destinoRef = em.createQuery(
                    "SELECT c FROM Cuenta c WHERE c.numeroCuenta = :num",
                    Cuenta.class
            )
            .setParameter("num", destinoNum)
            .getResultStream()
            .findFirst()
            .orElse(null);

            if (destinoRef == null) {
                throw new IllegalArgumentException("La cuenta de destino no existe");
            }
            Long idCuentaDestino = destinoRef.getIdCuenta();
            if (idCuentaOrigen.equals(idCuentaDestino)) {
                throw new IllegalArgumentException("No se puede transferir a la misma cuenta");
            }

            Long primero = Math.min(idCuentaOrigen, idCuentaDestino);
            Long segundo = Math.max(idCuentaOrigen, idCuentaDestino);

            Cuenta c1 = em.find(Cuenta.class, primero, LockModeType.PESSIMISTIC_WRITE);
            Cuenta c2 = em.find(Cuenta.class, segundo, LockModeType.PESSIMISTIC_WRITE);

            Cuenta origen = idCuentaOrigen.equals(primero) ? c1 : c2;
            Cuenta destino = idCuentaDestino.equals(primero) ? c1 : c2;

            validarCuenta(origen);
            validarCuenta(destino);

            if (!origen.getMoneda().equalsIgnoreCase(destino.getMoneda())) {
                throw new IllegalArgumentException("Las monedas de las cuentas de origen y destino no coinciden");
            }
            if (origen.getSaldo().compareTo(monto) < 0) {
                throw new IllegalArgumentException("Saldo insuficiente para realizar la transferencia");
            }

            BigDecimal nuevoSaldoOrigen = origen.getSaldo().subtract(monto);
            BigDecimal nuevoSaldoDestino = destino.getSaldo().add(monto);
            origen.setSaldo(nuevoSaldoOrigen);
            destino.setSaldo(nuevoSaldoDestino);

            Movimiento salida = new Movimiento();
            salida.setCuenta(origen);
            salida.setTipo("TRANSFERENCIA_SALIDA");
            salida.setValor(monto);
            salida.setDescripcion("Transferencia a cuenta " + destino.getNumeroCuenta() + nota);
            salida.setSaldoResultante(nuevoSaldoOrigen);
            em.persist(salida);

            Movimiento entrada = new Movimiento();
            entrada.setCuenta(destino);
            entrada.setTipo("TRANSFERENCIA_ENTRADA");
            entrada.setValor(monto);
            entrada.setDescripcion("Transferencia desde cuenta " + origen.getNumeroCuenta() + nota);
            entrada.setSaldoResultante(nuevoSaldoDestino);
            em.persist(entrada);

            em.getTransaction().commit();
        } catch (IllegalArgumentException e) {
            rollbackSeguro(em);
            throw e;
        } catch (Exception e) {
            rollbackSeguro(em);
            throw new RuntimeException("Error al realizar la transferencia", e);
        } finally {
            em.close();
        }
    }

    private void rollbackSeguro(EntityManager em) {
        if (em.getTransaction().isActive()) {
            em.getTransaction().rollback();
        }
    }

    private void validarValor(BigDecimal valor) {
        if (valor == null || valor.compareTo(BigDecimal.ZERO) <= 0) {
            throw new IllegalArgumentException("El valor debe ser mayor que cero");
        }
    }

    private void validarCuenta(Cuenta cuenta) {
        if (cuenta == null) {
            throw new IllegalArgumentException("La cuenta no existe");
        }
        if (!"ACTIVA".equalsIgnoreCase(cuenta.getEstado())) {
            throw new IllegalArgumentException("La cuenta no está activa");
        }
    }
}
