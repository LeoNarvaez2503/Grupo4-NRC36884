<%@ page contentType="text/html;charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Acceso Campus MU - EurekaBank Monster (GR04)</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body class="mu-login-body">
<div class="login-shell">
    <!-- Panel izquierdo: identidad Monsters University -->
    <section class="login-hero">
        <div class="login-hero-top">
            <div class="login-crest-row">
                <img src="${pageContext.request.contextPath}/img/mu-crest.svg" alt="Escudo Monsters University">
                <div>
                    <h1>EurekaBank Monster</h1>
                    <p class="hero-sub">Monsters University &middot; Campus Banking &middot; GR04</p>
                </div>
            </div>

            <img class="login-hero-photo"
                 src="${pageContext.request.contextPath}/img/sullivan.jpg"
                 alt="James P. Sullivan en Monsters University">

            <p class="hero-desc">
                Portal financiero del campus <strong>Monsters University</strong>.
                Consulta tus cuentas en <strong>AWS RDS MySQL</strong> y convierte tus saldos
                en tiempo real mediante la <strong>API REST Frankfurter</strong>.
            </p>

            <div class="hero-pills">
                <span class="hero-pill">ec.edu.monster</span>
                <span class="hero-pill">Grupo 04 (GR04)</span>
                <span class="hero-pill">Hibernate ORM + JPA</span>
                <span class="hero-pill">AWS RDS TLS</span>
            </div>
        </div>

        <div class="login-mascot-strip">
            <img src="${pageContext.request.contextPath}/img/mike-vsherk.jpg" alt="Bienvenido al Campus MU">
            <div>
                <small>Facultad de Sustos &amp; Finanzas &middot; Est. 1313</small>
                <p>Acceso exclusivo para miembros del campus MU con autenticación BCrypt.</p>
            </div>
        </div>
    </section>

    <!-- Panel derecho: formulario de inicio de sesión obligatorio -->
    <section class="login-container">
        <div class="login-brand">
            <span class="mashup-badge"><span class="live-dot"></span> Portal de Acceso MU</span>
            <h2>Iniciar sesión</h2>
            <p>Ingresa tu credencial universitaria para acceder a tus cuentas.</p>
        </div>

        <c:if test="${not empty error}">
            <div class="alert alert-error">
                <c:out value="${error}"/>
            </div>
        </c:if>

        <c:if test="${param.logout == '1'}">
            <div class="alert alert-success">
                Sesión cerrada correctamente. ¡Hasta pronto en el campus MU!
            </div>
        </c:if>

        <form method="POST" action="${pageContext.request.contextPath}/login">
            <label for="username">Usuario Universitario</label>
            <input type="text"
                   id="username"
                   name="username"
                   value="<c:out value='${usernamePrevio}'/>"
                   placeholder="Ej. MONSTER"
                   autocomplete="username"
                   required>

            <label for="password">Contraseña</label>
            <input type="password"
                   id="password"
                   name="password"
                   placeholder="Ingrese su contraseña"
                   autocomplete="current-password"
                   required>

            <button type="submit" class="btn-mike btn-full">Iniciar sesión en MU</button>
        </form>

        <div class="hint-box">
            <strong>Pase de Campus MU (mayúsculas exactas, BCrypt en AWS RDS):</strong><br>
            Usuario: <code>MONSTER</code> &middot; Contraseña: <code>MONSTER9</code>
        </div>
    </section>
</div>
</body>
</html>
