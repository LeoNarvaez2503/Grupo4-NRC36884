<%@ page contentType="text/html;charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="fmt" uri="jakarta.tags.fmt" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Historial de Pagos QR - EurekaBank Monster (GR04)</title>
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
                <p>Auditoría e Historial de Pagos QR</p>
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
        <c:if test="${not empty mensajeExito}">
            <div class="alert alert-success"><c:out value="${mensajeExito}"/></div>
        </c:if>
        <c:if test="${not empty mensajeError}">
            <div class="alert alert-error"><c:out value="${mensajeError}"/></div>
        </c:if>

        <section class="card">
            <div class="section-header">
                <h2>Historial de pagos QR</h2>
                <a class="btn btn-mike btn-sm" href="${pageContext.request.contextPath}/pago-qr">Realizar pago QR</a>
            </div>

            <div class="table-responsive">
                <table>
                    <thead>
                        <tr>
                            <th>Referencia</th>
                            <th>Establecimiento</th>
                            <th>Cuenta origen</th>
                            <th>Importe</th>
                            <th>Fecha</th>
                            <th>Estado</th>
                            <th>Acciones</th>
                        </tr>
                    </thead>
                    <tbody>
                        <c:choose>
                            <c:when test="${empty pagos}">
                                <tr>
                                    <td colspan="7" class="muted">Aún no has realizado pagos mediante códigos QR.</td>
                                </tr>
                            </c:when>
                            <c:otherwise>
                                <c:forEach var="p" items="${pagos}">
                                    <tr>
                                        <td><strong><c:out value="${p.referencia}"/></strong></td>
                                        <td><c:out value="${p.establecimiento.nombre}"/></td>
                                        <td><c:out value="${p.cuentaOrigen.numeroCuenta}"/></td>
                                        <td>
                                            <c:out value="${p.moneda}"/>
                                            <fmt:formatNumber value="${p.importe}" minFractionDigits="2" maxFractionDigits="2"/>
                                        </td>
                                        <td><c:out value="${p.fechaPagoFormateada}"/></td>
                                        <td>
                                            <span class="badge ${p.estado == 'CONFIRMADO' ? 'badge-activa' : 'badge-inactiva'}">
                                                <c:out value="${p.estado}"/>
                                            </span>
                                        </td>
                                        <td class="actions-cell">
                                            <a class="btn btn-secondary btn-sm"
                                               href="${pageContext.request.contextPath}/pago/comprobante?referencia=${p.referencia}">
                                                Comprobante
                                            </a>
                                            <c:if test="${p.estado == 'CONFIRMADO'}">
                                                <form method="POST"
                                                      action="${pageContext.request.contextPath}/pagos/historial"
                                                      style="display:inline;"
                                                      onsubmit="return confirm('¿Desea anular y revertir este pago QR?');">
                                                    <input type="hidden" name="csrfToken" value="<c:out value='${sessionScope.csrfToken}'/>">
                                                    <input type="hidden" name="accion" value="anular">
                                                    <input type="hidden" name="referencia" value="<c:out value='${p.referencia}'/>">
                                                    <button type="submit" class="btn btn-sm" style="background-color:var(--error-text);">Anular</button>
                                                </form>
                                            </c:if>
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
        <strong>Monsters University &middot; EurekaBank Monster</strong> &middot; Grupo 04 (GR04) &middot; ec.edu.monster
    </footer>
</div>
</body>
</html>
