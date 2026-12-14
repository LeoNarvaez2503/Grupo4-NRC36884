using Microsoft.AspNetCore.Mvc;
using ec.edu.monster.model;

namespace ec.edu.monster.controller
{
    public class AccountController : BaseWebController
    {
        [HttpGet]
        public IActionResult Login()
        {
            if (ObtenerUsuario()?.Autenticado == true)
                return RedirectToAction("Index", "Home");
            return View();
        }

        [HttpPost]
        public IActionResult Login(string usuario, string password)
        {
            try
            {
                var res = Soap.LoginCliente(usuario, password);
                if (!res.Autenticado)
                {
                    ViewBag.Error = res.Mensaje;
                    return View();
                }
                HttpContext.Session.SetObj(KeyUsuario, res);
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"Error de comunicación REST: {ex.Message}";
                return View();
            }
        }

        [HttpGet]
        public IActionResult Registro() => View();

        [HttpPost]
        public IActionResult Registro(string cedula, string nombre, string apellido, string fechaNacimiento, string genero, string telefono, string email, string password)
        {
            try
            {
                var r = Soap.RegistrarCliente(new ClienteDto
                {
                    Cedula = cedula,
                    Nombre = nombre,
                    Apellido = apellido,
                    FechaNacimiento = fechaNacimiento,
                    Genero = genero,
                    Telefono = telefono,
                    Email = email
                }, password);

                if (!r.Exito)
                {
                    ViewBag.Error = r.Mensaje;
                    return View();
                }
                TempData["Msg"] = "Registro exitoso. Ahora puede iniciar sesión.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View();
            }
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
