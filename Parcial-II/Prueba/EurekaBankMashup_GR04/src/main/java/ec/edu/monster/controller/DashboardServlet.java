package ec.edu.monster.controller;

import ec.edu.monster.model.Cliente;
import ec.edu.monster.model.Conversion;
import ec.edu.monster.model.Cuenta;
import ec.edu.monster.model.Movimiento;
import ec.edu.monster.service.ClienteService;
import ec.edu.monster.service.ConversionService;
import ec.edu.monster.service.CuentaService;
import ec.edu.monster.service.MovimientoService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.util.List;

@WebServlet("/dashboard")
public class DashboardServlet extends HttpServlet {

    private final ClienteService clienteService = new ClienteService();
    private final CuentaService cuentaService = new CuentaService();
    private final MovimientoService movimientoService = new MovimientoService();
    private final ConversionService conversionService = new ConversionService();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        Long clienteId = (Long) session.getAttribute("clienteId");
        Cliente cliente = clienteService.obtenerPorId(clienteId);
        List<Cuenta> cuentas = cuentaService.listarPorCliente(clienteId);
        List<Movimiento> ultimosMovimientos = movimientoService.listarUltimosPorCliente(clienteId, 6);

        // Cuenta principal para el panel integrado Mashup (MySQL AWS RDS + Frankfurter API)
        Cuenta cuentaPrincipal = cuentas.stream()
                .filter(c -> "ACTIVA".equalsIgnoreCase(c.getEstado()))
                .findFirst()
                .orElse(cuentas.isEmpty() ? null : cuentas.get(0));

        String monedaDestino = request.getParameter("moneda");
        if (monedaDestino == null || !monedaDestino.trim().toUpperCase().matches("[A-Z]{3}")) {
            monedaDestino = "EUR";
        } else {
            monedaDestino = monedaDestino.trim().toUpperCase();
        }

        if (cuentaPrincipal != null) {
            try {
                Conversion conversionMashup = conversionService.convertirConDetalle(
                        cuentaPrincipal.getSaldo(),
                        cuentaPrincipal.getMoneda(),
                        monedaDestino
                );
                request.setAttribute("conversionMashup", conversionMashup);
            } catch (Exception e) {
                // Caso INT03: Si la API externa falla, se muestra el saldo MySQL con una advertencia controlada
                request.setAttribute(
                        "errorMashup",
                        "No fue posible obtener la tasa externa para " + monedaDestino + ": " + e.getMessage()
                );
            }
        }

        request.setAttribute("cliente", cliente);
        request.setAttribute("cuentas", cuentas);
        request.setAttribute("cuentaPrincipal", cuentaPrincipal);
        request.setAttribute("monedaDestino", monedaDestino);
        request.setAttribute("ultimosMovimientos", ultimosMovimientos);

        request.getRequestDispatcher("/WEB-INF/views/dashboard.jsp").forward(request, response);
    }
}
