using Microsoft.AspNetCore.Mvc;
using ec.edu.monster.model;

namespace ec.edu.monster.controller
{
    public class CarritoController : BaseWebController
    {
        public IActionResult Index()
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            var items = SincronizarCarritoNube();
            var vm = new CarritoPageVm
            {
                Usuario = ObtenerUsuario()!,
                Items = items,
                Subtotal = items.Sum(i => i.PrecioUnitario)
            };
            return View(vm);
        }

        [HttpPost]
        public IActionResult Quitar(string asientoCodigo)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            var items = ObtenerCarrito();
            var item = items.FirstOrDefault(x => x.AsientoCodigo == asientoCodigo);
            if (item != null)
            {
                Soap.LiberarAsientos(new[] { asientoCodigo });
                items.Remove(item);
                GuardarCarrito(items);
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Vaciar()
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            var items = ObtenerCarrito();
            if (items.Count > 0)
            {
                Soap.LiberarAsientos(items.Select(x => x.AsientoCodigo).ToArray());
                GuardarCarrito(new List<CarritoItemWeb>());
            }
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult BuscarCliente(string cedula)
        {
            if (ObtenerUsuario()?.Autenticado != true) return Unauthorized();
            var cli = Soap.ListarClientes().FirstOrDefault(c => c.Cedula == cedula?.Trim());
            if (cli == null) return Json(new { encontrado = false, msg = "Cliente no encontrado." });
            return Json(new { encontrado = true, cedula = cli.Cedula, nombre = $"{cli.Nombre} {cli.Apellido}".Trim(), email = cli.Email });
        }

        [HttpGet]
        public IActionResult EvaluarCredito(string cedula)
        {
            if (ObtenerUsuario()?.Autenticado != true) return Unauthorized();
            var eval = Soap.EvaluarCreditoDirecto(cedula);
            return Json(eval);
        }

        [HttpGet]
        public IActionResult SimularAmortizacion(decimal monto, int plazo)
        {
            if (ObtenerUsuario()?.Autenticado != true) return Unauthorized();
            var tabla = Soap.SimularTablaAmortizacion(monto, plazo);
            return Json(tabla);
        }

        [HttpGet]
        public IActionResult GenerarQRCarrito(string cedula, decimal monto)
        {
            if (ObtenerUsuario()?.Autenticado != true) return Unauthorized();
            var items = SincronizarCarritoNube();
            string concepto = items.Count > 0
                ? "CARRITO|" + string.Join(",", items.Select(x => x.AsientoCodigo))
                : "Compra de boletos FIFA 2026";
            var qr = Soap.GenerarCodigoQRPago(cedula, "TicketPremium FIFA 2027", concepto, monto, null);
            return Json(qr);
        }

        [HttpGet]
        public IActionResult EstadoQRCarrito(string codigoQR)
        {
            if (ObtenerUsuario()?.Autenticado != true) return Unauthorized();
            var st = Soap.ConsultarEstadoQR(codigoQR);
            bool completado = st.Exito && st.Estado == "COMPLETADO";
            if (completado)
            {
                GuardarCarrito(new List<CarritoItemWeb>());
                PartidosController.InvalidarCache();
            }
            return Json(new { completado, facturaNumero = st.FacturaNumero, mensaje = st.Mensaje, monto = st.Monto });
        }

        [HttpPost]
        public IActionResult Pagar(string clienteCedula, string metodoPago, int plazoMeses = 6, string? codigoQR = null)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            var items = ObtenerCarrito();
            if (items.Count == 0) return RedirectToAction("Index");

            string ced = string.IsNullOrWhiteSpace(clienteCedula) ? ObtenerUsuario()!.Cedula : clienteCedula.Trim();
            var sol = new CompraSolicitudDto
            {
                ClienteCedula = ced,
                MetodoPago = metodoPago,
                PlazoMeses = plazoMeses,
                CodigoQR = codigoQR ?? string.Empty,
                Items = items.Select(x => new ItemCompraDto
                {
                    PartidoCodigo = x.PartidoCodigo,
                    LocalidadCodigo = x.LocalidadCodigo,
                    AsientoCodigo = x.AsientoCodigo,
                    PrecioUnitario = x.PrecioUnitario,
                    NombreOcupante = x.NombreOcupante,
                    CedulaOcupante = x.CedulaOcupante
                }).ToList()
            };

            var res = Soap.ProcesarCompra(sol);
            if (res.Exito)
            {
                GuardarCarrito(new List<CarritoItemWeb>());
                PartidosController.InvalidarCache();
                ViewBag.CarritoCount = 0;
            }

            var vm = new CarritoPageVm
            {
                Usuario = ObtenerUsuario()!,
                Items = res.Exito ? new List<CarritoItemWeb>() : items,
                Subtotal = res.Exito ? res.Subtotal : items.Sum(i => i.PrecioUnitario),
                FacturaGenerada = res.Exito ? res : null,
                ErrorMensaje = res.Exito ? null : res.Mensaje
            };
            return View("Index", vm);
        }
    }
}
