<%@ page contentType="text/html;charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="fmt" uri="jakarta.tags.fmt" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Confirmar Pago QR - EurekaBank Monster (GR04)</title>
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
                <p>Confirmación y Autorización de Pago QR</p>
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
        <a href="${pageContext.request.contextPath}/pago-qr" class="active">Pagos QR</a>
        <a href="${pageContext.request.contextPath}/pagos/historial">Historial QR</a>
        <a href="${pageContext.request.contextPath}/agencias">Agencias y Rutas</a>
        <a href="${pageContext.request.contextPath}/logout" class="logout-link">Salir</a>
    </nav>

    <main>
        <c:if test="${not empty mensajeError}">
            <div class="alert alert-error"><c:out value="${mensajeError}"/></div>
        </c:if>

        <div class="grid-2">
            <!-- Datos verificados del establecimiento -->
            <section class="card">
                <span class="mashup-badge"><span class="live-dot"></span> Comercio verificado en MySQL</span>
                <div class="section-header">
                    <h2>Establecimiento receptor</h2>
                </div>
                <div style="display:flex;gap:16px;align-items:flex-start;flex-wrap:wrap;margin-bottom:14px;">
                    <img src="${pageContext.request.contextPath}/qr/imagen?id=${qr.idQR}"
                         alt="Código QR del comercio"
                         style="width:110px;height:110px;border:1px solid var(--border);border-radius:4px;padding:4px;background:#fff;">
                    <div style="flex:1;min-width:190px;">
                        <h3 style="margin:0 0 6px;color:var(--mu-navy-deep);">
                            <c:out value="${establecimiento.nombre}"/>
                        </h3>
                        <span class="badge badge-activa"><c:out value="${establecimiento.estado}"/></span>
                    </div>
                </div>
                <div class="table-responsive">
                    <table>
                        <tbody>
                            <tr><th>RUC</th><td><c:out value="${establecimiento.ruc}"/></td></tr>
                            <tr><th>Dirección</th><td><c:out value="${establecimiento.direccion}"/></td></tr>
                            <tr><th>Teléfono</th><td><c:out value="${establecimiento.telefono}"/></td></tr>
                            <tr><th>Correo</th><td><c:out value="${establecimiento.correo}"/></td></tr>
                        </tbody>
                    </table>
                </div>
            </section>

            <!-- Formulario de autorización de pago -->
            <section class="card mashup-card">
                <span class="mashup-badge"><span class="live-dot"></span> Transacción ACID + Idempotencia</span>
                <div class="section-header">
                    <h2>Autorizar pago</h2>
                </div>

                <form method="POST" action="${pageContext.request.contextPath}/pago/confirmar" data-validate-monto="true">
                    <input type="hidden" name="csrfToken" value="<c:out value='${sessionScope.csrfToken}'/>">
                    <input type="hidden" name="token" value="<c:out value='${token}'/>">
                    <input type="hidden" name="claveIdempotencia" value="<c:out value='${claveIdempotencia}'/>">

                    <label for="idCuenta">Cuenta bancaria de origen (USD)</label>
                    <select id="idCuenta" name="idCuenta" required>
                        <c:forEach var="cuenta" items="${cuentas}">
                            <option value="${cuenta.idCuenta}">
                                <c:out value="${cuenta.numeroCuenta}"/> - <c:out value="${cuenta.tipo}"/>
                                (<c:out value="${cuenta.moneda}"/> <fmt:formatNumber value="${cuenta.saldo}" minFractionDigits="2" maxFractionDigits="2"/>)
                            </option>
                        </c:forEach>
                    </select>

                    <label for="importe">Importe del pago (USD)</label>
                    <input type="number"
                           id="importe"
                           name="importe"
                           min="0.01"
                           max="9999999999999.99"
                           step="0.01"
                           placeholder="Ej. 45.50"
                           required>

                    <div class="alert alert-warning" style="margin-bottom:16px;">
                        Verifique el nombre del establecimiento y el importe en <strong>USD</strong> antes de autorizar.
                        El débito y crédito se ejecutarán atómicamente en una sola transacción.
                    </div>

                    <div class="actions-cell">
                        <button type="submit" class="btn-mike">Confirmar pago</button>
                        <a class="btn btn-secondary" href="${pageContext.request.contextPath}/pago-qr">Cancelar</a>
                    </div>
                </form>
            </section>
        </div>
    </main>

    <footer class="mu-footer">
        <strong>Monsters University &middot; EurekaBank Monster</strong> &middot; Grupo 04 (GR04) &middot; ec.edu.monster
    </footer>
</div>
<script src="${pageContext.request.contextPath}/js/app.js"></script>
</body>
</html>
