namespace ec.edu.monster.view
{
    public static class EstadoServidorBancoView
    {
        public static string RenderizarHtml(bool ok, string detalle)
        {
            string estadoBadge = ok
                ? $"<span style='background:#dcfce7;color:#166534;padding:4px 10px;border-radius:999px;font-weight:700;'>CONECTADO — {System.Net.WebUtility.HtmlEncode(detalle)}</span>"
                : $"<span style='background:#fee2e2;color:#991b1b;padding:4px 10px;border-radius:999px;font-weight:700;'>ERROR — {System.Net.WebUtility.HtmlEncode(detalle)}</span>";

            return $@"<!DOCTYPE html>
<html lang='es'>
<head>
  <meta charset='utf-8'/>
  <title>WS_Banco_DotNet_REST - ec.edu.monster</title>
  <style>
    body {{ font-family:'Segoe UI',sans-serif; background:#0b1221; color:#f8fafc; margin:0; padding:28px; }}
    .box {{ max-width:920px; margin:auto; background:#0f1c33; border:1px solid #233554; border-radius:12px; padding:24px; }}
    h1 {{ margin-top:0; color:#d4af37; font-size:22px; }}
    a {{ color:#38bdf8; font-weight:700; }}
    ul {{ line-height:1.8; }}
  </style>
</head>
<body>
  <div class='box'>
    <h1>Servidor RESTful .NET (ASP.NET Core Web API) — Core Bancario y Crédito (ec.edu.monster)</h1>
    <p>Estado BDD: {estadoBadge}</p>
    <p>API REST Base: <a href='/api/banco/cuentas/1712345675'>/api/banco</a> | Documentación OpenAPI: <a href='/swagger'>/swagger</a></p>
    <h3>Reglas del Módulo de Crédito Directo</h3>
    <ul>
      <li>Tasa anual fija: <b>16.5%</b> (1.375% mensual), plazo permitido: <b>3 a 18 meses</b>.</li>
      <li>Cupo máximo: <b>((Promedio Depósitos 3M − Promedio Retiros 3M) × 30%) × 6</b>.</li>
      <li>4 Reglas: Cliente comercializadora/activo + Depósito en último mes + Masculino ≥ 25 años + Sin crédito activo.</li>
      <li>Soporte transaccional REST para Pagos QR con débito en cuenta bancaria.</li>
    </ul>
  </div>
</body>
</html>";
        }
    }
}
