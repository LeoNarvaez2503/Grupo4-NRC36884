package ec.edu.monster.controller;

import ec.edu.monster.service.PagoService;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.math.BigDecimal;
import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;

@WebServlet("/pago/confirmar")
public class ConfirmarPagoServlet extends HttpServlet {

    private final PagoService pagoService = new PagoService();

    @Override
    protected void doPost(HttpServletRequest request, HttpServletResponse response)
            throws IOException {
        request.setCharacterEncoding("UTF-8");

        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        // Validación CSRF
        String csrfSession = (String) session.getAttribute("csrfToken");
        String csrfForm = request.getParameter("csrfToken");
        if (csrfSession == null || !csrfSession.equals(csrfForm)) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN, "Token CSRF inválido");
            return;
        }

        String token = request.getParameter("token");
        String clave = request.getParameter("claveIdempotencia");
        String pendingKey = (String) session.getAttribute("pendingPagoIdempotency");
        String pendingToken = (String) session.getAttribute("pendingPagoToken");

        // Verificar que la clave de idempotencia haya sido emitida por el servidor para esta sesión
        if (clave == null || !clave.matches("[0-9a-fA-F-]{36}")
                || pendingKey == null || !pendingKey.equals(clave)
                || pendingToken == null || !pendingToken.equals(token)) {
            session.setAttribute("flashPagoError", "Solicitud de pago expirada o ya procesada. Escanee o seleccione el comercio nuevamente.");
            response.sendRedirect(request.getContextPath() + "/pago-qr");
            return;
        }

        try {
            Long idCliente = (Long) session.getAttribute("clienteId");
            Long idCuenta = Long.valueOf(request.getParameter("idCuenta"));
            BigDecimal importe = new BigDecimal(request.getParameter("importe").trim());

            String referencia = pagoService.procesarPago(
                    idCliente,
                    idCuenta,
                    token,
                    importe,
                    clave
            );

            // Consumir la clave pendiente tras el éxito para evitar reenvíos accidentales
            session.removeAttribute("pendingPagoIdempotency");
            session.removeAttribute("pendingPagoToken");

            response.sendRedirect(
                    request.getContextPath() + "/pago/comprobante?referencia="
                            + URLEncoder.encode(referencia, StandardCharsets.UTF_8)
            );
        } catch (SecurityException e) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN, e.getMessage());
        } catch (IllegalArgumentException | IllegalStateException e) {
            String msg = (e instanceof NumberFormatException)
                    ? "Ingrese un importe numérico válido."
                    : e.getMessage();
            session.setAttribute("flashConfirmError", "Pago rechazado: " + msg);
            response.sendRedirect(
                    request.getContextPath() + "/pago/qr?token="
                            + URLEncoder.encode(token != null ? token : "", StandardCharsets.UTF_8)
            );
        } catch (Exception e) {
            session.setAttribute("flashConfirmError", "Error interno al procesar el pago QR.");
            response.sendRedirect(
                    request.getContextPath() + "/pago/qr?token="
                            + URLEncoder.encode(token != null ? token : "", StandardCharsets.UTF_8)
            );
        }
    }
}
