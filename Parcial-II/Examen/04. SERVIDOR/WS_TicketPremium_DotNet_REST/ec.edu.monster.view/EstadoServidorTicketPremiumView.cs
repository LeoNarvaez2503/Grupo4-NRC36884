namespace ec.edu.monster.view
{
    public static class EstadoServidorTicketPremiumView
    {
        public static string RenderizarHtml(bool dbOk, string dbMsg, bool fifaOk, string fifaMsg, bool bancoOk, string bancoMsg)
        {
            static string Badge(bool ok, string txt) => ok
                ? $"<span style='background:#dcfce7;color:#166534;padding:4px 10px;border-radius:999px;font-weight:700;'>OK — {System.Net.WebUtility.HtmlEncode(txt)}</span>"
                : $"<span style='background:#fee2e2;color:#991b1b;padding:4px 10px;border-radius:999px;font-weight:700;'>ERROR — {System.Net.WebUtility.HtmlEncode(txt)}</span>";

            return $@"<!DOCTYPE html>
<html lang='es'>
<head>
  <meta charset='utf-8'/>
  <title>WS_TicketPremium_DotNet_REST - ec.edu.monster</title>
  <style>
    body {{ font-family:'Segoe UI',sans-serif; background:#0b1221; color:#f8fafc; margin:0; padding:28px; }}
    .box {{ max-width:960px; margin:auto; background:#0f1c33; border:1px solid #233554; border-radius:12px; padding:24px; }}
    h1 {{ margin-top:0; color:#d4af37; font-size:22px; }}
    a {{ color:#38bdf8; font-weight:700; }}
    table {{ width:100%; border-collapse:collapse; margin-top:16px; background:#0b1221; border-radius:8px; overflow:hidden; }}
    th, td {{ padding:12px; border-bottom:1px solid #1e293b; text-align:left; font-size:14px; }}
    th {{ background:#162744; color:#e0b84f; }}
  </style>
</head>
<body>
  <div class='box'>
    <h1>Servidor RESTful .NET (ASP.NET Core Web API) — TicketPremium FIFA 2026 (ec.edu.monster)</h1>
    <p>API REST Base: <a href='/api/partidos'>http://localhost:5230/api/partidos</a> | Swagger OpenAPI: <a href='/swagger'>http://localhost:5230/swagger</a></p>
    <table>
      <thead><tr><th>Servicio / Recurso</th><th>Endpoint</th><th>Estado</th></tr></thead>
      <tbody>
        <tr><td>Base de Datos Comercializadora</td><td>TicketPremiumDB_Narvaez (AWS RDS)</td><td>{Badge(dbOk, dbMsg)}</td></tr>
        <tr><td>API REST FIFA</td><td>http://localhost:5210/api/fifa</td><td>{Badge(fifaOk, fifaMsg)}</td></tr>
        <tr><td>API REST Core Bancario</td><td>http://localhost:5220/api/banco</td><td>{Badge(bancoOk, bancoMsg)}</td></tr>
        <tr><td>Mashups Integrados</td><td colspan='2'>Frankfurter API v2 (Divisas) • QRCoder (Pagos QR) • Leaflet/OSM/OSRM (16 Estadios) • Template Estadio</td></tr>
      </tbody>
    </table>
  </div>
</body>
</html>";
        }
    }
}
