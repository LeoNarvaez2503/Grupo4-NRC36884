package ec.edu.monster.service;

import ec.edu.monster.model.Cliente;
import ec.edu.monster.model.Usuario;
import ec.edu.monster.repository.ClienteRepository;
import ec.edu.monster.repository.UsuarioRepository;
import org.mindrot.jbcrypt.BCrypt;

public class ClienteService {

    private final ClienteRepository clienteRepository;
    private final UsuarioRepository usuarioRepository;

    public ClienteService() {
        this(new ClienteRepository(), new UsuarioRepository());
    }

    public ClienteService(ClienteRepository clienteRepository, UsuarioRepository usuarioRepository) {
        this.clienteRepository = clienteRepository;
        this.usuarioRepository = usuarioRepository;
    }

    public Cliente obtenerPorId(Long idCliente) {
        if (idCliente == null) {
            return null;
        }
        return clienteRepository.buscarPorId(idCliente);
    }

    /**
     * Valida las credenciales contra la tabla usuarios comprobando coincidencia exacta
     * de mayúsculas/minúsculas (ej. MONSTER / MONSTER9), estado activo y hash BCrypt.
     * Devuelve el Usuario (con su Cliente cargado) si es válido, o null si falla.
     */
    public Usuario autenticar(String username, String password) {
        if (username == null || username.isBlank() || password == null || password.isEmpty()) {
            return null;
        }

        String usuarioIngresado = username.trim();
        Usuario usuario = usuarioRepository.buscarPorUsername(usuarioIngresado);
        if (usuario == null || !usuario.isActivo()) {
            return null;
        }

        // Respetar mayúsculas/minúsculas exactas (MySQL utf8mb4_unicode_ci es case-insensitive)
        if (!usuarioIngresado.equals(usuario.getUsername())) {
            return null;
        }

        try {
            boolean credencialesValidas = BCrypt.checkpw(password, usuario.getPasswordHash());
            return credencialesValidas ? usuario : null;
        } catch (IllegalArgumentException e) {
            return null;
        }
    }
}
