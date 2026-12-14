using ec.edu.monster.controller;
using ec.edu.monster.model;

namespace ec.edu.monster.view
{
    public partial class LoginView : ContentPage
    {
        private readonly AppControlador _ctrl = new();

        public LoginView()
        {
            InitializeComponent();
            TxtEndpoint.Text = _ctrl.EndpointActual;
            BtnTheme.Text = FifaThemeMaui.ThemeButtonText;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            BtnTheme.Text = FifaThemeMaui.ThemeButtonText;
        }

        private void OnToggleTheme(object? sender, EventArgs e)
        {
            FifaThemeMaui.Toggle();
            BtnTheme.Text = FifaThemeMaui.ThemeButtonText;
        }

        private void OnPresetAdmin(object? s, EventArgs e) { TxtUsuario.Text = "1712345675"; TxtClave.Text = "Monster9"; }
        private void OnPresetMaria(object? s, EventArgs e) { TxtUsuario.Text = "1718765439"; TxtClave.Text = "cliente123"; }
        private void OnPresetAna(object? s, EventArgs e) { TxtUsuario.Text = "1712345683"; TxtClave.Text = "cliente123"; }
        private void OnPresetPedro(object? s, EventArgs e) { TxtUsuario.Text = "1712345680"; TxtClave.Text = "cliente123"; }

        private async void OnIrRegistroClicked(object? sender, EventArgs e)
        {
            _ctrl.ConfigurarEndpoint(TxtEndpoint.Text?.Trim() ?? _ctrl.EndpointActual);
            await Navigation.PushAsync(new RegistroView(_ctrl, (ced, pwd) =>
            {
                TxtUsuario.Text = ced;
                TxtClave.Text = pwd;
                LblEstado.Text = "Cuenta creada. Ya puedes iniciar sesión.";
            }));
        }

        private async void OnLoginClicked(object? sender, EventArgs e)
        {
            LblEstado.Text = "Conectando vía REST...";
            try
            {
                _ctrl.ConfigurarEndpoint(TxtEndpoint.Text?.Trim() ?? _ctrl.EndpointActual);
                var ses = await _ctrl.LoginAsync(TxtUsuario.Text?.Trim() ?? "", TxtClave.Text ?? "");
                if (!ses.Autenticado)
                {
                    LblEstado.Text = ses.Mensaje;
                    return;
                }
                LblEstado.Text = "";
                await Navigation.PushAsync(new DashboardView(_ctrl));
            }
            catch (Exception ex)
            {
                LblEstado.Text = "Error REST: " + ex.Message;
            }
        }
    }
}
