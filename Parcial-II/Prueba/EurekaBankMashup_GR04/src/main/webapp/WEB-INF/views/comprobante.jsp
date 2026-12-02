<%@ page contentType="text/html;charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="fmt" uri="jakarta.tags.fmt" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Comprobante de Pago QR - EurekaBank Monster (GR04)</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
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
                <p>Comprobante Electrónico de Pago QR</p>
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
        <a href="${pageContext.request.contextPath}/pagos/historial" class="active">Historial QR</a>
        <a href="${pageContext.request.contextPath}/agencias">Agencias y Rutas</a>
        <a href="${pageContext.request.contextPath}/logout" class="logout-link">Salir</a>
    </nav>

    <main>
        <section class="card mashup-card" style="max-width:720px;margin:0 auto;">
            <span class="mashup-badge"><span class="live-dot"></span> Comprobante Electrónico Verificado (AWS RDS)</span>
            <div class="section-header">
                <h2>Comprobante de Pago QR</h2>
                <span class="badge ${pago.estado == 'CONFIRMADO' ? 'badge-activa' : 'badge-inactiva'}">
                    <c:out value="${pago.estado}"/>
                </span>
            </div>

            <div class="metric-box accent-mike" style="margin-bottom:16px;">
                <div class="metric-label">Importe pagado</div>
                <div class="metric-value">
                    <c:out value="${pago.moneda}"/>
                    <fmt:formatNumber value="${pago.importe}" minFractionDigits="2" maxFractionDigits="2"/>
                </div>
                <div class="metric-sub">Referencia: <strong><c:out value="${pago.referencia}"/></strong></div>
            </div>

            <div class="table-responsive" style="margin-bottom:18px;">
                <table>
                    <tbody>
                        <tr><th>Institución</th><td>EurekaBank Monster &middot; Monsters University (GR04)</td></tr>
                        <tr><th>Referencia</th><td><strong><c:out value="${pago.referencia}"/></strong></td></tr>
                        <tr><th>Cliente</th><td><c:out value="${pago.cliente.nombreCompleto}"/></td></tr>
                        <tr><th>Cuenta de origen</th><td><c:out value="${pago.cuentaOrigen.numeroCuenta}"/> (<c:out value="${pago.cuentaOrigen.tipo}"/>)</td></tr>
                        <tr><th>Establecimiento</th><td><c:out value="${pago.establecimiento.nombre}"/></td></tr>
                        <tr><th>RUC del comercio</th><td><c:out value="${pago.establecimiento.ruc}"/></td></tr>
                        <tr><th>Tipo de operación</th><td>Pago QR</td></tr>
                        <tr><th>Estado</th><td><c:out value="${pago.estado}"/></td></tr>
                        <tr><th>Fecha y hora</th><td><c:out value="${pago.fechaPagoFormateada}"/></td></tr>
                    </tbody>
                </table>
            </div>

            <div class="actions-cell">
                <button type="button" onclick="window.print()">Imprimir comprobante</button>
                <a class="btn btn-mike" href="${pageContext.request.contextPath}/pago-qr">Nuevo pago QR</a>
                <a class="btn btn-secondary" href="${pageContext.request.contextPath}/pagos/historial">Ir al historial</a>
            </div>
        </section>
    </main>

    <footer class="mu-footer">
        <strong>Monsters University &middot; EurekaBank Monster</strong> &middot; Grupo 04 (GR04) &middot; ec.edu.monster
    </footer>
</div>
</body>
</html>
