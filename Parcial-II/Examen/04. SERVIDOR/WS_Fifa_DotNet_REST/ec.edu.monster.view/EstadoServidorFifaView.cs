using ec.edu.monster.model;

namespace ec.edu.monster.view
{
    public static class EstadoServidorFifaView
    {
        public static string RenderizarHtml(bool ok, string detalle, List<PartidoFifaDto> partidos)
        {
            string estadoBadge = ok
                ? $"<span style='background:#dcfce7;color:#166534;padding:4px 10px;border-radius:999px;font-weight:700;'>CONECTADO — {System.Net.WebUtility.HtmlEncode(detalle)}</span>"
                : $"<span style='background:#fee2e2;color:#991b1b;padding:4px 10px;border-radius:999px;font-weight:700;'>ERROR — {System.Net.WebUtility.HtmlEncode(detalle)}</span>";

            var filas = string.Join("", partidos.Take(10).Select(p =>
                $"<tr><td><b>{p.Codigo}</b></td><td>{System.Net.WebUtility.HtmlEncode(p.EquipoLocal)} vs {System.Net.WebUtility.HtmlEncode(p.EquipoVisitante)}</td><td>{p.FechaHora}</td><td>{p.EstadioCodigo}</td><td>{p.TotalDisponibles}</td></tr>"));

            return $@"<!DOCTYPE html>
<html lang='es'>
<head>
  <meta charset='utf-8'/>
  <title>WS_Fifa_DotNet_REST - ec.edu.monster</title>
  <style>
    body {{ font-family:'Segoe UI',sans-serif; background:#0b1221; color:#f8fafc; margin:0; padding:28px; }}
    .box {{ max-width:980px; margin:auto; background:#0f1c33; border:1px solid #233554; border-radius:12px; padding:24px; }}
    h1 {{ margin-top:0; color:#d4af37; font-size:22px; }}
    a {{ color:#38bdf8; font-weight:700; }}
    table {{ width:100%; border-collapse:collapse; margin-top:16px; background:#0b1221; border-radius:8px; overflow:hidden; }}
    th, td {{ padding:10px 12px; border-bottom:1px solid #1e293b; text-align:left; font-size:14px; }}
    th {{ background:#162744; color:#e0b84f; }}
  </style>
</head>
<body>
  <div class='box'>
    <h1>Servidor RESTful .NET (ASP.NET Core Web API) — Federación de Fútbol FIFA 2026 (ec.edu.monster)</h1>
    <p>Estado BDD: {estadoBadge}</p>
    <p>Fecha de referencia configurada: <b>{FifaBddModel.ObtenerFechaReferencia():dd/MM/yyyy}</b> | Partidos disponibles: <b>{partidos.Count}</b></p>
    <p>API REST Base: <a href='/api/fifa/partidos'>/api/fifa/partidos</a> | Documentación OpenAPI: <a href='/swagger'>/swagger</a></p>
    <table>
      <thead><tr><th>Código</th><th>Encuentro</th><th>Fecha (dd/MM/yyyy)</th><th>Estadio</th><th>Disponibles</th></tr></thead>
      <tbody>{filas}</tbody>
    </table>
  </div>
</body>
</html>";
        }
    }
}
