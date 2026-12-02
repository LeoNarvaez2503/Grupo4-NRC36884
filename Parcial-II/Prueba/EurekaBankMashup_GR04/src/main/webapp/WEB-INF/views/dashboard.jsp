<%@ page contentType="text/html;charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="fmt" uri="jakarta.tags.fmt" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Campus Dashboard - EurekaBank Monster (GR04)</title>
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
                <p>Facultad de Sustos &amp; Finanzas &middot; ec.edu.monster &middot; AWS RDS MySQL + Frankfurter API</p>
            </div>
        </div>
        <div class="user-pill">
            <img src="${pageContext.request.contextPath}/img/sullivan.jpg" alt="James P. Sullivan">
            <span><c:out value="${cliente.nombreCompleto}"/></span>
            <span class="user-pill-role"><c:out value="${sessionScope.rol}"/></span>
        </div>
    </header>

    <nav class="mu-nav">
        <a href="${pageContext.request.contextPath}/dashboard" class="active">Dashboard</a>
        <a href="${pageContext.request.contextPath}/cuentas">Cuentas MU</a>
        <a href="${pageContext.request.contextPath}/movimientos">Movimientos</a>
        <a href="${pageContext.request.contextPath}/conversion">Divisas</a>
        <a href="${pageContext.request.contextPath}/pago-qr">Pagos QR</a>
        <a href="${pageContext.request.contextPath}/pagos/historial">Historial QR</a>
        <a href="${pageContext.request.contextPath}/agencias">Agencias y Rutas</a>
        <a href="${pageContext.request.contextPath}/logout" class="logout-link">Salir</a>
    </nav>

    <main>
        <!-- Panel Mashup Integrado: Cilindro de Energía Financiera MU -->
        <c:if test="${not empty cuentaPrincipal}">
            <section class="card mashup-card">
                <div class="section-header">
                    <div>
                        <span class="mashup-badge"><span class="live-dot"></span> Mashup MU en vivo: MySQL AWS + Frankfurter API</span>
                        <h2>Panel de Energía Financiera Integrada</h2>
                    </div>
                    <form method="GET" action="${pageContext.request.contextPath}/dashboard" class="inline-form">
                        <label for="moneda" style="margin:0;">Equivalente en:</label>
                        <select id="moneda" name="moneda" onchange="this.form.submit()">
                            <option value="EUR" ${monedaDestino == 'EUR' ? 'selected' : ''}>Euro (EUR)</option>
                            <option value="GBP" ${monedaDestino == 'GBP' ? 'selected' : ''}>Libra (GBP)</option>
                            <option value="CHF" ${monedaDestino == 'CHF' ? 'selected' : ''}>Franco suizo (CHF)</option>
                            <option value="JPY" ${monedaDestino == 'JPY' ? 'selected' : ''}>Yen japonés (JPY)</option>
                            <option value="CAD" ${monedaDestino == 'CAD' ? 'selected' : ''}>Dólar canadiense (CAD)</option>
                            <option value="MXN" ${monedaDestino == 'MXN' ? 'selected' : ''}>Peso mexicano (MXN)</option>
                            <option value="BRL" ${monedaDestino == 'BRL' ? 'selected' : ''}>Real brasileño (BRL)</option>
                            <option value="USD" ${monedaDestino == 'USD' ? 'selected' : ''}>Dólar estadounidense (USD)</option>
                        </select>
                    </form>
                </div>

                <div class="grid-3">
                    <div class="metric-box accent-blue">
                        <div class="metric-label">Bóveda principal (MySQL AWS)</div>
                        <div class="metric-value">
                            <c:out value="${cuentaPrincipal.moneda}"/>
                            <fmt:formatNumber value="${cuentaPrincipal.saldo}" minFractionDigits="2" maxFractionDigits="2"/>
                        </div>
                        <div class="metric-sub">
                            Cuenta N.º <strong><c:out value="${cuentaPrincipal.numeroCuenta}"/></strong> &middot;
                            <c:out value="${cuentaPrincipal.tipo}"/> &middot;
                            <span class="badge ${cuentaPrincipal.estado == 'ACTIVA' ? 'badge-activa' : 'badge-inactiva'}">
                                <c:out value="${cuentaPrincipal.estado}"/>
                            </span>
                        </div>
                    </div>

                    <c:choose>
                        <c:when test="${not empty conversionMashup}">
                            <div class="metric-box accent-mike">
                                <div class="metric-label">Saldo equivalente (<c:out value="${conversionMashup.monedaDestino}"/>)</div>
                                <div class="metric-value">
                                    <c:out value="${conversionMashup.monedaDestino}"/>
                                    <fmt:formatNumber value="${conversionMashup.resultado}" minFractionDigits="2" maxFractionDigits="2"/>
                                </div>
                                <div class="metric-sub">
                                    Conversión informativa en tiempo real (Java)
                                </div>
                            </div>

                            <div class="metric-box accent-sulley">
                                <div class="metric-label">Tasa de cambio (<c:out value="${conversionMashup.proveedor}"/>)</div>
                                <div class="metric-value">
                                    1 <c:out value="${conversionMashup.monedaOrigen}"/> =
                                    <c:out value="${conversionMashup.tasa}"/>
                                    <c:out value="${conversionMashup.monedaDestino}"/>
                                </div>
                                <div class="metric-sub">
                                    Fecha de referencia: <strong><c:out value="${conversionMashup.fechaReferencia}"/></strong>
                                </div>
                            </div>
                        </c:when>
                        <c:otherwise>
                            <div class="metric-box accent-purple" style="grid-column: span 2;">
                                <div class="alert alert-warning" style="margin:0;">
                                    <c:out value="${errorMashup}"/>
                                </div>
                            </div>
                        </c:otherwise>
                    </c:choose>
                </div>

                <div class="canister-bar" title="Nivel de integración Mashup MU: MySQL AWS RDS + Frankfurter API">
                    <div class="canister-fill"></div>
                </div>
            </section>
        </c:if>

        <div class="grid-2">
            <!-- Carnet Estudiantil Monsters University (RF02) -->
            <section class="mu-id-card">
                <div class="mu-id-banner">
                    <strong>MONSTERS UNIVERSITY &middot; STUDENT ID</strong>
                    <span>GR04 &middot; <c:out value="${sessionScope.rol}"/></span>
                </div>
                <div class="mu-id-body">
                    <img class="mu-id-avatar" src="${pageContext.request.contextPath}/img/sullivan.jpg" alt="Foto Carnet Sullivan MU">
                    <div class="mu-id-fields">
                        <h3 class="mu-id-name"><c:out value="${cliente.nombreCompleto}"/></h3>
                        <div class="mu-id-meta">
                            <div><span>Usuario MU</span><strong><c:out value="${sessionScope.username}"/></strong></div>
                            <div><span>Identificación</span><c:out value="${cliente.identificacion}"/></div>
                            <div><span>Correo Campus</span><c:out value="${cliente.correo}"/></div>
                            <div><span>Teléfono</span><c:out value="${cliente.telefono}"/></div>
                        </div>
                    </div>
                </div>
                <div class="mu-id-footer">
                    <span>SCARE &amp; FINANCE SCHOOL &middot; ec.edu.monster</span>
                    <span>ESTADO: ACTIVO</span>
                </div>
            </section>

            <!-- Resumen de cuentas (RF03 / RF04) -->
            <section class="card">
                <div class="section-header">
                    <h3>Mis cuentas del Campus MU</h3>
                    <a class="btn btn-sm" href="${pageContext.request.contextPath}/cuentas">Operar en ventanilla</a>
                </div>
                <div class="table-responsive">
                    <table>
                        <thead>
                            <tr>
                                <th>Número</th>
                                <th>Tipo</th>
                                <th>Saldo</th>
                                <th>Estado</th>
                            </tr>
                        </thead>
                        <tbody>
                            <c:forEach var="cta" items="${cuentas}">
                                <tr>
                                    <td><strong><c:out value="${cta.numeroCuenta}"/></strong></td>
                                    <td><c:out value="${cta.tipo}"/></td>
                                    <td>
                                        <c:out value="${cta.moneda}"/>
                                        <fmt:formatNumber value="${cta.saldo}" minFractionDigits="2" maxFractionDigits="2"/>
                                    </td>
                                    <td>
                                        <span class="badge ${cta.estado == 'ACTIVA' ? 'badge-activa' : 'badge-inactiva'}">
                                            <c:out value="${cta.estado}"/>
                                        </span>
                                    </td>
                                </tr>
                            </c:forEach>
                        </tbody>
                    </table>
                </div>
            </section>
        </div>

        <!-- Últimos movimientos (RF05 / RF10) -->
        <section class="card">
            <div class="section-header">
                <h3>Últimos movimientos registrados</h3>
                <a class="btn btn-secondary btn-sm" href="${pageContext.request.contextPath}/movimientos">Ver historial completo</a>
            </div>
            <div class="table-responsive">
                <table>
                    <thead>
                        <tr>
                            <th>Fecha</th>
                            <th>Cuenta</th>
                            <th>Tipo</th>
                            <th>Descripción</th>
                            <th>Valor</th>
                            <th>Saldo resultante</th>
                        </tr>
                    </thead>
                    <tbody>
                        <c:choose>
                            <c:when test="${empty ultimosMovimientos}">
                                <tr>
                                    <td colspan="6" class="muted">No existen movimientos registrados aún.</td>
                                </tr>
                            </c:when>
                            <c:otherwise>
                                <c:forEach var="mov" items="${ultimosMovimientos}">
                                    <tr>
                                        <td><c:out value="${mov.fechaFormateada}"/></td>
                                        <td><c:out value="${mov.cuenta.numeroCuenta}"/></td>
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
                                            <c:out value="${mov.cuenta.moneda}"/>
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
    </main>

    <footer class="mu-footer">
        <strong>Monsters University &middot; EurekaBank Monster</strong> &middot; Grupo 04 (GR04) &middot; ec.edu.monster &middot; Jakarta EE + Hibernate ORM + AWS RDS MySQL + Frankfurter API
    </footer>
</div>
<script src="${pageContext.request.contextPath}/js/app.js"></script>
</body>
</html>
