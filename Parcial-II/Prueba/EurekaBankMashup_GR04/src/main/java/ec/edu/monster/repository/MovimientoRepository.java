package ec.edu.monster.repository;

import ec.edu.monster.config.JpaUtil;
import ec.edu.monster.model.Movimiento;
import jakarta.persistence.EntityManager;
import java.util.List;

public class MovimientoRepository {

    public List<Movimiento> listarPorCuenta(Long idCuenta) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT m FROM Movimiento m WHERE m.cuenta.idCuenta = :id ORDER BY m.fecha DESC, m.idMovimiento DESC",
                    Movimiento.class
            )
            .setParameter("id", idCuenta)
            .getResultList();
        } finally {
            em.close();
        }
    }

    public List<Movimiento> listarUltimosPorCliente(Long idCliente, int limite) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT m FROM Movimiento m JOIN FETCH m.cuenta c WHERE c.cliente.idCliente = :id ORDER BY m.fecha DESC, m.idMovimiento DESC",
                    Movimiento.class
            )
            .setParameter("id", idCliente)
            .setMaxResults(limite)
            .getResultList();
        } finally {
            em.close();
        }
    }
}
