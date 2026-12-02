package ec.edu.monster.controller;

import ec.edu.monster.model.CodigoQR;
import ec.edu.monster.model.Cuenta;
import ec.edu.monster.service.CuentaService;
import ec.edu.monster.service.QRService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.util.List;
import java.util.UUID;

@WebServlet("/pago/qr")
public class PagoQRServlet extends HttpServlet {

    private final QRService qrService = new QRService();
    private final CuentaService cuentaService = new CuentaService();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        String tokenParam = request.getParameter("token");
        CodigoQR qr;
        try {
            qr = qrService.validarYBuscarPorToken(tokenParam);
        } catch (IllegalArgumentException e) {
            session.setAttribute("flashPagoError", e.getMessage());
            response.sendRedirect(request.getContextPath() + "/pago-qr");
            return;
        }

        Long clienteId = (Long) session.getAttribute("clienteId");
        List<Cuenta> cuentasActivas = cuentaService.listarPorCliente(clienteId).stream()
                .filter(c -> "ACTIVA".equalsIgnoreCase(c.getEstado()))
                .toList();

        // Generar clave de idempotencia vinculada en el servidor a la sesión del cliente
        String claveIdempotencia = UUID.randomUUID().toString();
        session.setAttribute("pendingPagoIdempotency", claveIdempotencia);
        session.setAttribute("pendingPagoToken", qr.getToken());

        Object flashError = session.getAttribute("flashConfirmError");
        if (flashError != null) {
            request.setAttribute("mensajeError", flashError.toString());
            session.removeAttribute("flashConfirmError");
        }

        request.setAttribute("establecimiento", qr.getEstablecimiento());
        request.setAttribute("qr", qr);
        request.setAttribute("token", qr.getToken());
        request.setAttribute("cuentas", cuentasActivas);
        request.setAttribute("claveIdempotencia", claveIdempotencia);

        request.getRequestDispatcher("/WEB-INF/views/confirmar-pago.jsp").forward(request, response);
    }
}
