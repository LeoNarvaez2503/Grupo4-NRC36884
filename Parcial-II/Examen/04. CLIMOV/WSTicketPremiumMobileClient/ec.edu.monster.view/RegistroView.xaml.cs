using ec.edu.monster.controller;
using ec.edu.monster.model;

namespace ec.edu.monster.view
{
    public partial class RegistroView : ContentPage
    {
        private readonly AppControlador _ctrl;
        private readonly Action<string, string> _onSuccess;

        public RegistroView(AppControlador ctrl, Action<string, string> onSuccess)
        {
            InitializeComponent();
            _ctrl = ctrl;
            _onSuccess = onSuccess;
            PckGenero.SelectedIndex = 0;
        }

        private async void OnCrearCuentaClicked(object? sender, EventArgs e)
        {
            LblMsg.Text = "Registrando...";
            try
            {
                var r = await _ctrl.RegistrarClienteAsync(new ClienteDto
                {
                    Cedula = TxtCedula.Text?.Trim() ?? "",
                    Nombre = TxtNombre.Text?.Trim() ?? "",
                    Apellido = TxtApellido.Text?.Trim() ?? "",
                    FechaNacimiento = TxtFechaNac.Text?.Trim() ?? "01/01/1995",
                    Genero = PckGenero.SelectedItem?.ToString() ?? "MASCULINO",
                    Telefono = TxtTelefono.Text?.Trim() ?? "",
                    Email = TxtEmail.Text?.Trim() ?? "",
                    Rol = "CLIENTE"
                }, TxtPassword.Text ?? "");

                if (!r.Exito)
                {
                    LblMsg.Text = r.Mensaje;
                    return;
                }
                _onSuccess(TxtCedula.Text?.Trim() ?? "", TxtPassword.Text ?? "");
                await Navigation.PopAsync();
            }
            catch (Exception ex)
            {
                LblMsg.Text = "Error: " + ex.Message;
            }
        }

        private async void OnVolverClicked(object? sender, EventArgs e) => await Navigation.PopAsync();
    }
}
