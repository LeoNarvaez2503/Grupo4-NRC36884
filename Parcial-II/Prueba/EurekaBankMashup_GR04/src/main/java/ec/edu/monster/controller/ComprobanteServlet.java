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

@WebServlet("/pago/comprobante")
public class ComprobanteServlet extends HttpServlet {

    private final PagoService pagoService = new PagoService();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        String referencia = request.getParameter("referencia");
        if (referencia == null || referencia.isBlank()) {
            response.sendError(HttpServletResponse.SC_BAD_REQUEST, "Referencia requerida");
            return;
        }

        Long clienteId = (Long) session.getAttribute("clienteId");
        Pago pago = pagoService.obtenerComprobanteAutorizado(referencia, clienteId);
        if (pago == null) {
            // QR16: Denegar acceso si el comprobante no existe o pertenece a otro cliente
            response.sendError(HttpServletResponse.SC_FORBIDDEN, "No tiene permisos para consultar este comprobante");
            return;
        }

        request.setAttribute("pago", pago);
        request.getRequestDispatcher("/WEB-INF/views/comprobante.jsp").forward(request, response);
    }
}
