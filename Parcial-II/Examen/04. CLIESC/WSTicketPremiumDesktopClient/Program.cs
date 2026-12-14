using ec.edu.monster.controller;
using ec.edu.monster.view;

namespace ec.edu.monster
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            var ctrl = new AppControlador();
            while (true)
            {
                using var login = new LoginView(ctrl);
                if (login.ShowDialog() != DialogResult.OK || ctrl.SesionActual == null)
                    break;

                using var dash = new DashboardView(ctrl);
                Application.Run(dash);
                if (!dash.CerrarSesionSolicitado)
                    break;
                ctrl.Logout();
            }
        }
    }
}
