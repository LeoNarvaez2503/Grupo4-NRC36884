using FlashCap;
using ZXing;
using ZXing.Common;
using ZXing.Windows.Compatibility;

namespace ec.edu.monster.view
{
    public class EscanearQrCamaraDialog : Form
    {
        public string? CodigoDetectado { get; private set; }

        private readonly ComboBox _cmbCamaras = new() { Width = 280, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(9, 19, 38), ForeColor = Color.White };
        private readonly PictureBox _picPreview = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black };
        private readonly Label _lblEstado = new() { Dock = DockStyle.Bottom, Height = 34, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(240, 204, 107), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };

        private CaptureDeviceDescriptor[] _devices = Array.Empty<CaptureDeviceDescriptor>();
        private CaptureDevice? _device;
        private readonly BarcodeReader _reader = new()
        {
            AutoRotate = true,
            Options = new DecodingOptions
            {
                TryHarder = true,
                TryInverted = true,
                PossibleFormats = new List<BarcodeFormat> { BarcodeFormat.QR_CODE }
            }
        };
        private int _frameCount = 0;
        private volatile bool _cerrando = false;

        public EscanearQrCamaraDialog()
        {
            Text = "Escanear Código QR con Cámara — TicketPremium FIFA 2026";
            Size = new Size(640, 520);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.FromArgb(7, 13, 25);
            ForeColor = Color.FromArgb(241, 245, 249);

            var topBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, BackColor = Color.FromArgb(13, 24, 45), Padding = new Padding(10, 8, 10, 6) };
            var btnConectar = new Button
            {
                Text = "CONECTAR CÁMARA",
                AutoSize = true,
                Height = 28,
                Padding = new Padding(8, 0, 8, 0),
                BackColor = Color.FromArgb(217, 178, 76),
                ForeColor = Color.FromArgb(11, 18, 33),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnConectar.FlatAppearance.BorderSize = 0;
            btnConectar.Click += async (_, _) => await IniciarCamaraSeleccionadaAsync();

            var btnArchivo = new Button
            {
                Text = "LEER DESDE ARCHIVO",
                AutoSize = true,
                Height = 28,
                Padding = new Padding(8, 0, 8, 0),
                BackColor = Color.FromArgb(13, 24, 45),
                ForeColor = Color.FromArgb(217, 178, 76),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnArchivo.FlatAppearance.BorderColor = Color.FromArgb(217, 178, 76);
            btnArchivo.Click += (_, _) => CargarDesdeArchivo();

            topBar.Controls.Add(new Label { Text = "Cámara:", AutoSize = true, Margin = new Padding(0, 6, 4, 0), ForeColor = Color.FromArgb(148, 163, 184) });
            topBar.Controls.Add(_cmbCamaras);
            topBar.Controls.Add(btnConectar);
            topBar.Controls.Add(btnArchivo);

            _picPreview.Paint += (_, e) =>
            {
                int box = Math.Min(_picPreview.Width, _picPreview.Height) / 2;
                int x = (_picPreview.Width - box) / 2;
                int y = (_picPreview.Height - box) / 2;
                using var pen = new Pen(Color.FromArgb(240, 204, 107), 3);
                e.Graphics.DrawRectangle(pen, x, y, box, box);
            };

            _lblEstado.Text = "Buscando cámaras disponibles...";
            Controls.Add(_picPreview);
            Controls.Add(_lblEstado);
            Controls.Add(topBar);

            Shown += async (_, _) => await CargarCamarasYArrancarAsync();
            FormClosing += async (_, _) =>
            {
                _cerrando = true;
                await DetenerCamaraAsync();
            };
        }

        private async Task CargarCamarasYArrancarAsync()
        {
            try
            {
                var cap = new CaptureDevices();
                _devices = cap.EnumerateDescriptors().Where(d => d.Characteristics.Length > 0).ToArray();
                _cmbCamaras.Items.Clear();
                foreach (var d in _devices) _cmbCamaras.Items.Add(d.Name);
                if (_devices.Length == 0)
                {
                    _lblEstado.Text = "No se detectó ninguna cámara web. Puedes usar 'LEER DESDE ARCHIVO'.";
                    return;
                }
                _cmbCamaras.SelectedIndex = 0;
                await IniciarCamaraSeleccionadaAsync();
            }
            catch (Exception ex)
            {
                _lblEstado.Text = "Error enumerando cámaras: " + ex.Message;
            }
        }

        private async Task IniciarCamaraSeleccionadaAsync()
        {
            await DetenerCamaraAsync();
            int idx = _cmbCamaras.SelectedIndex;
            if (idx < 0 || idx >= _devices.Length) return;

            try
            {
                var desc = _devices[idx];
                var ch = desc.Characteristics
                    .OrderBy(c => Math.Abs(c.Width - 640) + Math.Abs(c.Height - 480))
                    .First();

                _lblEstado.Text = $"Iniciando {desc.Name} ({ch.Width}x{ch.Height})...";
                _device = await desc.OpenAsync(ch, OnFrameArrived);
                await _device.StartAsync();
                _lblEstado.Text = "Cámara activa: enfoca el código QR dentro del recuadro dorado.";
            }
            catch (Exception ex)
            {
                _lblEstado.Text = "No se pudo abrir la cámara: " + ex.Message;
            }
        }

        private void OnFrameArrived(PixelBufferScope bufferScope)
        {
            if (_cerrando || !string.IsNullOrEmpty(CodigoDetectado)) return;
            try
            {
                byte[] imageBytes = bufferScope.Buffer.CopyImage();
                using var ms = new MemoryStream(imageBytes);
                using var bmp = new Bitmap(ms);
                var previewBmp = (Bitmap)bmp.Clone();

                int f = Interlocked.Increment(ref _frameCount);
                string? decoded = null;
                if (f % 3 == 0)
                {
                    var res = _reader.Decode(bmp);
                    if (res != null && !string.IsNullOrWhiteSpace(res.Text))
                        decoded = res.Text.Trim();
                }

                if (!_cerrando && !IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(() =>
                    {
                        if (_cerrando || IsDisposed) { previewBmp.Dispose(); return; }
                        var old = _picPreview.Image;
                        _picPreview.Image = previewBmp;
                        old?.Dispose();

                        if (!string.IsNullOrEmpty(decoded) && string.IsNullOrEmpty(CodigoDetectado))
                        {
                            CodigoDetectado = decoded;
                            _lblEstado.ForeColor = Color.FromArgb(134, 239, 172);
                            _lblEstado.Text = "✅ QR detectado: " + decoded;
                            DialogResult = DialogResult.OK;
                            Close();
                        }
                    });
                }
                else
                {
                    previewBmp.Dispose();
                }
            }
            catch { }
        }

        private void CargarDesdeArchivo()
        {
            using var ofd = new OpenFileDialog { Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp", Title = "Seleccionar imagen con código QR" };
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            string? txt = DecodificarDesdeArchivo(ofd.FileName);
            if (string.IsNullOrWhiteSpace(txt))
            {
                MessageBox.Show("No se detectó un código QR válido en la imagen.", "QR no detectado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            CodigoDetectado = txt;
            DialogResult = DialogResult.OK;
            Close();
        }

        private async Task DetenerCamaraAsync()
        {
            if (_device != null)
            {
                try { await _device.StopAsync(); } catch { }
                try { await _device.DisposeAsync(); } catch { }
                _device = null;
            }
        }

        public static string? DecodificarDesdeArchivo(string ruta)
        {
            try
            {
                using var bmp = new Bitmap(ruta);
                var reader = new BarcodeReader
                {
                    AutoRotate = true,
                    Options = new DecodingOptions
                    {
                        TryHarder = true,
                        TryInverted = true,
                        PossibleFormats = new List<BarcodeFormat> { BarcodeFormat.QR_CODE }
                    }
                };
                return reader.Decode(bmp)?.Text?.Trim();
            }
            catch { return null; }
        }
    }
}
