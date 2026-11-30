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
