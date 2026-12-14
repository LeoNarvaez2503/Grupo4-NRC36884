# TicketPremium FIFA 2026 — RESTful .NET + AWS RDS SQL Server (GR04)

Sistema distribuido implementado en **.NET 10 + ASP.NET Core Web API (RESTful JSON + Swagger)** con persistencia en **Amazon RDS SQL Server** (`FifaDB_Narvaez`, `BancoDB_Narvaez`, `TicketPremiumDB_Narvaez`), arquitectura **MVC (`ec.edu.monster`)**, **3 servidores RESTful independientes**, **4 clientes (`CLICON`, `CLIESC`, `CLIWEB`, `CLIMOV`)** y **4 Mashups** (Template interactivo del estadio, Conversión de Divisas Frankfurter API v2, Mapa Leaflet/OSM/OSRM de los 16 estadios sede, y Pagos QR con `QRCoder`).

## Arquitectura y Puertos
| Componente | Ruta | Puerto / Endpoint |
| :--- | :--- | :--- |
| API REST Federación FIFA | `04. SERVIDOR/WS_Fifa_DotNet_REST` | `http://localhost:5210/api/fifa` (`/swagger`) |
| API REST Core Bancario y Crédito | `04. SERVIDOR/WS_Banco_DotNet_REST` | `http://localhost:5220/api/banco` (`/swagger`) |
| API REST TicketPremium (Orquestador) | `04. SERVIDOR/WS_TicketPremium_DotNet_REST` | `http://localhost:5230/api` (`/swagger`) |
| Cliente Web MVC (CLIWEB) | `04. CLIWEB/WSTicketPremiumWebClient` | `http://localhost:5231/` |
| Cliente Consola (CLICON) | `04. CLICON/WSTicketPremiumConsoleClient` | Consola C# (`HttpClient` REST) |
| Cliente Escritorio (CLIESC) | `04. CLIESC/WSTicketPremiumDesktopClient` | Windows Forms (`HttpClient` REST) |
| Cliente Móvil (CLIMOV) | `04. CLIMOV/WSTicketPremiumMobileClient` | .NET MAUI Windows / Android (`HttpClient` REST) |

## Inicio Rápido
```powershell
cd "C:\Users\MeatPuppets\Desktop\Last Dance\Arqui\Grupo4-NRC36884\Parcial-II\Examen"
.\iniciar_servidores.ps1
```

## Credenciales de Prueba
- **Admin:** `Monster` o `1712345675` | Clave `Monster9` (Crédito directo aprobado hasta `$5,400.00`)
- **Cliente Aprobado:** `1718765439` | Clave `cliente123` (Maria Garcia, cupo `$3,960.00`)
- **Cliente Femenino < 25 años (Aprobada):** `1712345683` | Clave `cliente123` (Ana Clienta, cupo `$3,600.00`)
- **Rechazo Regla 3 (Hombre < 25):** `1712345680` | Clave `cliente123` (Pedro Ramirez)
- **Rechazo Regla 4 (Crédito activo):** `1709876542` | Clave `cliente123` (Carlos Lopez)
- **Rechazo Regla 2 (Sin depósito 30 días):** `1712345691` | Clave `cliente123` (Pedro Usuario)
- **Rechazo Regla 1 (Inactivo en banco):** `1712345681` | Clave `cliente123` (Ana Lopez)
