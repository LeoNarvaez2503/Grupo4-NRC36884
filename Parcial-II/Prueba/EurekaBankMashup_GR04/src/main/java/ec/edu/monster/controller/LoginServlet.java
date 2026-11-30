package ec.edu.monster.controller;

import ec.edu.monster.model.Usuario;
import ec.edu.monster.service.ClienteService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.util.UUID;

@WebServlet("/login")
public class LoginServlet extends HttpServlet {

    private final ClienteService clienteService = new ClienteService();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session != null && session.getAttribute("clienteId") != null) {
            response.sendRedirect(request.getContextPath() + "/dashboard");
            return;
        }
        request.getRequestDispatcher("/WEB-INF/views/login.jsp").forward(request, response);
    }

    @Override
    protected void doPost(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        request.setCharacterEncoding("UTF-8");

        String username = request.getParameter("username");
        String password = request.getParameter("password");

        Usuario usuario = clienteService.autenticar(username, password);
        if (usuario == null) {
            request.setAttribute("error", "Credenciales inválidas o usuario inactivo.");
            request.setAttribute("usernamePrevio", username != null ? username.trim() : "");
            request.getRequestDispatcher("/WEB-INF/views/login.jsp").forward(request, response);
            return;
        }

        // Invalidar sesión previa (protección contra fijación de sesión)
        HttpSession sesionAnterior = request.getSession(false);
        if (sesionAnterior != null) {
            sesionAnterior.invalidate();
        }

        HttpSession nuevaSesion = request.getSession(true);
        nuevaSesion.setAttribute("clienteId", usuario.getCliente().getIdCliente());
        nuevaSesion.setAttribute("clienteNombre", usuario.getCliente().getNombreCompleto());
        nuevaSesion.setAttribute("username", usuario.getUsername());
        nuevaSesion.setAttribute("rol", usuario.getRol());
        nuevaSesion.setAttribute("csrfToken", UUID.randomUUID().toString());

        response.sendRedirect(request.getContextPath() + "/dashboard");
    }
}
