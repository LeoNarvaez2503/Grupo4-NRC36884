using System.Globalization;
using ec.edu.monster.controller;
using ec.edu.monster.model;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Media;
using Microsoft.Maui.Storage;

namespace ec.edu.monster.view;

internal sealed class MashupsPage : ContentPage
{
    private readonly AppControlador banco;
    private readonly Action<string> cuentaPagada;
    private readonly Entry cuenta;
    private bool pagando;

    public MashupsPage(AppControlador banco, string seleccionada, Action<string> cuentaPagada)
    {
        this.banco = banco;
        this.cuentaPagada = cuentaPagada;
        Title = "Mashups EurekaBank";
        cuenta = new Entry { Text = seleccionada, Placeholder = "001-0001", MaxLength = 8 };

        var conversion = Conversion();
        var pagos = Pago();
        var mapa = new ContentView();
        var seccion = new ContentView { Content = conversion };
        var menu = new Picker { Title = "Seleccione una función" };
        menu.ItemsSource = new[] { "Conversión de divisas", "Pago por QR", "Agencias y rutas" };
        menu.SelectedIndex = 0;
        menu.SelectedIndexChanged += (_, _) =>
        {
            if (menu.SelectedIndex == 2 && mapa.Content is null) mapa.Content = Mapa();
            seccion.Content = menu.SelectedIndex switch { 1 => pagos, 2 => mapa, _ => conversion };
        };

        var layout = new Grid
        {
            Padding = 12,
            RowSpacing = 10,
            RowDefinitions = new RowDefinitionCollection(new RowDefinition { Height = GridLength.Auto }, new RowDefinition { Height = GridLength.Star })
        };
        layout.Add(new VerticalStackLayout { Children = { menu, new Label { Text = "Cuenta de origen" }, cuenta } });
        layout.Add(seccion, 0, 1);
        Content = layout;
    }

    private View Conversion()
    {
        var de = Moneda("USD");
        var a = Moneda("EUR");
        var importe = Importe("100");
        var resultado = new Label();
        return Formulario(
            new Label { Text = "Moneda de origen" }, de,
            new Label { Text = "Moneda de destino" }, a,
            new Label { Text = "Monto" }, importe,
            Boton("Usar saldo de la cuenta", resultado, async () =>
            {
                string numero = cuenta.Text?.Trim() ?? "";
                if (!Mashups.EsCuenta(numero)) throw new ArgumentException("Ingrese una cuenta de origen válida.");
                var actual = await Task.Run(() => banco.BuscarCuentaPorNumero(numero));
                if (actual is null) throw new ArgumentException("No se encontró la cuenta.");
                de.SelectedItem = actual.Moneda;
                importe.Text = actual.Saldo.ToString("F2", CultureInfo.InvariantCulture);
                resultado.Text = "";
            }),
            Boton("Convertir", resultado, async () =>
            {
                var cambio = await Mashups.ConvertirAsync(de.SelectedItem as string ?? "", a.SelectedItem as string ?? "", importe.Text);
                resultado.Text = cambio.ToString();
            }),
            resultado);
    }

    private View Pago()
    {
        var catalogo = new Picker { Title = "Seleccione un comercio", ItemsSource = Mashups.Comercios.ToArray() };
        var texto = new Entry { Placeholder = "EUREKA-QR|cuenta|nombre|ruc", MaxLength = 150 };
        var importe = Importe("");
        var imagen = new Image { HeightRequest = 168, WidthRequest = 168, HorizontalOptions = LayoutOptions.Start, IsVisible = false };
        var detalle = new Label();
        var resultado = new Label();

        Comercio MostrarQr()
        {
            var comercio = Mashups.LeerComercio(texto.Text);
            byte[] png = Mashups.GenerarQr(comercio.Payload);
            imagen.Source = ImageSource.FromStream(() => new MemoryStream(png, writable: false));
            imagen.IsVisible = true;
            detalle.Text = $"{comercio.Nombre} · {comercio.Cuenta} · RUC {comercio.Ruc} {comercio.Direccion}";
            return comercio;
        }

        texto.TextChanged += (_, _) => { imagen.IsVisible = false; detalle.Text = ""; };
        catalogo.SelectedIndexChanged += (_, _) =>
        {
            if (catalogo.SelectedItem is not Comercio comercio) return;
            texto.Text = comercio.Payload;
            MostrarQr();
        };

        async Task AbrirLector(bool camara)
        {
            if (camara && !MediaPicker.Default.IsCaptureSupported)
                throw new InvalidOperationException("No hay una cámara disponible. Puede elegir una imagen.");
            FileResult? archivo = camara
                ? await MediaPicker.Default.CapturePhotoAsync()
                : await FilePicker.Default.PickAsync(new PickOptions
                    { PickerTitle = "Seleccione una imagen del QR", FileTypes = FilePickerFileType.Images });
            if (archivo is null) return;

            await using var stream = await archivo.OpenReadAsync();
            using var memoria = new MemoryStream();
            var buffer = new byte[32 * 1024];
            int cantidad;
            while ((cantidad = await stream.ReadAsync(buffer)) != 0)
            {
                if (memoria.Length + cantidad > 12 * 1024 * 1024)
                    throw new ArgumentException("Seleccione una imagen de hasta 12 MB.");
                memoria.Write(buffer, 0, cantidad);
            }

            var web = new WebView();
            var visor = new ContentPage { Title = "Leyendo código QR", Content = web };
            web.Navigating += (_, e) =>
            {
                if (!Uri.TryCreate(e.Url, UriKind.Absolute, out var url) || url.Host != "eurekabank.invalid") return;
                e.Cancel = true;
                const string prefijo = "?payload=";
                if (!url.Query.StartsWith(prefijo, StringComparison.Ordinal)) return;
                Dispatcher.Dispatch(async () =>
                {
                    if (Navigation.NavigationStack.LastOrDefault() != visor) return;
                    texto.Text = Uri.UnescapeDataString(url.Query[prefijo.Length..]);
                    try { MostrarQr(); }
                    catch (ArgumentException ex) { detalle.Text = ex.Message; }
                    await Navigation.PopAsync();
                });
            };
            string foto = Convert.ToBase64String(memoria.ToArray());
            bool procesada = false;
            web.Navigated += async (_, e) =>
            {
                if (procesada || e.Result != WebNavigationResult.Success) return;
                procesada = true;
                try
                {
                    await web.EvaluateJavaScriptAsync("window.fotoQr = '';");
                    foreach (var fragmento in foto.Chunk(32000))
                        await web.EvaluateJavaScriptAsync($"window.fotoQr += '{new string(fragmento)}';");
                    await web.EvaluateJavaScriptAsync("void leerFoto(window.fotoQr); window.fotoQr = '';");
                }
                catch (Exception)
                {
                    await visor.DisplayAlertAsync("Lector QR", "No se pudo leer la imagen. Puede ingresar el texto del QR manualmente.", "Aceptar");
                }
            };
            web.Source = new HtmlWebViewSource { Html = Mashups.Html("LectorQr.html") };
            await Navigation.PushAsync(visor);
        }

        return Formulario(catalogo, new Label { Text = "Contenido del código QR" }, texto,
            Boton("Validar y mostrar QR", detalle, () => { MostrarQr(); return Task.CompletedTask; }),
            Boton("Escanear QR con cámara", detalle, () => AbrirLector(true)),
            Boton("Leer QR de una imagen", detalle, () => AbrirLector(false)), imagen, detalle,
            new Label { Text = "Monto en USD" }, importe,
            Boton("Confirmar pago", resultado, async () =>
            {
                if (pagando) return;
                string origen = cuenta.Text?.Trim() ?? "";
                var comercio = MostrarQr();
                Mashups.ValidarPago(origen, comercio);
                decimal monto = Mashups.LeerMonto(importe.Text, pago: true);

                pagando = true;
                try
                {
                    if (!await DisplayAlertAsync("Confirmar pago QR",
                        $"¿Pagar {monto:N2} USD desde {origen} a {comercio.Nombre} ({comercio.Cuenta})?", "Pagar", "Cancelar")) return;

                    resultado.Text = "Procesando pago…";
                    var res = await Task.Run(() => banco.Transferir(origen, comercio.Cuenta, (double)monto));
                    if (!res.Exito)
                    {
                        resultado.Text = res.Codigo == "ERROR_RED"
                            ? "Compruebe el extracto antes de repetir el pago. El servidor no confirmó el resultado."
                            : res.Mensaje;
                        return;
                    }

                    cuentaPagada(origen);
                    resultado.Text = new Comprobante(res.NumeroOperacion, comercio, origen, monto,
                        res.SaldoActual, res.FechaHora).ToString();
                    importe.Text = "";
                }
                finally { pagando = false; }
            }), resultado);
    }

    protected override bool OnBackButtonPressed() => pagando || base.OnBackButtonPressed();

    private View Mapa()
    {
        var estado = new Label();
        var web = new WebView
        {
            Source = new HtmlWebViewSource
            {
                Html = Mashups.Html("MapaAgencias.html").Replace("onclick=\"usarGPS()\"", "hidden")
                    .Replace("target=\"_blank\" ", "")
            }
        };
        web.Navigating += async (_, e) =>
        {
            if (!Uri.TryCreate(e.Url, UriKind.Absolute, out var url) ||
                url.Scheme != "https" || url.Host != "www.openstreetmap.org") return;
            e.Cancel = true;
            await Launcher.Default.OpenAsync(url);
        };
        var gps = Boton("Usar mi ubicación", estado, async () =>
        {
            var ubicacion = await Geolocation.Default.GetLocationAsync(
                new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10)));
            if (ubicacion is null) throw new InvalidOperationException("No se obtuvo una ubicación. Seleccione un punto en el mapa.");

            await web.EvaluateJavaScriptAsync(FormattableString.Invariant(
                $"fijarOrigen({ubicacion.Latitude}, {ubicacion.Longitude}, 'GPS');"));
            estado.Text = "";
        });

        var layout = new Grid { RowDefinitions = new RowDefinitionCollection(new RowDefinition { Height = GridLength.Auto }, new RowDefinition { Height = GridLength.Star }) };
        layout.Add(new VerticalStackLayout { Children = { gps, estado } });
        layout.Add(web, 0, 1);
        return layout;
    }

    private static View Formulario(params View[] controles)
    {
        var contenido = new VerticalStackLayout { Spacing = 8, Padding = 4 };
        foreach (var control in controles) contenido.Add(control);
        return new ScrollView { Content = contenido };
    }

    private static Button Boton(string texto, Label estado, Func<Task> accion)
    {
        var boton = new Button { Text = texto };
        boton.Clicked += async (_, _) =>
        {
            boton.IsEnabled = false;
            try { await accion(); }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException or
                                       PermissionException or FeatureNotSupportedException or FeatureNotEnabledException)
            {
                estado.Text = ex.Message;
            }
            finally { boton.IsEnabled = true; }
        };
        return boton;
    }

    private static Picker Moneda(string valor) => new() { ItemsSource = Mashups.Monedas.ToArray(), SelectedItem = valor };

    private static Entry Importe(string valor) => new() { Text = valor, Keyboard = Keyboard.Numeric };
}
