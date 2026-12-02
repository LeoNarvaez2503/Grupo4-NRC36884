// ============================================================================
// MASHUP LOCALIZADOR DE AGENCIAS Y MEJOR RUTA (Parte 3)
// Integra: /api/agencias (MySQL AWS) + Geolocation API + Leaflet/OSM + OSRM
// ============================================================================

const contextPath = window.EUREKA_CONTEXT_PATH || "";

const mapa = L.map("map").setView([-0.220164, -78.485280], 11);

L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
    attribution: "&copy; OpenStreetMap contributors"
}).addTo(mapa);

let ubicacionCliente = null;
let marcadorCliente = null;
let marcadorAgencia = null;
let agencias = [];
let rutasDibujadas = [];
let rutasDisponibles = [];
let rutaSeleccionada = null;

function escapeHTML(valor) {
    return String(valor ?? "").replace(/[&<>"']/g, function (c) {
        return ({
            "&": "&amp;",
            "<": "&lt;",
            ">": "&gt;",
            "\"": "&quot;",
            "'": "&#39;"
        })[c];
    });
}

function fijarUbicacionCliente(lat, lng, etiqueta) {
    ubicacionCliente = [Number(lat), Number(lng)];
    if (marcadorCliente) {
        mapa.removeLayer(marcadorCliente);
    }
    marcadorCliente = L.marker(ubicacionCliente)
        .addTo(mapa)
        .bindPopup("<b>" + escapeHTML(etiqueta) + "</b><br>" + lat.toFixed(5) + ", " + lng.toFixed(5));
    marcadorCliente.openPopup();
    mapa.setView(ubicacionCliente, 13);

    document.getElementById("estadoUbicacion").textContent =
        etiqueta + " (" + lat.toFixed(5) + ", " + lng.toFixed(5) + ").";
}

// ============================================================================
// 1. OBTENER UBICACIÓN DEL CLIENTE (GPS + CLIC EN MAPA + PUNTOS DE REFERENCIA)
// ============================================================================
document.getElementById("btnUbicacion").addEventListener("click", function () {
    const estado = document.getElementById("estadoUbicacion");
    if (!navigator.geolocation) {
        estado.textContent = "El navegador no soporta geolocalización. Haga clic en el mapa para fijar su ubicación.";
        return;
    }
    estado.textContent = "Obteniendo ubicación actual...";
    navigator.geolocation.getCurrentPosition(
        function (position) {
            fijarUbicacionCliente(
                position.coords.latitude,
                position.coords.longitude,
                "Mi ubicación actual (GPS)"
            );
        },
        function (error) {
            let mensaje;
            switch (error.code) {
                case error.PERMISSION_DENIED:
                    mensaje = "No se autorizó la ubicación GPS. Puede hacer clic en el mapa o usar un punto de referencia.";
                    break;
                case error.POSITION_UNAVAILABLE:
                    mensaje = "No se pudo determinar la ubicación GPS. Haga clic en el mapa para elegir su origen.";
                    break;
                case error.TIMEOUT:
                    mensaje = "Tiempo agotado para GPS. Haga clic en el mapa para fijar su origen.";
                    break;
                default:
                    mensaje = "Error de geolocalización. Haga clic en el mapa para elegir su punto de origen.";
            }
            estado.textContent = mensaje;
        },
        { enableHighAccuracy: true, timeout: 12000, maximumAge: 0 }
    );
});

// Permitir fijar ubicación manual haciendo clic directamente sobre el mapa
mapa.on("click", function (e) {
    fijarUbicacionCliente(e.latlng.lat, e.latlng.lng, "Ubicación seleccionada en el mapa");
});

// Botones de ubicación rápida de referencia
document.querySelectorAll("[data-preset-lat]").forEach(function (btn) {
    btn.addEventListener("click", function () {
        const lat = parseFloat(btn.getAttribute("data-preset-lat"));
        const lng = parseFloat(btn.getAttribute("data-preset-lng"));
        fijarUbicacionCliente(lat, lng, "Origen: " + btn.textContent.trim());
    });
});

// ============================================================================
// 2. CONSULTAR AGENCIAS ACTIVAS DESDE MYSQL (/api/agencias)
// ============================================================================
async function cargarAgencias() {
    try {
        const respuesta = await fetch(contextPath + "/api/agencias");
        if (!respuesta.ok) {
            throw new Error("HTTP " + respuesta.status);
        }
        agencias = await respuesta.json();
        const combo = document.getElementById("agencia");

        agencias.forEach(function (a) {
            const opcion = document.createElement("option");
            opcion.value = a.idAgencia;
            opcion.textContent = a.nombre + " - " + a.ciudad;
            combo.appendChild(opcion);

            const marcador = L.circleMarker([Number(a.latitud), Number(a.longitud)], {
                radius: 8,
                color: "#152742",
                weight: 2,
                fillColor: "#4d7c58",
                fillOpacity: 0.9
            }).addTo(mapa);

            marcador.bindPopup(
                "<b>" + escapeHTML(a.nombre) + "</b><br>" +
                escapeHTML(a.direccion) + "<br>" +
                "<small>" + escapeHTML(a.horario || "") + "</small>"
            );

            marcador.on("click", function () {
                combo.value = String(a.idAgencia);
                mostrarAgencia();
            });
        });
    } catch (error) {
        console.error(error);
        document.getElementById("estadoUbicacion").textContent =
            "No fue posible cargar las agencias desde el servidor.";
    }
}

// ============================================================================
// 3. SELECCIONAR AGENCIA Y MOSTRAR DETALLE
// ============================================================================
document.getElementById("agencia").addEventListener("change", mostrarAgencia);

function mostrarAgencia() {
    const id = document.getElementById("agencia").value;
    const agencia = agencias.find(function (a) {
        return String(a.idAgencia) === id;
    });

    const box = document.getElementById("datosAgencia");
    if (!agencia) {
        box.style.display = "none";
        return;
    }

    const posicion = [Number(agencia.latitud), Number(agencia.longitud)];
    if (marcadorAgencia) {
        mapa.removeLayer(marcadorAgencia);
    }

    marcadorAgencia = L.marker(posicion)
        .addTo(mapa)
        .bindPopup("<b>" + escapeHTML(agencia.nombre) + "</b><br>" + escapeHTML(agencia.direccion));
    marcadorAgencia.openPopup();

    box.style.display = "block";
    box.innerHTML =
        "<strong>" + escapeHTML(agencia.nombre) + "</strong> (" + escapeHTML(agencia.codigo) + ")<br>" +
        escapeHTML(agencia.direccion) + ", " + escapeHTML(agencia.ciudad) + "<br>" +
        "<strong>Teléfono:</strong> " + escapeHTML(agencia.telefono || "No disponible") + "<br>" +
        "<strong>Horario:</strong> " + escapeHTML(agencia.horario || "No disponible") + "<br>" +
        "<strong>Servicios:</strong> " + escapeHTML(agencia.servicios || "No disponibles");

    mapa.setView(posicion, 14);
}

// ============================================================================
// 4. CALCULAR RUTAS ALTERNATIVAS CON OSRM
// ============================================================================
document.getElementById("btnRutas").addEventListener("click", calcularRutas);

async function calcularRutas() {
    if (!ubicacionCliente) {
        document.getElementById("estadoUbicacion").textContent =
            "Primero obtenga su ubicación actual (GPS), elija un punto de referencia o haga clic en el mapa.";
        return;
    }

    const id = document.getElementById("agencia").value;
    const agencia = agencias.find(function (a) {
        return String(a.idAgencia) === id;
    });

    if (!agencia) {
        document.getElementById("estadoUbicacion").textContent =
            "Seleccione una agencia bancaria antes de calcular rutas.";
        return;
    }

    const origen = ubicacionCliente;
    const destino = [Number(agencia.latitud), Number(agencia.longitud)];
    // OSRM utiliza orden longitud,latitud
    const coordenadas = origen[1] + "," + origen[0] + ";" + destino[1] + "," + destino[0];
    const url = "https://router.project-osrm.org/route/v1/driving/" + coordenadas
        + "?alternatives=true&overview=full&geometries=geojson&steps=true";

    const contenedor = document.getElementById("resultadosRutas");
    contenedor.textContent = "Calculando rutas con OSRM...";
    document.getElementById("instruccionesRuta").replaceChildren();

    try {
        const respuesta = await fetch(url);
        if (!respuesta.ok) {
            throw new Error("Error de comunicación con OSRM (HTTP " + respuesta.status + ")");
        }
        const datos = await respuesta.json();
        if (datos.code !== "Ok" || !datos.routes || datos.routes.length === 0) {
            throw new Error("No se encontraron rutas disponibles.");
        }
        mostrarRutas(datos.routes);
    } catch (error) {
        console.error(error);
        contenedor.textContent = "No fue posible calcular las rutas en este momento (servicio OSRM no disponible).";
    }
}

// ============================================================================
// 5. MOSTRAR ALTERNATIVAS, SELECCIONAR MEJOR RUTA E INSTRUCCIONES
// ============================================================================
function mostrarRutas(rutas) {
    limpiarRutas();
    rutasDisponibles = rutas;
    rutaSeleccionada = null;

    const contenedor = document.getElementById("resultadosRutas");
    contenedor.replaceChildren();

    rutas.forEach(function (ruta, indice) {
        const distanciaKm = ruta.distance / 1000;
        const minutos = Math.max(1, Math.round(ruta.duration / 60));

        const tarjeta = document.createElement("div");
        tarjeta.className = "ruta";
        tarjeta.dataset.indice = String(indice);

        const titulo = document.createElement("h4");
        titulo.textContent = "Ruta alternativa " + (indice + 1);

        const dist = document.createElement("p");
        dist.textContent = "Distancia: " + distanciaKm.toFixed(2) + " km";

        const tiempo = document.createElement("p");
        tiempo.textContent = "Tiempo estimado: " + minutos + " minutos";

        const boton = document.createElement("button");
        boton.type = "button";
        boton.className = "btn btn-secondary";
        boton.textContent = "Seleccionar esta ruta";
        boton.addEventListener("click", function () {
            seleccionarRuta(indice, rutas);
        });

        tarjeta.append(titulo, dist, tiempo, boton);
        contenedor.appendChild(tarjeta);
    });

    seleccionarMejorRuta(rutas);
}

function seleccionarMejorRuta(rutas) {
    const criterio = document.getElementById("criterio").value;
    let indiceMejor = 0;

    if (criterio === "equilibrada") {
        const maxDist = Math.max.apply(null, rutas.map(function (r) { return r.distance || 1; }));
        const maxDur = Math.max.apply(null, rutas.map(function (r) { return r.duration || 1; }));
        let mejorScore = Infinity;
        rutas.forEach(function (ruta, idx) {
            const score = (ruta.distance / maxDist) * 0.5 + (ruta.duration / maxDur) * 0.5;
            if (score < mejorScore) {
                mejorScore = score;
                indiceMejor = idx;
            }
        });
    } else {
        rutas.forEach(function (ruta, idx) {
            const actual = criterio === "tiempo" ? ruta.duration : ruta.distance;
            const mejor = criterio === "tiempo" ? rutas[indiceMejor].duration : rutas[indiceMejor].distance;
            if (actual < mejor) {
                indiceMejor = idx;
            }
        });
    }

    seleccionarRuta(indiceMejor, rutas);
}

function seleccionarRuta(indice, rutas) {
    limpiarRutas();
    rutaSeleccionada = rutas[indice];

    // Dibujar primero las rutas alternativas en tono tenue
    rutas.forEach(function (r, idx) {
        if (idx !== indice) {
            const altLinea = L.geoJSON(r.geometry, {
                style: { color: "#8c9eb0", weight: 4, opacity: 0.55, dashArray: "6 6" }
            }).addTo(mapa);
            rutasDibujadas.push(altLinea);
        }
    });

    // Dibujar la ruta seleccionada en azul MU
    const lineaPrincipal = L.geoJSON(rutaSeleccionada.geometry, {
        style: { color: "#1d3557", weight: 6, opacity: 0.9 }
    }).addTo(mapa);
    rutasDibujadas.push(lineaPrincipal);

    mapa.fitBounds(lineaPrincipal.getBounds(), { padding: [36, 36] });

    // Resaltar tarjeta activa
    document.querySelectorAll("#resultadosRutas .ruta").forEach(function (card) {
        card.classList.toggle("ruta-activa", card.dataset.indice === String(indice));
    });

    const distancia = (rutaSeleccionada.distance / 1000).toFixed(2);
    const tiempo = Math.max(1, Math.round(rutaSeleccionada.duration / 60));
    document.getElementById("estadoUbicacion").textContent =
        "Ruta " + (indice + 1) + " seleccionada: " + distancia + " km, aprox. " + tiempo + " min.";

    mostrarInstrucciones(rutaSeleccionada);
}

function mostrarInstrucciones(ruta) {
    const contenedor = document.getElementById("instruccionesRuta");
    contenedor.replaceChildren();
    if (!ruta.legs || ruta.legs.length === 0) {
        return;
    }

    const panel = document.createElement("div");
    panel.className = "instrucciones-panel";

    const titulo = document.createElement("h4");
    titulo.textContent = "Instrucciones del recorrido";
    panel.appendChild(titulo);

    const lista = document.createElement("ol");
    lista.className = "instrucciones-lista";

    ruta.legs.forEach(function (tramo) {
        (tramo.steps || []).forEach(function (paso) {
            const li = document.createElement("li");
            const accion = paso.maneuver ? paso.maneuver.type : "continuar";
            const via = paso.name && paso.name.trim() !== "" ? paso.name : "Continuar por la vía";
            const distKm = (paso.distance / 1000).toFixed(2);
            li.textContent = accion + " — " + via + " (" + distKm + " km)";
            lista.appendChild(li);
        });
    });

    panel.appendChild(lista);
    contenedor.appendChild(panel);
}

function limpiarRutas() {
    rutasDibujadas.forEach(function (linea) {
        mapa.removeLayer(linea);
    });
    rutasDibujadas = [];
}

document.getElementById("criterio").addEventListener("change", function () {
    if (rutasDisponibles.length > 0) {
        seleccionarMejorRuta(rutasDisponibles);
    }
});

document.addEventListener("DOMContentLoaded", cargarAgencias);
