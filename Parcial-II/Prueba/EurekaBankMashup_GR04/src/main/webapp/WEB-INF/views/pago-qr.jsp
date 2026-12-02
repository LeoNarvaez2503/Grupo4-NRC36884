<%@ page contentType="text/html;charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Pagos QR - EurekaBank Monster (GR04)</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
    <script src="https://unpkg.com/html5-qrcode@2.3.8/html5-qrcode.min.js"></script>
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
                <p>Módulo de Pagos mediante Códigos QR (ZXing + Transacciones ACID)</p>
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
            <!-- Escáner con cámara + ingreso manual -->
            <section class="card mashup-card">
                <span class="mashup-badge"><span class="live-dot"></span> Escáner QR + Token Seguro</span>
                <div class="section-header">
                    <h2>Escanear código QR</h2>
                </div>

                <div class="mu-assistant-box">
                    <img src="${pageContext.request.contextPath}/img/mike-vsherk.jpg" alt="Asistente QR MU">
                    <div>
                        <strong>Escaneo con cámara o ingreso manual</strong>
                        <p>El QR contiene únicamente un token UUID (<code>EUREKABANK|PAY|&lt;token&gt;</code>), nunca números de cuenta ni credenciales.</p>
                    </div>
                </div>

                <div id="reader" style="max-width:380px;margin:0 auto 12px;"></div>
                <p id="mensajeQR" class="muted"></p>

                <hr style="border:none;border-top:1px solid var(--border);margin:18px 0;">

                <h3>Introducir código manualmente</h3>
                <form id="formManual">
                    <label for="tokenManual">Token UUID o contenido completo del QR</label>
                    <input type="text"
                           id="tokenManual"
                           placeholder="Ej. a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0"
                           required>
                    <button type="submit" class="btn-mike btn-full">Identificar establecimiento</button>
                </form>
            </section>

            <!-- Galería de comercios del campus con QR generado en vivo por ZXing -->
            <section class="card">
                <span class="mashup-badge"><span class="live-dot"></span> Comercios afiliados MU (ZXing PNG)</span>
                <div class="section-header">
                    <h2>Códigos QR disponibles</h2>
                    <a class="btn btn-secondary btn-sm" href="${pageContext.request.contextPath}/pagos/historial">Ver mis pagos</a>
                </div>
                <p class="muted">
                    Cada imagen QR se genera dinámicamente en Java con <strong>ZXing</strong> desde el token almacenado en AWS RDS.
                </p>

                <c:forEach var="qr" items="${codigosActivos}">
                    <div class="metric-box accent-blue" style="margin-bottom:14px;display:flex;gap:16px;align-items:center;flex-wrap:wrap;">
                        <img src="${pageContext.request.contextPath}/qr/imagen?id=${qr.idQR}"
                             alt="QR <c:out value='${qr.establecimiento.nombre}'/>"
                             style="width:120px;height:120px;border:1px solid var(--border);border-radius:4px;background:#fff;padding:4px;flex-shrink:0;">
                        <div style="flex:1;min-width:180px;">
                            <div class="metric-label">RUC <c:out value="${qr.establecimiento.ruc}"/></div>
                            <strong style="font-size:1.05rem;color:var(--mu-navy-deep);display:block;">
                                <c:out value="${qr.establecimiento.nombre}"/>
                            </strong>
                            <p class="muted" style="margin:4px 0 8px;">
                                <c:out value="${qr.establecimiento.direccion}"/>
                            </p>
                            <div style="font-size:0.76rem;color:var(--muted);margin-bottom:10px;word-break:break-all;">
                                Token: <code><c:out value="${qr.token}"/></code>
                            </div>
                            <a class="btn btn-sm btn-mike"
                               href="${pageContext.request.contextPath}/pago/qr?token=${qr.token}">
                                Pagar a este comercio
                            </a>
                        </div>
                    </div>
                </c:forEach>
            </section>
        </div>
    </main>

    <footer class="mu-footer">
        <strong>Monsters University &middot; EurekaBank Monster</strong> &middot; Grupo 04 (GR04) &middot; ec.edu.monster
    </footer>
</div>

<script>
    const baseUrl = "${pageContext.request.contextPath}";
    const mensajeEl = document.getElementById("mensajeQR");

    function procesarQR(contenido) {
        const texto = String(contenido || "").trim();
        let token = texto;
        if (texto.includes("|")) {
            const partes = texto.split("|");
            if (partes.length !== 3 || partes[0] !== "EUREKABANK" || partes[1] !== "PAY") {
                mensajeEl.textContent = "Código QR no válido para EurekaBank.";
                return;
            }
            token = partes[2].trim();
        }
        window.location.href = baseUrl + "/pago/qr?token=" + encodeURIComponent(token);
    }

    if (typeof Html5QrcodeScanner !== "undefined") {
        try {
            const scanner = new Html5QrcodeScanner("reader", {
                fps: 10,
                qrbox: { width: 220, height: 220 }
            });
            scanner.render(
                function (decodedText) {
                    scanner.clear();
                    procesarQR(decodedText);
                },
                function () {}
            );
        } catch (err) {
            mensajeEl.textContent = "Cámara no disponible; utilice el ingreso manual o seleccione un comercio afiliado.";
        }
    }

    document.getElementById("formManual").addEventListener("submit", function (e) {
        e.preventDefault();
        const raw = document.getElementById("tokenManual").value.trim();
        if (!raw) return;
        procesarQR(raw.startsWith("EUREKABANK|PAY|") ? raw : "EUREKABANK|PAY|" + raw);
    });
</script>
</body>
</html>
