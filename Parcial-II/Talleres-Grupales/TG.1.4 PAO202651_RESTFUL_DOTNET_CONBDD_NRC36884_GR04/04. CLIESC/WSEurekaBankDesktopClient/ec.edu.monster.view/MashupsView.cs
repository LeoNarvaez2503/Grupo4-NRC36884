using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using ec.edu.monster.controller;
using ec.edu.monster.model;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ec.edu.monster.view;

internal sealed class MashupsView : Form
{
    private const string MapaUrl = "https://agencias.eurekabank.example/MapaAgencias.html";
    private readonly AppControlador banco;
    private readonly List<Comprobante> historial;
    private readonly TextBox cuenta;
    private readonly CancellationTokenSource cierre = new();
    private bool pagando;
    public bool HuboPago { get; private set; }
    public string CuentaPagada { get; private set; } = "";

    public MashupsView(AppControlador banco, string cuentaSeleccionada, List<Comprobante> historial)
    {
        this.banco = banco;
        this.historial = historial;
        cuenta = new TextBox { Text = cuentaSeleccionada, Width = 420, MaxLength = 8 };
        Text = "Mashups EurekaBank";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(830, 690);
        MinimumSize = new Size(510, 420);
        Font = new Font("Segoe UI", 10);
        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(Conversion());
        tabs.TabPages.Add(Pago());
        var mapa = new TabPage("Agencias y rutas");
        mapa.Controls.Add(new Label { Dock = DockStyle.Fill, Text = "Cargando mapa…" });
        tabs.TabPages.Add(mapa);
        var origen = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(10, 5, 0, 0) };
        origen.Controls.AddRange([Etiqueta("Cuenta de origen"), cuenta]);
        Controls.Add(tabs);
        Controls.Add(origen);

        tabs.Selected += async (_, e) =>
        {
            if (e.TabPage != mapa || mapa.Controls[0] is WebView2) return;
            var web = new WebView2 { Dock = DockStyle.Fill };
            mapa.Controls[0].Dispose();
            mapa.Controls.Add(web);
            try
            {
                await web.EnsureCoreWebView2Async();
                if (web.IsDisposed) return;
                web.CoreWebView2.SetVirtualHostNameToFolderMapping("agencias.eurekabank.example",
                    Path.Combine(AppContext.BaseDirectory, "ec.edu.monster.view"), CoreWebView2HostResourceAccessKind.DenyCors);
                web.CoreWebView2.NavigationStarting += (_, nav) => nav.Cancel = nav.Uri != MapaUrl;
                web.CoreWebView2.Settings.AreHostObjectsAllowed = false;
                web.CoreWebView2.NewWindowRequested += (_, solicitud) =>
                {
                    solicitud.Handled = true;
                    if (Uri.TryCreate(solicitud.Uri, UriKind.Absolute, out var url) &&
                        url.Scheme == "https" && url.Host == "www.openstreetmap.org")
                        Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true });
                };
                web.Source = new Uri(MapaUrl);
            }
            catch (Exception) when (!IsDisposed)
            {
                web.Dispose();
                mapa.Controls.Add(new Label { Dock = DockStyle.Fill, Text = "No se pudo abrir el mapa. Revise la instalación de Microsoft Edge WebView2." });
            }
            catch (Exception) when (IsDisposed) { }
        };
        FormClosing += (_, e) => e.Cancel = pagando;
        FormClosed += (_, _) => { cierre.Cancel(); cierre.Dispose(); };
    }

    private TabPage Conversion()
    {
        var de = Moneda("USD");
        var a = Moneda("EUR");
        var importe = new TextBox { Width = 420, Text = "100" };
        var resultado = Etiqueta("");
        var saldo = new Button { Text = "Usar saldo de la cuenta", AutoSize = true };
        var convertir = new Button { Text = "Convertir", AutoSize = true };
        saldo.Click += async (_, _) =>
        {
            saldo.Enabled = false;
            try
            {
                string numero = cuenta.Text.Trim();
                if (!Mashups.EsCuenta(numero)) throw new ArgumentException("Ingrese una cuenta de origen válida.");
                var actual = await Task.Run(() => banco.BuscarCuentaPorNumero(numero));
                if (IsDisposed) return;
                if (actual is null) throw new ArgumentException("No se encontró la cuenta.");
                de.SelectedItem = actual.Moneda;
                importe.Text = actual.Saldo.ToString("F2", CultureInfo.InvariantCulture);
                resultado.Text = "";
            }
            catch (ArgumentException ex) { if (!IsDisposed) resultado.Text = ex.Message; }
            finally { if (!IsDisposed) saldo.Enabled = true; }
        };
        convertir.Click += async (_, _) =>
        {
            convertir.Enabled = false;
            try
            {
                var cambio = await Mashups.ConvertirAsync(de.Text, a.Text, importe.Text, cierre.Token);
                if (!IsDisposed) resultado.Text = cambio.ToString();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                if (!IsDisposed) resultado.Text = ex.Message;
            }
            finally { if (!IsDisposed) convertir.Enabled = true; }
        };
        return Pagina("Divisas", Etiqueta("Moneda de origen"), de, Etiqueta("Moneda de destino"), a,
            Etiqueta("Monto"), importe, saldo, convertir, resultado);
    }

    private TabPage Pago()
    {
        var catalogo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 540 };
        catalogo.Items.AddRange(Mashups.Comercios.Cast<object>().ToArray());
        var texto = new TextBox { Width = 540, MaxLength = 150 };
        var importe = new TextBox { Width = 240 };
        var imagen = new PictureBox { Size = new Size(168, 168), SizeMode = PictureBoxSizeMode.Zoom };
        var detalle = Etiqueta("");
        var resultado = Etiqueta("");
        var validar = new Button { Text = "Validar y mostrar QR", AutoSize = true };
        var archivo = new Button { Text = "Leer QR de una imagen", AutoSize = true };
        var camara = new Button { Text = "Escanear con cámara", AutoSize = true };
        var guardar = new Button { Text = "Guardar QR", AutoSize = true, Enabled = false };
        var recibos = new ListBox { Width = 540, Height = 90 };
        foreach (var comprobante in historial)
            recibos.Items.Add($"{comprobante.Operacion} · {comprobante.Comercio.Nombre} · {comprobante.Monto:N2} USD");
        recibos.SelectedIndexChanged += (_, _) =>
        {
            if (recibos.SelectedIndex >= 0) resultado.Text = historial[recibos.SelectedIndex].ToString();
        };
        var pagar = new Button { Text = "Confirmar pago", AutoSize = true };

        void MostrarQr()
        {
            try
            {
                var comercio = Mashups.LeerComercio(texto.Text);
                using var memoria = new MemoryStream(Mashups.GenerarQr(comercio.Payload));
                using var png = Image.FromStream(memoria);
                imagen.Image?.Dispose();
                imagen.Image = new Bitmap(png);
                guardar.Enabled = true;
                detalle.Text = $"{comercio.Nombre} · {comercio.Cuenta} · RUC {comercio.Ruc} {comercio.Direccion}";
            }
            catch (ArgumentException ex) { detalle.Text = ex.Message; }
        }

        texto.TextChanged += (_, _) => { imagen.Image?.Dispose(); imagen.Image = null; guardar.Enabled = false; detalle.Text = ""; };
        catalogo.SelectedIndexChanged += (_, _) =>
        {
            if (catalogo.SelectedItem is not Comercio comercio) return;
            texto.Text = comercio.Payload;
            MostrarQr();
        };
        validar.Click += (_, _) => MostrarQr();
        archivo.Click += (_, _) => AbrirLector(texto, MostrarQr, false);
        camara.Click += (_, _) => AbrirLector(texto, MostrarQr, true);
        guardar.Click += (_, _) =>
        {
            using var dialogo = new SaveFileDialog { Filter = "Imagen PNG|*.png", FileName = "eurekabank-qr.png" };
            if (dialogo.ShowDialog(this) != DialogResult.OK) return;
            try { imagen.Image?.Save(dialogo.FileName, ImageFormat.Png); }
            catch (Exception ex) when (ex is IOException or System.Runtime.InteropServices.ExternalException)
            {
                detalle.Text = "No se pudo guardar el código QR.";
            }
        };
        pagar.Click += async (_, _) =>
        {
            if (pagando) return;
            try
            {
                string origen = cuenta.Text.Trim();
                var comercio = Mashups.LeerComercio(texto.Text);
                Mashups.ValidarPago(origen, comercio);
                var monto = Mashups.LeerMonto(importe.Text, pago: true);
                MostrarQr();
                if (MessageBox.Show(this, $"¿Pagar {monto:N2} USD desde {origen} a {comercio.Nombre} ({comercio.Cuenta})?",
                        "Confirmar pago QR", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

                pagando = true;
                pagar.Enabled = false;
                resultado.Text = "Procesando pago…";
                var res = await Task.Run(() => banco.Transferir(origen, comercio.Cuenta, (double)monto));
                if (!res.Exito)
                {
                    resultado.Text = res.Codigo == "ERROR_RED"
                        ? "Compruebe el extracto antes de repetir el pago. El servidor no confirmó el resultado."
                        : res.Mensaje;
                    return;
                }

                HuboPago = true;
                CuentaPagada = origen;
                var comprobante = new Comprobante(res.NumeroOperacion, comercio, origen, monto, res.SaldoActual, res.FechaHora);
                historial.Insert(0, comprobante);
                recibos.Items.Insert(0, $"{comprobante.Operacion} · {comercio.Nombre} · {monto:N2} USD");
                recibos.SelectedIndex = 0;
                importe.Clear();
            }
            catch (ArgumentException ex) { resultado.Text = ex.Message; }
            finally { pagando = false; pagar.Enabled = true; }
        };
        FormClosed += (_, _) => imagen.Image?.Dispose();
        var acciones = new FlowLayoutPanel { AutoSize = true };
        acciones.Controls.AddRange([validar, archivo, camara, guardar]);
        return Pagina("Pago por QR", Etiqueta("Comercio"), catalogo, Etiqueta("Contenido del código QR"), texto,
            acciones, imagen, detalle, Etiqueta("Monto en USD"), importe, pagar, resultado,
            Etiqueta("Historial de pagos QR"), recibos);
    }

    private void AbrirLector(TextBox texto, Action mostrar, bool camara)
    {
        string lectorUrl = "https://lector.eurekabank.example/LectorQr.html?escritorio=" + (camara ? "camara" : "archivo");
        using var dialogo = new Form
        {
            Text = camara ? "Escanear código QR" : "Leer imagen QR", Size = new Size(610, 490), StartPosition = FormStartPosition.CenterParent
        };
        var lector = new WebView2 { Dock = DockStyle.Fill };
        dialogo.Controls.Add(lector);
        dialogo.Shown += async (_, _) =>
        {
            try
            {
                await lector.EnsureCoreWebView2Async();
                if (dialogo.IsDisposed) return;
                lector.CoreWebView2.Settings.AreHostObjectsAllowed = false;
                lector.CoreWebView2.SetVirtualHostNameToFolderMapping("lector.eurekabank.example",
                    Path.Combine(AppContext.BaseDirectory, "ec.edu.monster.view"), CoreWebView2HostResourceAccessKind.DenyCors);
                lector.CoreWebView2.NavigationStarting += (_, e) => e.Cancel = e.Uri != lectorUrl;
                lector.CoreWebView2.PermissionRequested += (_, e) =>
                {
                    e.SavesInProfile = false;
                    e.State = camara && Uri.TryCreate(e.Uri, UriKind.Absolute, out var sitio) &&
                        sitio.Scheme == "https" && sitio.Host == "lector.eurekabank.example" &&
                        e.PermissionKind == CoreWebView2PermissionKind.Camera && MessageBox.Show(dialogo,
                            "¿Permitir el acceso a la cámara para leer el código QR?", "Permiso de cámara",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes
                        ? CoreWebView2PermissionState.Allow : CoreWebView2PermissionState.Deny;
                };
                lector.WebMessageReceived += (_, e) =>
                {
                    if (e.Source != lectorUrl) return;
                    texto.Text = e.TryGetWebMessageAsString();
                    mostrar();
                    dialogo.Close();
                };
                lector.Source = new Uri(lectorUrl);
            }
            catch (Exception)
            {
                if (dialogo.IsDisposed) return;
                lector.Dispose();
                dialogo.Controls.Add(new Label { Dock = DockStyle.Fill, Text = "No se pudo abrir el lector de imágenes. Puede ingresar el contenido del QR manualmente." });
            }
        };
        dialogo.ShowDialog(this);
    }

    private static Label Etiqueta(string texto) => new()
    {
        Text = texto, AutoSize = true, MaximumSize = new Size(620, 0), Margin = new Padding(3, 5, 3, 3)
    };

    private static ComboBox Moneda(string valor)
    {
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
        combo.Items.AddRange(Mashups.Monedas.Cast<object>().ToArray());
        combo.SelectedItem = valor;
        return combo;
    }

    private static TabPage Pagina(string titulo, params Control[] controles)
    {
        var pagina = new TabPage(titulo);
        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            Padding = new Padding(14), AutoScroll = true
        };
        layout.Controls.AddRange(controles);
        pagina.Controls.Add(layout);
        return pagina;
    }
}
