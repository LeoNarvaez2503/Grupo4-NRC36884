package ec.edu.monster.repository;

import ec.edu.monster.config.JpaUtil;
import ec.edu.monster.model.Pago;
import jakarta.persistence.EntityManager;
import java.util.List;

public class PagoRepository {

    public List<Pago> listarPorCliente(Long idCliente) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT p FROM Pago p "
                            + "JOIN FETCH p.establecimiento "
                            + "JOIN FETCH p.cuentaOrigen "
                            + "WHERE p.cliente.idCliente = :id "
                            + "ORDER BY p.fechaPago DESC, p.idPago DESC",
                    Pago.class
            )
            .setParameter("id", idCliente)
            .getResultList();
        } finally {
            em.close();
        }
    }

    public Pago buscarPorReferenciaYCliente(String referencia, Long idCliente) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            List<Pago> res = em.createQuery(
                    "SELECT p FROM Pago p "
                            + "JOIN FETCH p.cliente "
                            + "JOIN FETCH p.establecimiento "
                            + "JOIN FETCH p.cuentaOrigen "
                            + "WHERE p.referencia = :referencia "
                            + "AND p.cliente.idCliente = :cliente",
                    Pago.class
            )
            .setParameter("referencia", referencia)
            .setParameter("cliente", idCliente)
            .getResultList();
            return res.isEmpty() ? null : res.get(0);
        } finally {
            em.close();
        }
    }
}
