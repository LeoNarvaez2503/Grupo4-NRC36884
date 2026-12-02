package ec.edu.monster.controller;

import com.google.gson.Gson;
import ec.edu.monster.model.AgenciaDTO;
import ec.edu.monster.service.AgenciaService;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.util.List;

/**
 * Servicio REST interno que expone las agencias bancarias activas en formato JSON (Parte 3).
 */
@WebServlet("/api/agencias")
public class AgenciaServlet extends HttpServlet {

    private final AgenciaService agenciaService = new AgenciaService();
    private final Gson gson = new Gson();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws IOException {
        response.setContentType("application/json");
        response.setCharacterEncoding("UTF-8");

        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.setStatus(HttpServletResponse.SC_UNAUTHORIZED);
            response.getWriter().write("{\"error\":\"Sesión requerida para consultar las agencias\"}");
            return;
        }

        try {
            List<AgenciaDTO> agencias = agenciaService.obtenerAgenciasDTO();
            response.setStatus(HttpServletResponse.SC_OK);
            gson.toJson(agencias, response.getWriter());
        } catch (Exception e) {
            getServletContext().log("Error al consultar agencias", e);
            response.setStatus(HttpServletResponse.SC_INTERNAL_SERVER_ERROR);
            response.getWriter().write("{\"error\":\"No fue posible consultar las agencias\"}");
        }
    }
}
