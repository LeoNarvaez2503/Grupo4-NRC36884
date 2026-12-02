package ec.edu.monster.controller;

import ec.edu.monster.model.Cuenta;
import ec.edu.monster.model.Movimiento;
import ec.edu.monster.service.CuentaService;
import ec.edu.monster.service.MovimientoService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.math.BigDecimal;
import java.util.List;

@WebServlet("/movimientos")
public class MovimientoServlet extends HttpServlet {

    private final CuentaService cuentaService = new CuentaService();
    private final MovimientoService movimientoService = new MovimientoService();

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
        if (cuentas.isEmpty()) {
            request.setAttribute("cuentas", cuentas);
            request.getRequestDispatcher("/WEB-INF/views/movimientos.jsp").forward(request, response);
            return;
        }

        Long idCuenta;
        String idCuentaParam = request.getParameter("idCuenta");
        if (idCuentaParam == null || idCuentaParam.isBlank()) {
            idCuenta = cuentas.get(0).getIdCuenta();
        } else {
            try {
                idCuenta = Long.valueOf(idCuentaParam);
            } catch (NumberFormatException e) {
                response.sendError(HttpServletResponse.SC_BAD_REQUEST, "Identificador de cuenta inválido");
                return;
            }
        }

        // Control de autorización: verificar que la cuenta pertenezca al cliente autenticado
        if (!cuentaService.perteneceAlCliente(idCuenta, clienteId)) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN, "No tiene permisos para consultar esta cuenta");
            return;
        }

        Cuenta cuentaSeleccionada = cuentaService.buscarPorId(idCuenta);
        List<Movimiento> movimientos = movimientoService.listarPorCuentaAutorizada(idCuenta, clienteId);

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
        request.setAttribute("cuentaSeleccionada", cuentaSeleccionada);
        request.setAttribute("movimientos", movimientos);
        request.getRequestDispatcher("/WEB-INF/views/movimientos.jsp").forward(request, response);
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

        // Validación CSRF
        String csrfSession = (String) session.getAttribute("csrfToken");
        String csrfForm = request.getParameter("csrfToken");
        if (csrfSession == null || !csrfSession.equals(csrfForm)) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN, "Token CSRF inválido");
            return;
        }

        String origenVista = request.getParameter("origenVista");
        String idCuentaParam = request.getParameter("idCuenta");

        try {
            Long idCuenta = Long.valueOf(idCuentaParam);
            Long clienteId = (Long) session.getAttribute("clienteId");
            String tipo = request.getParameter("tipo");
            String descripcion = request.getParameter("descripcion");
            BigDecimal valor = new BigDecimal(request.getParameter("valor").trim());

            if (!cuentaService.perteneceAlCliente(idCuenta, clienteId)) {
                response.sendError(HttpServletResponse.SC_FORBIDDEN, "La cuenta no pertenece al cliente autenticado");
                return;
            }

            if ("DEPOSITO".equals(tipo)) {
                cuentaService.depositar(idCuenta, valor, descripcion);
                session.setAttribute("flashExito", "Depósito registrado correctamente por " + valor + ".");
            } else if ("RETIRO".equals(tipo)) {
                cuentaService.retirar(idCuenta, valor, descripcion);
                session.setAttribute("flashExito", "Retiro registrado correctamente por " + valor + ".");
            } else if ("TRANSFERENCIA".equals(tipo)) {
                String numeroCuentaDestino = request.getParameter("numeroCuentaDestino");
                cuentaService.transferir(idCuenta, numeroCuentaDestino, valor, descripcion);
                session.setAttribute("flashExito",
                        "Transferencia registrada correctamente por " + valor
                                + " hacia la cuenta " + numeroCuentaDestino.trim() + ".");
            } else {
                throw new IllegalArgumentException("Tipo de movimiento inválido");
            }

            response.sendRedirect(construirRedireccion(request, origenVista, idCuenta, "exito"));
        } catch (IllegalArgumentException e) {
            // Corrección del taller: NumberFormatException hereda de IllegalArgumentException
            String detalle = (e instanceof NumberFormatException)
                    ? "Ingrese un valor numérico válido."
                    : e.getMessage();
            session.setAttribute("flashError", "Operación rechazada: " + detalle);
            Long idCuentaValido = intentarParsearLong(idCuentaParam);
            response.sendRedirect(construirRedireccion(request, origenVista, idCuentaValido, "error"));
        } catch (Exception e) {
            session.setAttribute("flashError", "Ocurrió un error interno al procesar la operación.");
            Long idCuentaValido = intentarParsearLong(idCuentaParam);
            response.sendRedirect(construirRedireccion(request, origenVista, idCuentaValido, "error"));
        }
    }

    private String construirRedireccion(HttpServletRequest request, String origenVista, Long idCuenta, String resultado) {
        if ("movimientos".equals(origenVista) && idCuenta != null) {
            return request.getContextPath() + "/movimientos?idCuenta=" + idCuenta + "&resultado=" + resultado;
        }
        return request.getContextPath() + "/cuentas?resultado=" + resultado;
    }

    private Long intentarParsearLong(String raw) {
        try {
            return raw != null ? Long.valueOf(raw) : null;
        } catch (NumberFormatException e) {
            return null;
        }
    }
}
