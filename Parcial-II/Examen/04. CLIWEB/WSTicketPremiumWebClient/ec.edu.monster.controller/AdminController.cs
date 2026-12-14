using Microsoft.AspNetCore.Mvc;
using ec.edu.monster.model;

namespace ec.edu.monster.controller
{
    public class AdminController : BaseWebController
    {
        private AdminPageVm CargarVm(string tab, string? partidoReporte = null, string? msg = null)
        {
            var vm = new AdminPageVm
            {
                Tab = tab,
                Mensaje = msg ?? TempData["AdminMsg"]?.ToString()
            };

            // Cargar solo los datos de la pestaña activa (de 6 llamadas SOAP a 1-2)
            switch (tab)
            {
                case "paises":
                    vm.Paises = Soap.ListarPaises();
                    break;
                case "estadios":
                    vm.Estadios = Soap.ListarEstadios();
                    vm.Paises = Soap.ListarPaises();
                    break;
                case "localidades":
                    vm.Localidades = Soap.ListarLocalidades(null);
                    vm.Estadios = Soap.ListarEstadios();
                    break;
                case "clientes":
                    vm.Clientes = Soap.ListarClientes();
                    break;
                case "reporte":
                    vm.Partidos = Soap.ListarTodosPartidos();
                    vm.PartidoReporte = string.IsNullOrWhiteSpace(partidoReporte) ? (vm.Partidos.FirstOrDefault()?.Codigo ?? "PAR-001") : partidoReporte;
                    vm.Reporte = Soap.ObtenerReporteVentasPartido(vm.PartidoReporte);
                    break;
                default:
                    vm.Tab = "partidos";
                    vm.Partidos = Soap.ListarTodosPartidos();
                    vm.Estadios = Soap.ListarEstadios();
                    break;
            }
            return vm;
        }

        public IActionResult Index(string tab = "partidos", string? partidoReporte = null)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            return View(CargarVm(tab, partidoReporte));
        }

        [HttpPost]
        public IActionResult GuardarPais(PaisDto pais)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            TempData["AdminMsg"] = Soap.GuardarPais(pais).Mensaje;
            return RedirectToAction("Index", new { tab = "paises" });
        }

        [HttpPost]
        public IActionResult EliminarPais(string codigo)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            TempData["AdminMsg"] = Soap.EliminarPais(codigo).Mensaje;
            return RedirectToAction("Index", new { tab = "paises" });
        }

        [HttpPost]
        public IActionResult GuardarEstadio(EstadioDto estadio)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            TempData["AdminMsg"] = Soap.GuardarEstadio(estadio).Mensaje;
            return RedirectToAction("Index", new { tab = "estadios" });
        }

        [HttpPost]
        public IActionResult EliminarEstadio(string codigo)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            TempData["AdminMsg"] = Soap.EliminarEstadio(codigo).Mensaje;
            return RedirectToAction("Index", new { tab = "estadios" });
        }

        [HttpPost]
        public IActionResult GuardarLocalidad(LocalidadDto localidad)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            TempData["AdminMsg"] = Soap.GuardarLocalidad(localidad).Mensaje;
            return RedirectToAction("Index", new { tab = "localidades" });
        }

        [HttpPost]
        public IActionResult EliminarLocalidad(string codigo)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            TempData["AdminMsg"] = Soap.EliminarLocalidad(codigo).Mensaje;
            return RedirectToAction("Index", new { tab = "localidades" });
        }

        [HttpPost]
        public IActionResult GuardarPartido(PartidoCatalogoDto partido)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            TempData["AdminMsg"] = Soap.GuardarPartido(partido).Mensaje;
            PartidosController.InvalidarCache();
            return RedirectToAction("Index", new { tab = "partidos" });
        }

        [HttpPost]
        public IActionResult EliminarPartido(string codigo)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            TempData["AdminMsg"] = Soap.EliminarPartido(codigo).Mensaje;
            PartidosController.InvalidarCache();
            return RedirectToAction("Index", new { tab = "partidos" });
        }

        [HttpPost]
        public IActionResult GuardarCliente(ClienteDto cliente, string? password)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            TempData["AdminMsg"] = Soap.GuardarClienteAdmin(cliente, password).Mensaje;
            return RedirectToAction("Index", new { tab = "clientes" });
        }

        [HttpPost]
        public IActionResult EliminarCliente(string cedula)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            TempData["AdminMsg"] = Soap.EliminarCliente(cedula).Mensaje;
            return RedirectToAction("Index", new { tab = "clientes" });
        }
    }
}
