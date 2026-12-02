package ec.edu.monster.service;

import ec.edu.monster.model.Agencia;
import ec.edu.monster.model.AgenciaDTO;
import ec.edu.monster.repository.AgenciaRepository;
import java.util.List;

/**
 * Reglas de negocio de localización de agencias: solo activas y con coordenadas geográficas válidas.
 */
public class AgenciaService {

    private final AgenciaRepository repository;

    public AgenciaService() {
        this(new AgenciaRepository());
    }

    public AgenciaService(AgenciaRepository repository) {
        this.repository = repository;
    }

    public List<Agencia> obtenerAgenciasDisponibles() {
        List<Agencia> agencias = repository.listarAgenciasActivas();
        return agencias.stream()
                .filter(a -> a.getLatitud() != null && a.getLongitud() != null)
                .filter(a -> a.getLatitud().doubleValue() >= -90.0 && a.getLatitud().doubleValue() <= 90.0)
                .filter(a -> a.getLongitud().doubleValue() >= -180.0 && a.getLongitud().doubleValue() <= 180.0)
                .toList();
    }

    public List<AgenciaDTO> obtenerAgenciasDTO() {
        return obtenerAgenciasDisponibles().stream()
                .map(AgenciaDTO::new)
                .toList();
    }
}
