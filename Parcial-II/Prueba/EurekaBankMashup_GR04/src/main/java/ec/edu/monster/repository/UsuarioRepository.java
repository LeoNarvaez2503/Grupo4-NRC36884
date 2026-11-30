package ec.edu.monster.repository;

import ec.edu.monster.config.JpaUtil;
import ec.edu.monster.model.Usuario;
import jakarta.persistence.EntityManager;
import java.util.List;

public class UsuarioRepository {

    public Usuario buscarPorUsername(String username) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            List<Usuario> resultados = em.createQuery(
                    "SELECT u FROM Usuario u JOIN FETCH u.cliente WHERE u.username = :username",
                    Usuario.class
            )
            .setParameter("username", username)
            .getResultList();
            return resultados.isEmpty() ? null : resultados.get(0);
        } finally {
            em.close();
        }
    }
}
