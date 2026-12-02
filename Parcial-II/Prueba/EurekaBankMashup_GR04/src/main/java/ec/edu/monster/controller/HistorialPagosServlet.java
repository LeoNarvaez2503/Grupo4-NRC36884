package ec.edu.monster.controller;

import ec.edu.monster.model.Pago;
import ec.edu.monster.service.PagoService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.util.List;

@WebServlet("/pagos/historial")
public class HistorialPagosServlet extends HttpServlet {

    private final PagoService pagoService = new PagoService();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        Long idCliente = (Long) session.getAttribute("clienteId");
        List<Pago> pagos = pagoService.listarPorCliente(idCliente);

        Object flashExito = session.getAttribute("flashHistorialExito");
        if (flashExito != null) {
            request.setAttribute("mensajeExito", flashExito.toString());
            session.removeAttribute("flashHistorialExito");
        }
        Object flashError = session.getAttribute("flashHistorialError");
        if (flashError != null) {
            request.setAttribute("mensajeError", flashError.toString());
            session.removeAttribute("flashHistorialError");
        }

        request.setAttribute("pagos", pagos);
        request.getRequestDispatcher("/WEB-INF/views/historial-pagos.jsp").forward(request, response);
    }

    @Override
    protected void doPost(HttpServletRequest request, HttpServletResponse response)
            throws IOException {
        request.setCharacterEncoding("UTF-8");
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        String csrfSession = (String) session.getAttribute("csrfToken");
        String csrfForm = request.getParameter("csrfToken");
        if (csrfSession == null || !csrfSession.equals(csrfForm)) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN, "Token CSRF inválido");
            return;
        }

        String accion = request.getParameter("accion");
        String referencia = request.getParameter("referencia");
        Long idCliente = (Long) session.getAttribute("clienteId");

        if ("anular".equals(accion)) {
            try {
                pagoService.anularPago(referencia, idCliente);
                session.setAttribute("flashHistorialExito", "Pago " + referencia + " anulado y revertido correctamente.");
            } catch (SecurityException e) {
                response.sendError(HttpServletResponse.SC_FORBIDDEN, e.getMessage());
                return;
            } catch (IllegalArgumentException e) {
                session.setAttribute("flashHistorialError", e.getMessage());
            } catch (Exception e) {
                session.setAttribute("flashHistorialError", "No fue posible anular el pago.");
            }
        }
        response.sendRedirect(request.getContextPath() + "/pagos/historial");
    }
}
