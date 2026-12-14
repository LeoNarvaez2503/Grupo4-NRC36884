using Microsoft.AspNetCore.Mvc;
using ec.edu.monster.model;

namespace ec.edu.monster.controller
{
    public class MashupsController : BaseWebController
    {
        public IActionResult Divisas(string origen = "USD", string destino = "EUR", decimal monto = 100)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            var res = Soap.ConvertirDivisa(origen, destino, monto <= 0 ? 100 : monto);
            return View(res);
        }

        [HttpGet]
        public IActionResult ConvertirJson(string origen, string destino, decimal monto)
        {
            if (ObtenerUsuario()?.Autenticado != true) return Unauthorized();
            return Json(Soap.ConvertirDivisa(origen, destino, monto <= 0 ? 1 : monto));
        }

        public IActionResult Mapa()
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            var estadios = Soap.ListarEstadiosMapa();
            return View(estadios);
        }

        public IActionResult PagoQR()
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            var u = ObtenerUsuario()!;
            var vm = new PagoQRPageVm
            {
                Historial = Soap.ListarHistorialPagosQR(u.Cedula),
                CuentaBanco = Soap.ConsultarCuentaBancoCliente(u.Cedula)
            };
            return View(vm);
        }

        [HttpPost]
        public IActionResult GenerarQR(string comercio, string concepto, decimal monto)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            var u = ObtenerUsuario()!;
            var qr = Soap.GenerarCodigoQRPago(u.Cedula, comercio, concepto, monto, null);
            var vm = new PagoQRPageVm
            {
                QrGenerado = qr.Exito ? qr : null,
                Error = qr.Exito ? null : qr.Mensaje,
                Historial = Soap.ListarHistorialPagosQR(u.Cedula),
                CuentaBanco = Soap.ConsultarCuentaBancoCliente(u.Cedula)
            };
            return View("PagoQR", vm);
        }

        [HttpPost]
        public IActionResult ConfirmarQR(string codigoQR)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            var u = ObtenerUsuario()!;
            var comp = Soap.ConfirmarPagoQRIndependiente(codigoQR, u.Cedula);
            var vm = new PagoQRPageVm
            {
                Comprobante = comp.Exito ? comp : null,
                Error = comp.Exito ? null : comp.Mensaje,
                Historial = Soap.ListarHistorialPagosQR(u.Cedula),
                CuentaBanco = Soap.ConsultarCuentaBancoCliente(u.Cedula)
            };
            return View("PagoQR", vm);
        }
    }
}
