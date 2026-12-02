package ec.edu.monster.repository;

import ec.edu.monster.config.JpaUtil;
import ec.edu.monster.model.CodigoQR;
import jakarta.persistence.EntityManager;
import java.util.List;

public class CodigoQRRepository {

    public CodigoQR buscarPorId(Long idQR) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            List<CodigoQR> res = em.createQuery(
                    "SELECT q FROM CodigoQR q JOIN FETCH q.establecimiento WHERE q.idQR = :id",
                    CodigoQR.class
            )
            .setParameter("id", idQR)
            .getResultList();
            return res.isEmpty() ? null : res.get(0);
        } finally {
            em.close();
        }
    }

    public CodigoQR buscarPorToken(String token) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            List<CodigoQR> res = em.createQuery(
                    "SELECT q FROM CodigoQR q JOIN FETCH q.establecimiento e JOIN FETCH e.cuentaReceptora WHERE q.token = :token",
                    CodigoQR.class
            )
            .setParameter("token", token)
            .getResultList();
            return res.isEmpty() ? null : res.get(0);
        } finally {
            em.close();
        }
    }

    public List<CodigoQR> listarActivosVigentes() {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT q FROM CodigoQR q JOIN FETCH q.establecimiento e "
                            + "WHERE q.estado = 'ACTIVO' AND e.estado = 'ACTIVO' "
                            + "AND (q.fechaExpiracion IS NULL OR q.fechaExpiracion > CURRENT_TIMESTAMP) "
                            + "ORDER BY e.nombre, q.idQR",
                    CodigoQR.class
            ).getResultList();
        } finally {
            em.close();
        }
    }
}
