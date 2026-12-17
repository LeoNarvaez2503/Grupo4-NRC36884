using ZXing.Net.Maui;

namespace ec.edu.monster.view
{
    public partial class EscanearQrPage : ContentPage
    {
        private readonly Func<string, Task> _onQrDetected;
        private bool _procesado = false;

        public EscanearQrPage(Func<string, Task> onQrDetected)
        {
            InitializeComponent();
            _onQrDetected = onQrDetected;
            BarcodeView.Options = new BarcodeReaderOptions
            {
                Formats = BarcodeFormat.QrCode,
                AutoRotate = true,
                Multiple = false,
                TryHarder = true,
                TryInverted = true
            };
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            _procesado = false;
            try
            {
                var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
                if (status != PermissionStatus.Granted)
                    status = await Permissions.RequestAsync<Permissions.Camera>();

                if (status != PermissionStatus.Granted)
                {
                    LblEstadoCam.Text = "Permiso de cámara denegado. Habilítalo en ajustes del teléfono.";
                    BarcodeView.IsDetecting = false;
                    return;
                }
                BarcodeView.IsDetecting = true;
            }
            catch (Exception ex)
            {
                LblEstadoCam.Text = "Cámara no disponible: " + ex.Message;
            }
        }

        protected override void OnDisappearing()
        {
            BarcodeView.IsDetecting = false;
            BarcodeView.IsTorchOn = false;
            base.OnDisappearing();
        }

        private void OnBarcodesDetected(object? sender, BarcodeDetectionEventArgs e)
        {
            if (_procesado) return;
            var code = e.Results?.FirstOrDefault()?.Value?.Trim();
            if (string.IsNullOrWhiteSpace(code)) return;

            _procesado = true;
            BarcodeView.IsDetecting = false;

            MainThread.BeginInvokeOnMainThread(async () =>
            {
                LblEstadoCam.Text = "✅ QR detectado: " + code;
                await Navigation.PopAsync();
                await _onQrDetected(code);
            });
        }

        private void OnTorchClicked(object? sender, EventArgs e)
        {
            try { BarcodeView.IsTorchOn = !BarcodeView.IsTorchOn; } catch { }
        }

        private void OnSwitchCameraClicked(object? sender, EventArgs e)
        {
            try
            {
                BarcodeView.CameraLocation = BarcodeView.CameraLocation == CameraLocation.Rear
                    ? CameraLocation.Front
                    : CameraLocation.Rear;
            }
            catch { }
        }

        private async void OnCancelarClicked(object? sender, EventArgs e)
        {
            BarcodeView.IsDetecting = false;
            await Navigation.PopAsync();
        }
    }
}
