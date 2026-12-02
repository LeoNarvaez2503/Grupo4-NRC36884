# EurekaBankMashup_GR04 (Partes 1, 2 y 3 Completas)

Aplicación web **Mashup** integral del **Grupo 04 (`GR04`)** desarrollada en **Java 21**, **Jakarta EE**, **Hibernate ORM 6.6**, **MySQL en AWS RDS**, **ZXing**, **Leaflet + OpenStreetMap + OSRM** y **Frankfurter API v2**, siguiendo el patrón **MVC**, **POO** y la convención académica **`ec.edu.monster`** con interfaz temática sobria de **Monsters University**.

## Módulos implementados

1. **Parte 1 — Core Bancario + Conversión Monetaria (Mashup REST):**
   - Login obligatorio y estricto en mayúsculas (`MONSTER` / `MONSTER9`) con **BCrypt** y protección contra fijación de sesión.
   - Consulta de cuentas, saldos, depósitos y retiros con transacciones ACID + `LockModeType.PESSIMISTIC_WRITE` y tokens CSRF.
   - Historial de movimientos con verificación de propiedad (HTTP 403 anti-IDOR).
   - Conversión de divisas en vivo consumiendo `https://api.frankfurter.dev/v2/rate/{origen}/{destino}` con fecha de referencia y caché en memoria.
2. **Parte 2 — Pagos mediante Códigos QR a Establecimientos Comerciales:**
   - Tablas `establecimientos`, `codigos_qr` y `pagos` en AWS RDS.
   - Generación dinámica de imágenes PNG QR con **ZXing** (`/qr/imagen?id=...`).
   - Escáner con cámara (`html5-qrcode`) + ingreso manual + catálogo de comercios afiliados (`/pago-qr`).
   - Confirmación explícita, idempotencia vinculada al servidor, bloqueo ascendente anti-deadlock, débito/crédito atómico ACID, comprobante electrónico imprimible (`/pago/comprobante`), historial (`/pagos/historial`) y anulación auditada (RF21).
3. **Parte 3 — Mashup Localizador de Agencias y Mejor Ruta:**
   - Tabla `agencias` en AWS RDS con 5 agencias activas en Quito/Valle (+ 1 inactiva de prueba).
   - Endpoint REST JSON `/api/agencias` con DTO (`AgenciaDTO` + **Gson**).
   - Mapa interactivo `/agencias` con **Leaflet + OpenStreetMap**, **Geolocation API** (y selección manual / clic en mapa), cálculo de rutas alternativas con **OSRM**, selector de criterio (*más rápida*, *más corta*, *equilibrada*) e instrucciones de recorrido paso a paso.

## Base de datos en AWS RDS

- **Endpoint:** `database-1.cjq6q8wk86a7.sa-east-1.rds.amazonaws.com:3306`
- **Esquema:** `eurekabank_mashup_db` (8 tablas: `clientes`, `usuarios`, `cuentas`, `movimientos`, `establecimientos`, `codigos_qr`, `pagos`, `agencias`) — script en [sql/BDD_EUREKABANK_MASHUP_GR04.sql](sql/BDD_EUREKABANK_MASHUP_GR04.sql).
- **Usuario de aplicación (mínimos privilegios):** `eureka_app` sobre TLS (`sslMode=REQUIRED&fallbackToSystemKeyStore=false`).

## Credenciales de acceso (mayúsculas exactas)

| Campo | Valor |
|---|---|
| **Usuario** | `MONSTER` |
| **Contraseña** | `MONSTER9` |

- **URL desplegada en Payara 7:** `http://localhost:8080/EurekaBankMashup_GR04/`
