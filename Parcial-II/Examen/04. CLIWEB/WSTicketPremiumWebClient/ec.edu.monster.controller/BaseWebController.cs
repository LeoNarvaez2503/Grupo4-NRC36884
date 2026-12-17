using Microsoft.AspNetCore.Mvc;
using ec.edu.monster.model;

namespace ec.edu.monster.controller
{
    public abstract class BaseWebController : Controller
    {
        protected const string KeyUsuario = "TP_USUARIO";
        protected const string KeyCarrito = "TP_CARRITO";
        protected readonly TicketPremiumRestModel Soap = new();

        protected UsuarioSesionDto? ObtenerUsuario() => HttpContext.Session.GetObj<UsuarioSesionDto>(KeyUsuario);

        protected List<CarritoItemWeb> ObtenerCarrito() =>
            HttpContext.Session.GetObj<List<CarritoItemWeb>>(KeyCarrito) ?? new List<CarritoItemWeb>();

        protected void GuardarCarrito(List<CarritoItemWeb> items) =>
            HttpContext.Session.SetObj(KeyCarrito, items);

        protected List<CarritoItemWeb> SincronizarCarritoNube()
        {
            var u = ObtenerUsuario();
            var locales = ObtenerCarrito();
            if (u == null || !u.Autenticado || string.IsNullOrWhiteSpace(u.Cedula))
                return locales;

            try
            {
                var remotos = Soap.ObtenerCarritoCliente(u.Cedula);
                var mapLocal = locales.ToDictionary(x => x.AsientoCodigo, StringComparer.OrdinalIgnoreCase);
                foreach (var r in remotos)
                {
                    if (mapLocal.TryGetValue(r.AsientoCodigo, out var loc))
                    {
                        if (!string.IsNullOrWhiteSpace(loc.NombreOcupante)) r.NombreOcupante = loc.NombreOcupante;
                        if (!string.IsNullOrWhiteSpace(loc.CedulaOcupante)) r.CedulaOcupante = loc.CedulaOcupante;
                    }
                }
                GuardarCarrito(remotos);
                ViewBag.CarritoCount = remotos.Count;
                return remotos;
            }
            catch
            {
                return locales;
            }
        }

        protected IActionResult? RequiereLogin()
        {
            var u = ObtenerUsuario();
            if (u == null || !u.Autenticado)
                return RedirectToAction("Login", "Account");
            ViewBag.Usuario = u;
            ViewBag.CarritoCount = ObtenerCarrito().Count;
            return null;
        }
    }
}
