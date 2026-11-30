package ec.edu.monster.controller;

import ec.edu.monster.model.Cuenta;
import ec.edu.monster.service.CuentaService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.util.List;

@WebServlet("/cuentas")
public class CuentaServlet extends HttpServlet {

    private final CuentaService cuentaService = new CuentaService();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        Long clienteId = (Long) session.getAttribute("clienteId");
        List<Cuenta> cuentas = cuentaService.listarPorCliente(clienteId);

        // Recuperar mensajes flash de operaciones previas (depósito/retiro)
        Object flashExito = session.getAttribute("flashExito");
        if (flashExito != null) {
            request.setAttribute("mensajeExito", flashExito.toString());
            session.removeAttribute("flashExito");
        }
        Object flashError = session.getAttribute("flashError");
        if (flashError != null) {
            request.setAttribute("mensajeError", flashError.toString());
            session.removeAttribute("flashError");
        }

        request.setAttribute("cuentas", cuentas);
        request.getRequestDispatcher("/WEB-INF/views/cuentas.jsp").forward(request, response);
    }
}
