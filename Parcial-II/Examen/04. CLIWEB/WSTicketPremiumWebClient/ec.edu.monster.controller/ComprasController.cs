using Microsoft.AspNetCore.Mvc;
using ec.edu.monster.model;

namespace ec.edu.monster.controller
{
    public class ComprasController : BaseWebController
    {
        public IActionResult Index()
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            var u = ObtenerUsuario()!;
            var vm = new ComprasPageVm
            {
                Boletos = Soap.ListarComprasCliente(u.Cedula),
                Creditos = Soap.ConsultarCreditosCliente(u.Cedula),
                CuentaBanco = Soap.ConsultarCuentaBancoCliente(u.Cedula)
            };
            return View(vm);
        }
    }
}
