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
