package ec.edu.monster.repository;

import ec.edu.monster.config.JpaUtil;
import ec.edu.monster.model.Cliente;
import jakarta.persistence.EntityManager;
import java.util.List;

public class ClienteRepository {

    public Cliente buscarPorId(Long idCliente) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.find(Cliente.class, idCliente);
        } finally {
            em.close();
        }
    }

    public List<Cliente> listarTodos() {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery("SELECT c FROM Cliente c ORDER BY c.idCliente", Cliente.class)
                    .getResultList();
        } finally {
            em.close();
        }
    }
}
