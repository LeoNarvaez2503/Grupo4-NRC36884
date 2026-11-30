package ec.edu.monster.controller;

import ec.edu.monster.model.Conversion;
import ec.edu.monster.model.Cuenta;
import ec.edu.monster.service.ConversionService;
import ec.edu.monster.service.CuentaService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.math.BigDecimal;
import java.util.List;

@WebServlet("/conversion")
public class ConversionServlet extends HttpServlet {

    private final ConversionService conversionService = new ConversionService();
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
        request.setAttribute("cuentas", cuentas);

        String importeParam = request.getParameter("importe");
        String origenParam = request.getParameter("origen");
        String destinoParam = request.getParameter("destino");

        if (importeParam != null && !importeParam.isBlank()) {
            request.setAttribute("importe", importeParam.trim());
        }
        if (origenParam != null && !origenParam.isBlank()) {
            request.setAttribute("origen", origenParam.trim().toUpperCase());
        }
        if (destinoParam != null && !destinoParam.isBlank()) {
            request.setAttribute("destino", destinoParam.trim().toUpperCase());
        }

        request.getRequestDispatcher("/WEB-INF/views/conversion.jsp").forward(request, response);
    }

    @Override
    protected void doPost(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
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

        Long clienteId = (Long) session.getAttribute("clienteId");
        request.setAttribute("cuentas", cuentaService.listarPorCliente(clienteId));

        String importeRaw = request.getParameter("importe");
        String origen = request.getParameter("origen");
        String destino = request.getParameter("destino");

        request.setAttribute("importe", importeRaw);
        request.setAttribute("origen", origen != null ? origen.trim().toUpperCase() : "USD");
        request.setAttribute("destino", destino != null ? destino.trim().toUpperCase() : "EUR");

        try {
            BigDecimal importe = new BigDecimal(importeRaw.trim());
            Conversion conversion = conversionService.convertirConDetalle(importe, origen, destino);

            request.setAttribute("conversion", conversion);
            request.setAttribute("resultado", conversion.getResultado());
            request.setAttribute("tasa", conversion.getTasa());
            request.setAttribute("fechaReferencia", conversion.getFechaReferencia());
        } catch (IllegalArgumentException e) {
            String msg = (e instanceof NumberFormatException)
                    ? "Ingrese un importe numérico válido."
                    : e.getMessage();
            request.setAttribute("errorConversion", msg);
        } catch (IllegalStateException e) {
            request.setAttribute("errorConversion", e.getMessage());
        } catch (Exception e) {
            request.setAttribute(
                    "errorConversion",
                    "No se pudo completar la conversión monetaria en este momento."
            );
        }

        request.getRequestDispatcher("/WEB-INF/views/conversion.jsp").forward(request, response);
    }
}
