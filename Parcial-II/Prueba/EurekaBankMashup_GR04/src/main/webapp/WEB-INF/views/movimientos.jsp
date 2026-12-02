<%@ page contentType="text/html;charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="fmt" uri="jakarta.tags.fmt" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Movimientos - EurekaBank Monster (GR04)</title>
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
                <p>Libro de Auditoría del Campus &middot; Historial de movimientos financieros</p>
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
        <a href="${pageContext.request.contextPath}/movimientos" class="active">Movimientos</a>
        <a href="${pageContext.request.contextPath}/conversion">Divisas</a>
        <a href="${pageContext.request.contextPath}/pago-qr">Pagos QR</a>
        <a href="${pageContext.request.contextPath}/pagos/historial">Historial QR</a>
        <a href="${pageContext.request.contextPath}/agencias">Agencias y Rutas</a>
        <a href="${pageContext.request.contextPath}/logout" class="logout-link">Salir</a>
    </nav>

    <main>
        <c:if test="${not empty mensajeExito}">
            <div class="alert alert-success"><c:out value="${mensajeExito}"/></div>
        </c:if>
        <c:if test="${not empty mensajeError}">
            <div class="alert alert-error"><c:out value="${mensajeError}"/></div>
        </c:if>

        <c:if test="${not empty cuentaSeleccionada}">
            <section class="card mashup-card">
                <div class="section-header">
                    <div>
                        <span class="mashup-badge"><span class="live-dot"></span> Estado de Cuenta MU</span>
                        <h2>Cuenta <c:out value="${cuentaSeleccionada.numeroCuenta}"/></h2>
                        <p class="muted" style="margin:4px 0 0;">
                            Tipo: <strong><c:out value="${cuentaSeleccionada.tipo}"/></strong> &middot;
                            Estado:
                            <span class="badge ${cuentaSeleccionada.estado == 'ACTIVA' ? 'badge-activa' : 'badge-inactiva'}">
                                <c:out value="${cuentaSeleccionada.estado}"/>
                            </span>
                        </p>
                    </div>

                    <form method="GET" action="${pageContext.request.contextPath}/movimientos" class="inline-form">
                        <label for="selectorCuenta" style="margin:0;">Cambiar cuenta:</label>
                        <select id="selectorCuenta" name="idCuenta" onchange="this.form.submit()">
                            <c:forEach var="cta" items="${cuentas}">
                                <option value="${cta.idCuenta}" ${cta.idCuenta == cuentaSeleccionada.idCuenta ? 'selected' : ''}>
                                    <c:out value="${cta.numeroCuenta}"/> (<c:out value="${cta.tipo}"/> - <c:out value="${cta.estado}"/>)
                                </option>
                            </c:forEach>
                        </select>
                    </form>
                </div>

                <div class="grid-3">
                    <div class="metric-box accent-blue">
                        <div class="metric-label">Saldo disponible</div>
                        <div class="metric-value">
                            <c:out value="${cuentaSeleccionada.moneda}"/>
                            <fmt:formatNumber value="${cuentaSeleccionada.saldo}" minFractionDigits="2" maxFractionDigits="2"/>
                        </div>
                    </div>
                    <div class="metric-box accent-mike">
                        <div class="metric-label">Movimientos registrados</div>
                        <div class="metric-value"><c:out value="${movimientos.size()}"/></div>
                    </div>
                    <div class="metric-box accent-sulley" style="display:flex;align-items:center;justify-content:center;">
                        <a class="btn btn-secondary"
                           href="${pageContext.request.contextPath}/conversion?importe=${cuentaSeleccionada.saldo}&amp;origen=${cuentaSeleccionada.moneda}&amp;destino=EUR">
                            Convertir saldo en Divisas MU
                        </a>
                    </div>
                </div>
            </section>

            <!-- Operación rápida en esta cuenta -->
            <section class="card">
                <div class="section-header">
                    <h3>Nueva operación en esta cuenta</h3>
                </div>
                <form method="POST" action="${pageContext.request.contextPath}/movimientos" data-validate-monto="true">
                    <input type="hidden" name="csrfToken" value="<c:out value='${sessionScope.csrfToken}'/>">
                    <input type="hidden" name="origenVista" value="movimientos">
                    <input type="hidden" name="idCuenta" value="${cuentaSeleccionada.idCuenta}">

                    <div class="grid-3">
                        <div>
                            <label for="tipo">Operación</label>
                            <select id="tipo" name="tipo" data-op-select="true" required>
                                <option value="DEPOSITO">Depósito</option>
                                <option value="RETIRO">Retiro</option>
                                <option value="TRANSFERENCIA">Transferencia</option>
                            </select>
                        </div>
                        <div class="hidden-field" data-destino-group="true">
                            <label for="numeroCuentaDestinoMov">Cuenta destino</label>
                            <input type="text" id="numeroCuentaDestinoMov" name="numeroCuentaDestino" maxlength="30" placeholder="Ej. 22000099999">
                        </div>
                        <div>
                            <label for="valor">Monto (<c:out value="${cuentaSeleccionada.moneda}"/>)</label>
                            <input type="number" id="valor" name="valor" step="0.01" min="0.01" placeholder="0.00" required>
                        </div>
                        <div>
                            <label for="descripcion">Descripción</label>
                            <input type="text" id="descripcion" name="descripcion" maxlength="200" placeholder="Concepto del movimiento">
                        </div>
                    </div>
                    <button type="submit" class="btn-mike" data-dynamic-label="true">Confirmar depósito</button>
                </form>
            </section>

            <!-- Tabla de movimientos -->
            <section class="card">
                <div class="section-header">
                    <h3>Detalle de movimientos</h3>
                    <a class="btn btn-secondary btn-sm" href="${pageContext.request.contextPath}/cuentas">Regresar a cuentas</a>
                </div>
                <div class="table-responsive">
                    <table>
                        <thead>
                            <tr>
                                <th>#</th>
                                <th>Fecha</th>
                                <th>Tipo</th>
                                <th>Descripción</th>
                                <th>Valor</th>
                                <th>Saldo resultante</th>
                            </tr>
                        </thead>
                        <tbody>
                            <c:choose>
                                <c:when test="${empty movimientos}">
                                    <tr>
                                        <td colspan="6" class="muted">Esta cuenta aún no registra movimientos.</td>
                                    </tr>
                                </c:when>
                                <c:otherwise>
                                    <c:forEach var="mov" items="${movimientos}">
                                        <tr>
                                            <td><c:out value="${mov.idMovimiento}"/></td>
                                            <td><c:out value="${mov.fechaFormateada}"/></td>
                                            <td>
                                                <span class="badge ${(mov.tipo == 'DEPOSITO' or mov.tipo == 'PAGO_QR_ENTRADA' or mov.tipo == 'TRANSFERENCIA_ENTRADA' or mov.tipo == 'REVERSO_PAGO_QR') ? 'badge-deposito' : 'badge-retiro'}">
                                                    <c:out value="${mov.tipo}"/>
                                                </span>
                                            </td>
                                            <td><c:out value="${mov.descripcion}"/></td>
                                            <td class="${(mov.tipo == 'DEPOSITO' or mov.tipo == 'PAGO_QR_ENTRADA' or mov.tipo == 'TRANSFERENCIA_ENTRADA' or mov.tipo == 'REVERSO_PAGO_QR') ? 'amount-positive' : 'amount-negative'}">
                                                ${(mov.tipo == 'DEPOSITO' or mov.tipo == 'PAGO_QR_ENTRADA' or mov.tipo == 'TRANSFERENCIA_ENTRADA' or mov.tipo == 'REVERSO_PAGO_QR') ? '+' : '-'}
                                                <fmt:formatNumber value="${mov.valor}" minFractionDigits="2" maxFractionDigits="2"/>
                                            </td>
                                            <td>
                                                <c:out value="${cuentaSeleccionada.moneda}"/>
                                                <fmt:formatNumber value="${mov.saldoResultante}" minFractionDigits="2" maxFractionDigits="2"/>
                                            </td>
                                        </tr>
                                    </c:forEach>
                                </c:otherwise>
                            </c:choose>
                        </tbody>
                    </table>
                </div>
            </section>
        </c:if>
    </main>

    <footer class="mu-footer">
        <strong>Monsters University &middot; EurekaBank Monster</strong> &middot; Grupo 04 (GR04) &middot; ec.edu.monster
    </footer>
</div>
<script src="${pageContext.request.contextPath}/js/app.js"></script>
</body>
</html>
