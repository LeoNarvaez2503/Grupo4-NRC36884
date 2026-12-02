package ec.edu.monster.service;

import ec.edu.monster.config.JpaUtil;
import ec.edu.monster.model.CodigoQR;
import ec.edu.monster.model.Establecimiento;
import ec.edu.monster.repository.CodigoQRRepository;
import jakarta.persistence.EntityManager;
import java.time.LocalDateTime;
import java.util.List;
import java.util.UUID;

public class QRService {

    private static final String UUID_REGEX =
            "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}";

    private final CodigoQRRepository codigoQRRepository;

    public QRService() {
        this(new CodigoQRRepository());
    }

    public QRService(CodigoQRRepository codigoQRRepository) {
        this.codigoQRRepository = codigoQRRepository;
    }

    public Long generarCodigo(Long idEstablecimiento) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();

            Establecimiento establecimiento = em.find(Establecimiento.class, idEstablecimiento);
            if (establecimiento == null || !"ACTIVO".equalsIgnoreCase(establecimiento.getEstado())) {
                throw new IllegalArgumentException("Establecimiento no disponible");
            }

            CodigoQR qr = new CodigoQR();
            qr.setEstablecimiento(establecimiento);
            qr.setToken(UUID.randomUUID().toString());
            qr.setEstado("ACTIVO");

            em.persist(qr);
            em.getTransaction().commit();
            return qr.getIdQR();
        } catch (IllegalArgumentException e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw e;
        } catch (Exception e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw new RuntimeException("No se pudo generar el código QR", e);
        } finally {
            em.close();
        }
    }

    public CodigoQR validarYBuscarPorToken(String tokenRaw) {
        if (tokenRaw == null || tokenRaw.isBlank()) {
            throw new IllegalArgumentException("Debe proporcionar un token QR válido.");
        }
        String token = extraerToken(tokenRaw.trim());
        if (!token.matches(UUID_REGEX)) {
            throw new IllegalArgumentException("El formato del token QR no es válido.");
        }

        CodigoQR qr = codigoQRRepository.buscarPorToken(token);
        if (qr == null) {
            throw new IllegalArgumentException("El código QR no existe en EurekaBank.");
        }
        if (!"ACTIVO".equalsIgnoreCase(qr.getEstado())) {
            throw new IllegalArgumentException("El código QR se encuentra inactivo.");
        }
        if (qr.getFechaExpiracion() != null && qr.getFechaExpiracion().isBefore(LocalDateTime.now())) {
            throw new IllegalArgumentException("El código QR ha expirado.");
        }
        if (qr.getEstablecimiento() == null || !"ACTIVO".equalsIgnoreCase(qr.getEstablecimiento().getEstado())) {
            throw new IllegalArgumentException("El establecimiento comercial no está activo.");
        }
        return qr;
    }

    public CodigoQR buscarPorIdActivo(Long idQR) {
        CodigoQR qr = codigoQRRepository.buscarPorId(idQR);
        if (qr == null || !"ACTIVO".equalsIgnoreCase(qr.getEstado())) {
            return null;
        }
        if (qr.getFechaExpiracion() != null && qr.getFechaExpiracion().isBefore(LocalDateTime.now())) {
            return null;
        }
        return qr;
    }

    public List<CodigoQR> listarActivosVigentes() {
        return codigoQRRepository.listarActivosVigentes();
    }

    /**
     * Acepta tanto el contenido completo "EUREKABANK|PAY|<uuid>" como solo el "<uuid>".
     */
    public String extraerToken(String contenido) {
        if (contenido.startsWith("EUREKABANK|PAY|")) {
            return contenido.substring("EUREKABANK|PAY|".length()).trim();
        }
        return contenido.trim();
    }
}
