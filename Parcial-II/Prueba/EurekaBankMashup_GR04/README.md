# EurekaBankMashup_GR04 (Parte 1)

Aplicación web **Mashup** del **Grupo 04 (`GR04`)** desarrollada en **Java 21**, **Jakarta EE**, **Hibernate ORM 6.6**, **MySQL en AWS RDS** y consumo de la API REST externa **Frankfurter v2**, siguiendo el patrón arquitectónico **MVC**, los principios de **POO** y la convención académica **`ec.edu.monster`**.

## Arquitectura del proyecto (`ec.edu.monster`)

| Paquete / Carpeta | Responsabilidad |
|---|---|
| `ec.edu.monster.config` | Configuración de persistencia (`JpaUtil`, `AwsRdsConnectionProvider`, `AppLifecycleListener`) |
| `ec.edu.monster.model` | Entidades JPA (`Cliente`, `Usuario`, `Cuenta`, `Movimiento`) y modelos de dominio (`TasaCambio`, `Conversion`) |
| `ec.edu.monster.repository` | Acceso a datos JPA (`ClienteRepository`, `UsuarioRepository`, `CuentaRepository`, `MovimientoRepository`) |
| `ec.edu.monster.service` | Lógica de negocio, transacciones ACID con `LockModeType.PESSIMISTIC_WRITE`, autenticación BCrypt exacta en mayúsculas y conversión (`ClienteService`, `CuentaService`, `MovimientoService`, `ConversionService`) |
| `ec.edu.monster.integration` | Integración REST polimórfica (`ExchangeRateProvider`, `FrankfurterClient`) contra `https://api.frankfurter.dev/v2/rate/{origen}/{destino}` |
| `ec.edu.monster.controller` | Controladores Servlet MVC (`LoginServlet`, `LogoutServlet`, `DashboardServlet`, `CuentaServlet`, `MovimientoServlet`, `ConversionServlet`) |
| `src/main/webapp/WEB-INF/views/` | Vistas JSP con JSTL (`login.jsp`, `dashboard.jsp`, `cuentas.jsp`, `movimientos.jsp`, `conversion.jsp`) |
| `sql/BDD_EUREKABANK_MASHUP_GR04.sql` | Script DDL + DML del esquema independiente en AWS RDS |

## Base de datos en AWS RDS

- **Endpoint:** `database-1.cjq6q8wk86a7.sa-east-1.rds.amazonaws.com:3306`
- **Base de datos:** `eurekabank_mashup_db` (independiente de `eurekabank_db`, creada en la misma instancia RDS sin costo adicional)
- **Usuario de aplicación (mínimos privilegios):** `eureka_app` (`SELECT, INSERT, UPDATE, DELETE` únicamente sobre `eurekabank_mashup_db.*`)
- **Cifrado:** TLS obligatorio (`sslMode=REQUIRED&fallbackToSystemKeyStore=false`)
- **Sobrescritura opcional por variables de entorno:** `EUREKA_DB_URL`, `EUREKA_DB_USER`, `EUREKA_DB_PASSWORD`

## Login obligatorio (respetando mayúsculas exactas)

La aplicación siempre inicia en la pantalla de **LOGIN** (`/login`) y bloquea el acceso a cualquier vista interna si no existe sesión autenticada.

| Campo | Valor |
|---|---|
| **Usuario** | `MONSTER` |
| **Contraseña** | `MONSTER9` |

- `MONSTER` (`James P. Sullivan (MONSTER)`): cuenta `22000012345` (`AHORROS`, USD 2500.00, `ACTIVA`) y cuenta `22000054321` (`CORRIENTE`, USD 500.00, `INACTIVA`).
- Validación estricta de mayúsculas (`monster`/`MONSTER9` o `MONSTER`/`monster9` son rechazados con mensaje de error controlado).

## Ejecución y pruebas

1. **En Apache NetBeans:** abrir el proyecto Maven `EurekaBankMashup_GR04`, ejecutar **Clean and Build** y luego **Run** sobre Payara Server.
2. **Por línea de comandos (Maven de NetBeans):**
   ```powershell
   & "C:\Program Files\Apache NetBeans\java\maven\bin\mvn.cmd" clean package
   ```
3. **URL de la aplicación desplegada:** `http://localhost:8080/EurekaBankMashup_GR04/`

## Checklist de entrega (GR04)

- [x] Nomenclatura de grupo `GR04` en proyecto, artefacto WAR, pruebas y script SQL.
- [x] Convención `monster` mantenida en `groupId` (`ec.edu.monster`), paquetes (`ec.edu.monster.*`) y usuario (`MONSTER`).
- [x] La aplicación inicia obligatoriamente en la pantalla de LOGIN.
- [x] El login funciona estrictamente con `MONSTER` / `MONSTER9` (validado con BCrypt contra AWS RDS) y rechaza credenciales incorrectas o en minúsculas.
