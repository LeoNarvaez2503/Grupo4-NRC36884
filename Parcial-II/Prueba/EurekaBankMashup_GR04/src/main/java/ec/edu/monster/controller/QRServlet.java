package ec.edu.monster.controller;

import ec.edu.monster.integration.QRGenerator;
import ec.edu.monster.model.CodigoQR;
import ec.edu.monster.service.QRService;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;

@WebServlet("/qr/imagen")
public class QRServlet extends HttpServlet {

    private final QRService qrService = new QRService();
    private final QRGenerator qrGenerator = new QRGenerator();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN, "Debe iniciar sesión para consultar el código QR");
            return;
        }

        Long idQR;
        try {
            idQR = Long.valueOf(request.getParameter("id"));
        } catch (Exception e) {
            response.sendError(HttpServletResponse.SC_BAD_REQUEST, "Identificador de QR inválido");
            return;
        }

        CodigoQR qr = qrService.buscarPorIdActivo(idQR);
        if (qr == null) {
            response.sendError(HttpServletResponse.SC_NOT_FOUND, "Código QR no encontrado o inactivo");
            return;
        }

        byte[] imagen = qrGenerator.generarQR(qr.getContenidoQR());
        response.setContentType("image/png");
        response.setHeader("Cache-Control", "no-store");
        response.setContentLength(imagen.length);
        response.getOutputStream().write(imagen);
    }
}
