using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controller
{
    public class HomeController : BaseWebController
    {
        public IActionResult Index()
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            return View();
        }
    }
}
