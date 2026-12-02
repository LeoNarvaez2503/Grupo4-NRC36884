<%@ page contentType="text/html;charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="fmt" uri="jakarta.tags.fmt" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Oficina de Divisas MU - EurekaBank Monster (GR04)</title>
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
                <p>Oficina Internacional de Divisas MU &middot; Integración Mashup con API REST Frankfurter</p>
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
        <a href="${pageContext.request.contextPath}/conversion" class="active">Divisas</a>
        <a href="${pageContext.request.contextPath}/pago-qr">Pagos QR</a>
        <a href="${pageContext.request.contextPath}/pagos/historial">Historial QR</a>
        <a href="${pageContext.request.contextPath}/agencias">Agencias y Rutas</a>
        <a href="${pageContext.request.contextPath}/logout" class="logout-link">Salir</a>
    </nav>

    <main>
        <c:if test="${not empty errorConversion}">
            <div class="alert alert-error">
                <c:out value="${errorConversion}"/>
            </div>
        </c:if>

        <div class="grid-2">
            <section class="card">
                <span class="mashup-badge"><span class="live-dot"></span> Conversor Monetario MU</span>
                <div class="section-header">
                    <h2>Calcular conversión</h2>
                </div>
                <div class="mu-assistant-box">
                    <img src="${pageContext.request.contextPath}/img/mike-vsherk.jpg" alt="Asistente Divisas MU">
                    <div>
                        <strong>Consulta en vivo · Frankfurter API v2</strong>
                        <p>La conversión es únicamente informativa y no modifica los saldos almacenados en AWS RDS.</p>
                    </div>
                </div>

                <c:if test="${not empty cuentas}">
                    <div style="margin-bottom:16px;">
                        <span class="muted" style="display:block;margin-bottom:8px;">Cargar saldo desde una cuenta MU:</span>
                        <div class="actions-cell">
                            <c:forEach var="cta" items="${cuentas}">
                                <button type="button"
                                        class="btn btn-secondary btn-sm"
                                        data-fill-importe="${cta.saldo}"
                                        data-fill-origen="${cta.moneda}">
                                    <c:out value="${cta.numeroCuenta}"/> (<c:out value="${cta.moneda}"/> <fmt:formatNumber value="${cta.saldo}" minFractionDigits="2" maxFractionDigits="2"/>)
                                </button>
                            </c:forEach>
                        </div>
                    </div>
                </c:if>

                <form method="POST" action="${pageContext.request.contextPath}/conversion">
                    <input type="hidden" name="csrfToken" value="<c:out value='${sessionScope.csrfToken}'/>">

                    <label for="importe">Importe a convertir</label>
                    <input type="number"
                           id="importe"
                           name="importe"
                           min="0"
                           step="0.01"
                           value="<c:out value='${importe}'/>"
                           placeholder="Ej. 2500.00"
                           required>

                    <div class="currency-row">
                        <div>
                            <label for="origen">Moneda de origen</label>
                            <select id="origen" name="origen">
                                <option value="USD" ${empty origen or origen == 'USD' ? 'selected' : ''}>Dólar (USD)</option>
                                <option value="EUR" ${origen == 'EUR' ? 'selected' : ''}>Euro (EUR)</option>
                                <option value="GBP" ${origen == 'GBP' ? 'selected' : ''}>Libra (GBP)</option>
                                <option value="CHF" ${origen == 'CHF' ? 'selected' : ''}>Franco suizo (CHF)</option>
                                <option value="JPY" ${origen == 'JPY' ? 'selected' : ''}>Yen (JPY)</option>
                                <option value="CAD" ${origen == 'CAD' ? 'selected' : ''}>Dólar CA (CAD)</option>
                                <option value="MXN" ${origen == 'MXN' ? 'selected' : ''}>Peso MX (MXN)</option>
                                <option value="BRL" ${origen == 'BRL' ? 'selected' : ''}>Real BR (BRL)</option>
                            </select>
                        </div>

                        <button type="button" id="btnSwapMonedas" class="swap-btn" title="Intercambiar monedas" aria-label="Intercambiar monedas">&#8644;</button>

                        <div>
                            <label for="destino">Moneda de destino</label>
                            <select id="destino" name="destino">
                                <option value="EUR" ${empty destino or destino == 'EUR' ? 'selected' : ''}>Euro (EUR)</option>
                                <option value="USD" ${destino == 'USD' ? 'selected' : ''}>Dólar (USD)</option>
                                <option value="GBP" ${destino == 'GBP' ? 'selected' : ''}>Libra (GBP)</option>
                                <option value="CHF" ${destino == 'CHF' ? 'selected' : ''}>Franco suizo (CHF)</option>
                                <option value="JPY" ${destino == 'JPY' ? 'selected' : ''}>Yen (JPY)</option>
                                <option value="CAD" ${destino == 'CAD' ? 'selected' : ''}>Dólar CA (CAD)</option>
                                <option value="MXN" ${destino == 'MXN' ? 'selected' : ''}>Peso MX (MXN)</option>
                                <option value="BRL" ${destino == 'BRL' ? 'selected' : ''}>Real BR (BRL)</option>
                            </select>
                        </div>
                    </div>

                    <button type="submit" class="btn-mike btn-full">Convertir moneda</button>
                </form>
            </section>

            <section class="card mashup-card">
                <span class="mashup-badge"><span class="live-dot"></span> Resultado API REST Frankfurter</span>
                <div class="section-header">
                    <h2>Equivalencia monetaria</h2>
                </div>

                <c:choose>
                    <c:when test="${not empty conversion}">
                        <div class="metric-box accent-mike" style="margin-bottom:16px;">
                            <div class="metric-label">Importe convertido</div>
                            <div class="metric-value">
                                <c:out value="${conversion.monedaDestino}"/>
                                <fmt:formatNumber value="${conversion.resultado}" minFractionDigits="2" maxFractionDigits="2"/>
                            </div>
                            <div class="metric-sub">
                                Desde <c:out value="${conversion.monedaOrigen}"/>
                                <fmt:formatNumber value="${conversion.importe}" minFractionDigits="2" maxFractionDigits="2"/>
                            </div>
                        </div>

                        <div class="table-responsive">
                            <table>
                                <tbody>
                                    <tr>
                                        <th>Tasa aplicada</th>
                                        <td>
                                            1 <c:out value="${conversion.monedaOrigen}"/> =
                                            <strong><c:out value="${conversion.tasa}"/></strong>
                                            <c:out value="${conversion.monedaDestino}"/>
                                        </td>
                                    </tr>
                                    <tr>
                                        <th>Fecha de referencia</th>
                                        <td><strong><c:out value="${conversion.fechaReferencia}"/></strong></td>
                                    </tr>
                                    <tr>
                                        <th>Proveedor externo</th>
                                        <td><c:out value="${conversion.proveedor}"/></td>
                                    </tr>
                                </tbody>
                            </table>
                        </div>

                        <div class="canister-bar">
                            <div class="canister-fill"></div>
                        </div>
                    </c:when>
                    <c:otherwise>
                        <div class="metric-box accent-sulley">
                            <div class="metric-label">Esperando consulta internacional MU</div>
                            <p class="muted" style="margin:6px 0 0;">
                                Ingresa un importe (o selecciona el saldo de una de tus cuentas MU) y presiona
                                <strong>Convertir moneda</strong> para obtener la tasa oficial desde
                                <code>https://api.frankfurter.dev/v2/rate/</code>.
                            </p>
                        </div>
                    </c:otherwise>
                </c:choose>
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
