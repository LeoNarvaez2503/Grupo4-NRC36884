using ec.edu.monster.model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace ec.edu.monster.controller;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MashupsController(IMemoryCache cache) : Controller
{
    private const string PagoIncierto = "Compruebe el extracto antes de repetir el pago. El servidor no confirmó el resultado.";
    private static readonly object Sesiones = new();
    private readonly AppControlador banco = new();

    [HttpGet]
    public IActionResult Index(string? cuenta)
    {
        var sesion = AppControlador.LeerSesionCookie(Request);
        if (sesion is null)
            return RedirectToAction("Index", "Login");

        var historial = PagosSesion();
        lock (historial)
        {
            return View("~/ec.edu.monster.view/Mashups.cshtml", new PantallaMashups(Mashups.EsCuenta(cuenta) ? cuenta! : "",
                historial.Values.OfType<Comprobante>().Reverse().ToArray()));
        }
    }

    [HttpGet]
    public IActionResult Mapa() => SinSesion() ? Unauthorized() :
        Content(Mashups.Html("MapaAgencias.html"), "text/html; charset=utf-8");

    [HttpGet]
    public IActionResult Saldo(string? cuenta)
    {
        if (SinSesion()) return Unauthorized();
        if (!Mashups.EsCuenta(cuenta)) return BadRequest("Seleccione una cuenta válida.");
        var actual = banco.BuscarCuentaPorNumero(cuenta!);
        return actual is null ? NotFound("No se encontró la cuenta.") :
            Json(new { actual.Saldo, actual.Moneda });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Convertir(string origen, string destino, string monto)
    {
        if (SinSesion()) return Unauthorized();

        try
        {
            var conversion = await Mashups.ConvertirAsync(origen, destino, monto, HttpContext.RequestAborted);
            return Json(new { mensaje = conversion.ToString() });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult LeerQr(string? payload)
    {
        if (SinSesion()) return Unauthorized();
        try
        {
            var comercio = Mashups.LeerComercio(payload);
            return Json(new { comercio, imagen = Convert.ToBase64String(Mashups.GenerarQr(comercio.Payload)) });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Pagar(Guid solicitud, string? origen, string? payload, string? monto)
    {
        var sesion = AppControlador.LeerSesionCookie(Request);
        if (sesion is null) return Unauthorized();
        if (solicitud == Guid.Empty) return BadRequest("Identificador de pago inválido.");

        try
        {
            origen = origen?.Trim() ?? "";
            var comercio = Mashups.LeerComercio(payload);
            Mashups.ValidarPago(origen, comercio);
            var importe = Mashups.LeerMonto(monto, pago: true);
            var historial = PagosSesion();
            lock (historial)
            {
                if (historial.TryGetValue(solicitud, out var anterior))
                {
                    if (anterior is null) return StatusCode(503, PagoIncierto);
                    if (anterior.Origen != origen || anterior.Comercio != comercio || anterior.Monto != importe)
                        return Conflict("La solicitud ya se usó para otro pago. Recargue la página.");
                    return Json(new { mensaje = anterior.ToString(), siguiente = Guid.NewGuid() });
                }

                historial.Add(solicitud, null);
                var resultado = banco.Transferir(origen, comercio.Cuenta, (double)importe,
                    sesion.IdEmpleado, sesion.Ventanilla);
                if (!resultado.Exito)
                {
                    if (resultado.Codigo == "ERROR_RED" || resultado.Codigo.StartsWith("HTTP_5", StringComparison.Ordinal))
                        return StatusCode(503, PagoIncierto);
                    historial.Remove(solicitud);
                    return BadRequest(resultado.Mensaje);
                }

                var comprobante = new Comprobante(resultado.NumeroOperacion, comercio, origen, importe,
                    resultado.SaldoActual, resultado.FechaHora);
                historial[solicitud] = comprobante;
                return Json(new { mensaje = comprobante.ToString(), siguiente = Guid.NewGuid() });
            }
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    private bool SinSesion() => AppControlador.LeerSesionCookie(Request) is null;

    private Dictionary<Guid, Comprobante?> PagosSesion()
    {
        lock (Sesiones)
        {
            return cache.GetOrCreate(AppControlador.IdSesionCookie(Request), entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(8);
                return new Dictionary<Guid, Comprobante?>();
            })!;
        }
    }
}

public sealed record PantallaMashups(string Cuenta, IReadOnlyList<Comprobante> Historial);
