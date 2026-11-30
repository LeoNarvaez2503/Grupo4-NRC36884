<%@ page contentType="text/html;charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="fmt" uri="jakarta.tags.fmt" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Mis cuentas MU - EurekaBank Monster (GR04)</title>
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
                <p>Ventanilla del Campus &middot; Gestión de cuentas bancarias, depósitos y retiros</p>
            </div>
        </div>
        <div class="user-pill">
            <img src="${pageContext.request.contextPath}/img/sullivan.jpg" alt="James P. Sullivan">
            <span><c:out value="${sessionScope.clienteNombre}"/></span>
        </div>
    </header>

    <nav class="mu-nav">
        <a href="${pageContext.request.contextPath}/dashboard">Campus Dashboard</a>
        <a href="${pageContext.request.contextPath}/cuentas" class="active">Mis cuentas MU</a>
        <a href="${pageContext.request.contextPath}/movimientos">Movimientos</a>
        <a href="${pageContext.request.contextPath}/conversion">Oficina de Divisas</a>
        <a href="${pageContext.request.contextPath}/logout" class="logout-link">Salir del Campus</a>
    </nav>

    <main>
        <c:if test="${not empty mensajeExito}">
            <div class="alert alert-success"><c:out value="${mensajeExito}"/></div>
        </c:if>
        <c:if test="${not empty mensajeError}">
            <div class="alert alert-error"><c:out value="${mensajeError}"/></div>
        </c:if>

        <!-- Tarjetas visuales estilo Campus MU -->
        <section class="mu-bank-cards">
            <c:forEach var="cuenta" items="${cuentas}">
                <div class="mu-bank-card ${cuenta.estado == 'ACTIVA' ? '' : 'inactiva'}">
                    <div class="mu-card-top">
                        <span>MONSTERS UNIVERSITY &middot; <c:out value="${cuenta.tipo}"/></span>
                        <span class="badge ${cuenta.estado == 'ACTIVA' ? 'badge-activa' : 'badge-inactiva'}">
                            <c:out value="${cuenta.estado}"/>
                        </span>
                    </div>
                    <div class="mu-card-number"><c:out value="${cuenta.numeroCuenta}"/></div>
                    <div class="mu-card-balance">
                        <c:out value="${cuenta.moneda}"/>
                        <fmt:formatNumber value="${cuenta.saldo}" minFractionDigits="2" maxFractionDigits="2"/>
                    </div>
                </div>
            </c:forEach>
        </section>

        <section class="card">
            <div class="section-header">
                <h2>Detalle de cuentas bancarias</h2>
                <a class="btn btn-secondary btn-sm" href="${pageContext.request.contextPath}/dashboard">Regresar al Campus</a>
            </div>
            <div class="table-responsive">
                <table>
                    <thead>
                        <tr>
                            <th>Número de cuenta</th>
                            <th>Tipo</th>
                            <th>Saldo disponible</th>
                            <th>Moneda</th>
                            <th>Estado</th>
                            <th>Acciones</th>
                        </tr>
                    </thead>
                    <tbody>
                        <c:forEach var="cuenta" items="${cuentas}">
                            <tr>
                                <td><strong><c:out value="${cuenta.numeroCuenta}"/></strong></td>
                                <td><c:out value="${cuenta.tipo}"/></td>
                                <td>
                                    <fmt:formatNumber value="${cuenta.saldo}" minFractionDigits="2" maxFractionDigits="2"/>
                                </td>
                                <td><c:out value="${cuenta.moneda}"/></td>
                                <td>
                                    <span class="badge ${cuenta.estado == 'ACTIVA' ? 'badge-activa' : 'badge-inactiva'}">
                                        <c:out value="${cuenta.estado}"/>
                                    </span>
                                </td>
                                <td class="actions-cell">
                                    <a class="btn btn-sm"
                                       href="${pageContext.request.contextPath}/movimientos?idCuenta=${cuenta.idCuenta}">
                                        Movimientos
                                    </a>
                                    <a class="btn btn-secondary btn-sm"
                                       href="${pageContext.request.contextPath}/conversion?importe=${cuenta.saldo}&amp;origen=${cuenta.moneda}&amp;destino=EUR">
                                        Convertir saldo
                                    </a>
                                </td>
                            </tr>
                        </c:forEach>
                    </tbody>
                </table>
            </div>
        </section>

        <!-- Formulario de Depósito / Retiro (RF06 / RF07) -->
        <section class="card mashup-card">
            <span class="mashup-badge"><span class="live-dot"></span> Ventanilla Transaccional MU (ACID)</span>
            <div class="section-header">
                <h3>Registrar depósito o retiro</h3>
            </div>
            <div class="mu-assistant-box">
                <img src="${pageContext.request.contextPath}/img/mike-vsherk.jpg" alt="Asistente Ventanilla MU">
                <div>
                    <strong>Ventanilla segura del Campus MU</strong>
                    <p>Operaciones protegidas con token CSRF y bloqueo pesimista (<code>PESSIMISTIC_WRITE</code>) sobre AWS RDS MySQL.</p>
                </div>
            </div>
            <form method="POST" action="${pageContext.request.contextPath}/movimientos" data-validate-monto="true">
                <input type="hidden" name="csrfToken" value="<c:out value='${sessionScope.csrfToken}'/>">
                <input type="hidden" name="origenVista" value="cuentas">

                <div class="grid-2">
                    <div>
                        <label for="idCuenta">Cuenta bancaria MU</label>
                        <select id="idCuenta" name="idCuenta" required>
                            <c:forEach var="cuenta" items="${cuentas}">
                                <option value="${cuenta.idCuenta}">
                                    <c:out value="${cuenta.numeroCuenta}"/> - <c:out value="${cuenta.tipo}"/>
                                    (<c:out value="${cuenta.moneda}"/> <fmt:formatNumber value="${cuenta.saldo}" minFractionDigits="2" maxFractionDigits="2"/>)
                                    [<c:out value="${cuenta.estado}"/>]
                                </option>
                            </c:forEach>
                        </select>
                    </div>

                    <div>
                        <label for="tipo">Tipo de operación</label>
                        <select id="tipo" name="tipo" required>
                            <option value="DEPOSITO">Depósito</option>
                            <option value="RETIRO">Retiro</option>
                        </select>
                    </div>
                </div>

                <div class="grid-2">
                    <div>
                        <label for="valor">Valor</label>
                        <input type="number" id="valor" name="valor" step="0.01" min="0.01" placeholder="Ej. 100.00" required>
                    </div>
                    <div>
                        <label for="descripcion">Descripción (opcional)</label>
                        <input type="text" id="descripcion" name="descripcion" maxlength="200" placeholder="Ej. Beca MU / Materiales de Sustos">
                    </div>
                </div>

                <button type="submit" class="btn-mike">Ejecutar operación</button>
            </form>
        </section>
    </main>

    <footer class="mu-footer">
        <strong>Monsters University &middot; EurekaBank Monster</strong> &middot; Grupo 04 (GR04) &middot; ec.edu.monster
    </footer>
</div>
<script src="${pageContext.request.contextPath}/js/app.js"></script>
</body>
</html>
