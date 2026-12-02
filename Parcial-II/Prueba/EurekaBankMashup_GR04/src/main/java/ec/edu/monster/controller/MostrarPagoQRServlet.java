package ec.edu.monster.controller;

import ec.edu.monster.model.CodigoQR;
import ec.edu.monster.service.QRService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.util.List;

@WebServlet("/pago-qr")
public class MostrarPagoQRServlet extends HttpServlet {

    private final QRService qrService = new QRService();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        Object flashError = session.getAttribute("flashPagoError");
        if (flashError != null) {
            request.setAttribute("mensajeError", flashError.toString());
            session.removeAttribute("flashPagoError");
        }

        List<CodigoQR> codigosActivos = qrService.listarActivosVigentes();
        request.setAttribute("codigosActivos", codigosActivos);
        request.getRequestDispatcher("/WEB-INF/views/pago-qr.jsp").forward(request, response);
    }
}
