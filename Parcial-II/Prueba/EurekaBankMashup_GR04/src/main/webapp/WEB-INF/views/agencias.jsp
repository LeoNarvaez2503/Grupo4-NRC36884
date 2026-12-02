<%@ page contentType="text/html;charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Localizador de Agencias y Rutas - EurekaBank Monster (GR04)</title>
    <link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css">
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/mapa.css">
</head>
<body>
<div class="page-wrapper">
    <header class="mu-header">
        <div class="mu-brand-group">
            <img class="mu-crest" src="${pageContext.request.contextPath}/img/mu-crest.svg" alt="Escudo Monsters University">
            <div class="mu-brand-text">
                <h1>
                    EurekaBank Monster
                    <span class="mu-tag">Monsters University &middot; GR04</span>
                </h1>
                <p>Mashup de Geolocalización de Agencias y Mejor Ruta (MySQL AWS + Leaflet + OpenStreetMap + OSRM)</p>
            </div>
        </div>
        <div class="user-pill">
            <img src="${pageContext.request.contextPath}/img/sullivan.jpg" alt="James P. Sullivan">
            <span><c:out value="${sessionScope.clienteNombre}"/></span>
        </div>
    </header>

    <nav class="mu-nav">
        <a href="${pageContext.request.contextPath}/dashboard">Dashboard</a>
        <a href="${pageContext.request.contextPath}/cuentas">Cuentas MU</a>
        <a href="${pageContext.request.contextPath}/movimientos">Movimientos</a>
        <a href="${pageContext.request.contextPath}/conversion">Divisas</a>
        <a href="${pageContext.request.contextPath}/pago-qr">Pagos QR</a>
        <a href="${pageContext.request.contextPath}/pagos/historial">Historial QR</a>
        <a href="${pageContext.request.contextPath}/agencias" class="active">Agencias y Rutas</a>
        <a href="${pageContext.request.contextPath}/logout" class="logout-link">Salir</a>
    </nav>

    <main class="mapa-layout">
        <!-- Panel izquierdo de control -->
        <section class="card panel-mapa">
            <span class="mashup-badge"><span class="live-dot"></span> GPS + API /api/agencias + OSRM</span>
            <h2 style="margin:0 0 10px;color:var(--mu-navy-deep);">Buscar agencia MU</h2>

            <button type="button" id="btnUbicacion" class="btn-full">
                Obtener mi ubicación actual (GPS)
            </button>

            <div class="ubicacion-manual-box">
                <span class="muted" style="display:block;margin-bottom:6px;">
                    O haz clic en el mapa / elige un punto de referencia:
                </span>
                <div class="actions-cell">
                    <button type="button" class="btn btn-secondary btn-sm" data-preset-lat="-0.314500" data-preset-lng="-78.442500">ESPE Sangolquí</button>
                    <button type="button" class="btn btn-secondary btn-sm" data-preset-lat="-0.180653" data-preset-lng="-78.467834">Quito Centro-Norte</button>
                </div>
            </div>

            <p id="estadoUbicacion" class="estado-mapa">
                Esperando ubicación del cliente (use GPS, un punto de referencia o haga clic en el mapa)...
            </p>

            <label for="agencia">Seleccione una agencia bancaria:</label>
            <select id="agencia">
                <option value="">Seleccione una agencia</option>
            </select>

            <label for="criterio">Criterio para seleccionar la mejor ruta:</label>
            <select id="criterio">
                <option value="tiempo">Ruta más rápida (menor tiempo)</option>
                <option value="distancia">Ruta más corta (menor distancia)</option>
                <option value="equilibrada">Ruta equilibrada (tiempo + distancia)</option>
            </select>

            <button type="button" id="btnRutas" class="btn-mike btn-full">
                Calcular rutas con OSRM
            </button>

            <div id="datosAgencia" class="datos-agencia-box" style="display:none;"></div>

            <h3 style="margin:16px 0 8px;color:var(--mu-navy-deep);">Rutas disponibles</h3>
            <div id="resultadosRutas" class="muted">
                Seleccione su ubicación y una agencia para comparar alternativas.
            </div>

            <div id="instruccionesRuta"></div>
        </section>

        <!-- Mapa interactivo Leaflet + OpenStreetMap -->
        <section class="card mapa-card">
            <div id="map"></div>
        </section>
    </main>

    <footer class="mu-footer">
        <strong>Monsters University &middot; EurekaBank Monster</strong> &middot; Grupo 04 (GR04) &middot; OpenStreetMap + OSRM + AWS RDS
    </footer>
</div>

<script>
    window.EUREKA_CONTEXT_PATH = "${pageContext.request.contextPath}";
</script>
<script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
<script src="${pageContext.request.contextPath}/js/mapa.js"></script>
</body>
</html>
