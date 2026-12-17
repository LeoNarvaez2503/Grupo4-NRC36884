using System.Globalization;
using ec.edu.monster.controller;
using ec.edu.monster.model;

namespace ec.edu.monster.view
{
    public partial class DashboardView : ContentPage
    {
        private readonly AppControlador _ctrl;
        private List<PartidoCatalogoDto> _partidos = new();
        private string _filtroPais = "";
        private string _partidoActual = "PAR-001";
        private PartidoCatalogoDto? _partidoActualDto;
        private readonly List<AsientoMapaDto> _asientosSel = new();
        private bool _mapaCargado = false;
        private string _codigoQrCarrito = "";
        private string _tabActiva = "inicio";

        private List<object> _adminObjetos = new();

        public DashboardView(AppControlador ctrl)
        {
            InitializeComponent();
            _ctrl = ctrl;
            Loaded += async (_, _) => { await _ctrl.SincronizarCarritoAsync(); ActualizarResumenCarrito(); };
            var ses = _ctrl.SesionActual!;
            LblUsuario.Text = $"{ses.NombreCompleto} ({ses.Rol})";
            TxtOcupanteNom.Text = ses.NombreCompleto;
            TxtOcupanteCed.Text = ses.Cedula;
            TxtCedulaComprador.Text = ses.Cedula;
            LblInfoComprador.Text = $"Cliente: {ses.NombreCompleto} ({ses.Cedula})";

            PckGrupo.ItemsSource = GruposMundial.Opciones;
            PckGrupo.SelectedIndex = 0;
            PckMetodo.SelectedIndex = 0;
            PckDivRapida.SelectedIndex = 0;
            PckDivOrigen.SelectedIndex = 0;
            PckDivDestino.SelectedIndex = 0;
            PckEntidadAdmin.SelectedIndex = 0;
            BtnTheme.Text = FifaThemeMaui.ThemeButtonText;

            MostrarSeccion("inicio");
            _ = CargarPartidosAsync();
        }

        private void OnToggleTheme(object? sender, EventArgs e)
        {
            FifaThemeMaui.Toggle();
            BtnTheme.Text = FifaThemeMaui.ThemeButtonText;
            ActualizarEstilosNav();
            if (_mapaCargado)
            {
                string mode = FifaThemeMaui.IsDark ? "dark" : "light";
                _ = WebMapa.EvaluateJavaScriptAsync($"if(window.setMapTheme)setMapTheme('{mode}');");
            }
        }

        private void MostrarSeccion(string key)
        {
            _tabActiva = key;
            SecInicio.IsVisible = key == "inicio";
            SecPartidos.IsVisible = key == "partidos";
            SecAsientos.IsVisible = key == "asientos";
            SecCarrito.IsVisible = key == "carrito";
            SecCompras.IsVisible = key == "compras";
            SecDivisas.IsVisible = key == "divisas";
            WebMapa.IsVisible = key == "mapa";
            SecQR.IsVisible = key == "qr";
            SecAdmin.IsVisible = key == "admin";
            ActualizarEstilosNav();
        }

        private void ActualizarEstilosNav()
        {
            var map = new Dictionary<string, Button>
            {
                ["inicio"] = BtnNavInicio,
                ["partidos"] = BtnNavPartidos,
                ["asientos"] = BtnNavEstadio,
                ["carrito"] = BtnNavCarrito,
                ["compras"] = BtnNavCompras,
                ["divisas"] = BtnNavDivisas,
                ["mapa"] = BtnNavMapa,
                ["qr"] = BtnNavQr,
                ["admin"] = BtnNavAdmin
            };
            Color activeBg = FifaThemeMaui.IsDark ? Color.FromArgb("#E5BC4B") : Color.FromArgb("#0047AB");
            Color activeFg = FifaThemeMaui.IsDark ? Color.FromArgb("#0B1221") : Colors.White;
            Color idleBg = FifaThemeMaui.IsDark ? Color.FromArgb("#12213D") : Colors.White;
            Color idleFg = FifaThemeMaui.IsDark ? Color.FromArgb("#CBD5E1") : Color.FromArgb("#334155");

            foreach (var kv in map)
            {
                bool active = kv.Key == _tabActiva;
                kv.Value.BackgroundColor = active ? activeBg : idleBg;
                kv.Value.TextColor = active ? activeFg : idleFg;
            }
        }

        private void OnTabInicio(object? s, EventArgs e) => MostrarSeccion("inicio");
        private void OnTabPartidos(object? s, EventArgs e) => MostrarSeccion("partidos");
        private async void OnTabAsientos(object? s, EventArgs e)
        {
            MostrarSeccion("asientos");
            if (EstadioVisualHost.Children.Count == 0)
                await CargarEstadioVisualAsync(_partidoActual);
        }
        private async void OnTabCarrito(object? s, EventArgs e)
        {
            MostrarSeccion("carrito");
            try { await _ctrl.SincronizarCarritoAsync(); } catch { }
            ActualizarResumenCarrito();
        }
        private async void OnTabCompras(object? s, EventArgs e) { MostrarSeccion("compras"); await CargarComprasYCreditosAsync(); }
        private void OnTabDivisas(object? s, EventArgs e) => MostrarSeccion("divisas");
        private void OnTabMapa(object? s, EventArgs e)
        {
            MostrarSeccion("mapa");
            if (!_mapaCargado)
            {
                WebMapa.Source = "mapa_estadios.html";
                _mapaCargado = true;
            }
        }
        private async void OnTabQR(object? s, EventArgs e) { MostrarSeccion("qr"); await CargarQrDatosAsync(); }
        private async void OnTabAdmin(object? s, EventArgs e) { MostrarSeccion("admin"); await CargarAdminListaAsync(); }

        private async void OnLogoutClicked(object? s, EventArgs e)
        {
            _ctrl.Logout();
            await Navigation.PopAsync();
        }

        // ==================== PARTIDOS ====================
        private async Task CargarPartidosAsync()
        {
            try
            {
                _partidos = await _ctrl.ListarPartidosAsync();
                AplicarFiltroPartidos();
            }
            catch { }
        }

        private void AplicarFiltroPartidos()
        {
            string q = TxtBuscarPartido.Text?.Trim() ?? "";
            ColPartidos.ItemsSource = _partidos.Where(p =>
                (PckGrupo.SelectedIndex <= 0 || p.Grupo == PckGrupo.SelectedItem as string) &&
                (string.IsNullOrEmpty(_filtroPais) || p.PaisCodigo.Equals(_filtroPais, StringComparison.OrdinalIgnoreCase)) &&
                (string.IsNullOrEmpty(q) || p.TituloPartido.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || p.EstadioNombre.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || p.Codigo.Contains(q, StringComparison.OrdinalIgnoreCase))
            ).ToList();
        }

        private void OnBuscarPartido(object? s, EventArgs e) => AplicarFiltroPartidos();
        private void OnFiltroPaisTodos(object? s, EventArgs e) { _filtroPais = ""; PckGrupo.SelectedIndex = 0; TxtBuscarPartido.Text = ""; AplicarFiltroPartidos(); }
        private void OnFiltroPaisCan(object? s, EventArgs e) { _filtroPais = "CAN"; AplicarFiltroPartidos(); }
        private void OnFiltroPaisMex(object? s, EventArgs e) { _filtroPais = "MEX"; AplicarFiltroPartidos(); }
        private void OnFiltroPaisUsa(object? s, EventArgs e) { _filtroPais = "USA"; AplicarFiltroPartidos(); }

        private async void OnPartidoSeleccionado(object? s, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is not PartidoCatalogoDto p) return;
            ColPartidos.SelectedItem = null;
            _partidoActual = p.Codigo;
            _partidoActualDto = p;
            MostrarSeccion("asientos");
            await CargarEstadioVisualAsync(p.Codigo);
        }

        // ==================== ESTADIO VISUAL + FOTO REAL ====================
        private async Task CargarEstadioVisualAsync(string codigoPartido)
        {
            _asientosSel.Clear();
            LblSelAsientos.Text = "Toca los asientos verdes para seleccionarlos.";
            EstadioVisualHost.Children.Clear();

            var par = _partidoActualDto ?? _partidos.FirstOrDefault(x => x.Codigo == codigoPartido);
            if (par != null)
            {
                LblLocalNom.Text = par.EquipoLocal;
                LblVisNom.Text = par.EquipoVisitante;
                ImgFlagLocal.Source = par.BanderaLocalUrl ?? "mascotas_fifa2026.jpg";
                ImgFlagVis.Source = par.BanderaVisitanteUrl ?? "mascotas_fifa2026.jpg";
                LblAsientosHeader.Text = $"{par.Codigo} • {par.EstadioNombre} ({par.Ciudad}) • {par.FechaHora}";
                ImgEstadioReal.Source = par.ImagenEstadioMaui;
                LblEstadioRealNom.Text = par.EstadioNombre;
                LblEstadioRealMeta.Text = $"{FifaVisualHelper.ObtenerDestacadoEstadio(par.EstadioCodigo)} • Capacidad {FifaVisualHelper.ObtenerCapacidadEstadio(par.EstadioCodigo)}";
            }

            List<AsientoMapaDto> asientos;
            try { asientos = await _ctrl.ListarAsientosAsync(codigoPartido); }
            catch (Exception ex) { await DisplayAlertAsync("Error", ex.Message, "OK"); return; }

            var vipNorte = asientos.Where(a => a.LocalidadCodigo.EndsWith("-1")).ToList();
            var vipSur = asientos.Where(a => a.LocalidadCodigo.EndsWith("-2")).ToList();
            var tribuna = asientos.Where(a => a.LocalidadCodigo.EndsWith("-3")).ToList();
            var genNorte = asientos.Where(a => a.LocalidadCodigo.EndsWith("-4")).ToList();
            var genSur = asientos.Where(a => a.LocalidadCodigo.EndsWith("-5")).ToList();

            EstadioVisualHost.Children.Add(CrearZonaVisual("GENERAL CABECERA NORTE ($100.00)", genNorte, 14));

            var midGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection(new ColumnDefinition(115), new ColumnDefinition(GridLength.Star), new ColumnDefinition(115)),
                ColumnSpacing = 6
            };
            midGrid.Add(CrearZonaVisual("PALCO VIP NORTE ($450)", vipNorte, 2), 0, 0);

            var cancha = new Border
            {
                BackgroundColor = Color.FromArgb("#127438"),
                Stroke = Color.FromArgb("#86EFAC"),
                StrokeThickness = 2,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                Content = new VerticalStackLayout
                {
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new Label { Text = "⚽ FIFA 2026", TextColor = Colors.White, FontAttributes = FontAttributes.Bold, FontSize = 18, HorizontalTextAlignment = TextAlignment.Center },
                        new Label { Text = "#WeAre26", TextColor = Color.FromArgb("#E2E8F0"), FontAttributes = FontAttributes.Bold, FontSize = 12, HorizontalTextAlignment = TextAlignment.Center }
                    }
                }
            };
            midGrid.Add(cancha, 1, 0);
            midGrid.Add(CrearZonaVisual("PALCO VIP SUR ($450)", vipSur, 2), 2, 0);
            EstadioVisualHost.Children.Add(midGrid);

            EstadioVisualHost.Children.Add(CrearZonaVisual("TRIBUNA LATERAL ($250.00)", tribuna, 14));
            EstadioVisualHost.Children.Add(CrearZonaVisual("GENERAL CABECERA SUR ($100.00)", genSur, 14));
        }

        private View CrearZonaVisual(string titulo, List<AsientoMapaDto> lista, int cols)
        {
            var stack = new VerticalStackLayout { Spacing = 4 };
            stack.Children.Add(new Label
            {
                Text = titulo,
                FontSize = 10,
                FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center,
                TextColor = FifaThemeMaui.IsDark ? Color.FromArgb("#E5BC4B") : Color.FromArgb("#B68209")
            });

            var grid = new Grid { ColumnSpacing = 2, RowSpacing = 2 };
            for (int c = 0; c < cols; c++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            int rows = Math.Max(1, (int)Math.Ceiling(lista.Count / (double)cols));
            for (int r = 0; r < rows; r++) grid.RowDefinitions.Add(new RowDefinition(24));

            int idx = 0;
            foreach (var a in lista)
            {
                int r = idx / cols;
                int c = idx % cols;
                var btn = new Button
                {
                    Text = $"{a.Fila}{a.Numero}",
                    FontSize = 8,
                    FontAttributes = FontAttributes.Bold,
                    Padding = new Thickness(0),
                    CornerRadius = 4,
                    HeightRequest = 24,
                    BackgroundColor = a.Estado == "LIBRE" ? Color.FromArgb("#00843D") : a.Estado == "RESERVADO" ? Color.FromArgb("#D97706") : Color.FromArgb("#D80621"),
                    TextColor = Colors.White
                };
                var asiento = a;
                btn.Clicked += async (_, _) => await OnSeatButtonClickedAsync(btn, asiento);
                grid.Add(btn, c, r);
                idx++;
            }
            stack.Children.Add(grid);

            return new Border
            {
                BackgroundColor = FifaThemeMaui.IsDark ? Color.FromArgb("#10203D") : Colors.White,
                Stroke = FifaThemeMaui.IsDark ? Color.FromArgb("#22375E") : Color.FromArgb("#CBD5E1"),
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 9 },
                Padding = 6,
                Content = stack
            };
        }

        private async Task OnSeatButtonClickedAsync(Button btn, AsientoMapaDto a)
        {
            if (a.Estado != "LIBRE")
            {
                var det = await _ctrl.InspeccionarAsientoAsync(a.Codigo);
                await DisplayAlertAsync("Detalle de Localidad (Mashup Estadio)",
                    $"Asiento: {det.AsientoCodigo}\nEstado: {det.Estado}\nPartido: {det.Partido}\nLocalidad: {det.Localidad} (${det.PrecioUnitario:F2})\n\n# Factura: {det.FacturaNumero}\nComprador: {det.ClienteComprador} ({det.CedulaComprador})\nOcupante sentado: {det.NombreOcupante} ({det.CedulaOcupante})",
                    "OK");
                return;
            }

            if (_asientosSel.Any(x => x.Codigo == a.Codigo))
            {
                _asientosSel.RemoveAll(x => x.Codigo == a.Codigo);
                btn.BackgroundColor = Color.FromArgb("#00843D");
                btn.TextColor = Colors.White;
            }
            else
            {
                _asientosSel.Add(a);
                btn.BackgroundColor = Color.FromArgb("#F5C518");
                btn.TextColor = Color.FromArgb("#0B1221");
            }

            LblSelAsientos.Text = _asientosSel.Count == 0
                ? "Toca los asientos verdes para seleccionarlos."
                : $"Seleccionados ({_asientosSel.Count}) — Subtotal: ${_asientosSel.Sum(x => x.Precio):F2}\n" +
                  string.Join(", ", _asientosSel.Select(x => x.Codigo));
        }

        private async void OnConfirmarSeleccionAsientos(object? s, EventArgs e)
        {
            if (_asientosSel.Count == 0) { await DisplayAlertAsync("Aviso", "Seleccione al menos un asiento libre.", "OK"); return; }
            var res = await _ctrl.ReservarAsientosAsync(_partidoActual, _asientosSel.Select(x => x.Codigo).ToArray(), _ctrl.SesionActual!.Cedula);
            if (!res.Exito) { await DisplayAlertAsync("Aviso", res.Mensaje, "OK"); return; }

            foreach (var a in _asientosSel)
            {
                if (!_ctrl.Carrito.Any(c => c.AsientoCodigo == a.Codigo))
                {
                    _ctrl.Carrito.Add(new ItemCompraDto
                    {
                        PartidoCodigo = _partidoActual,
                        LocalidadCodigo = a.LocalidadCodigo,
                        AsientoCodigo = a.Codigo,
                        PrecioUnitario = a.Precio,
                        NombreOcupante = string.IsNullOrWhiteSpace(TxtOcupanteNom.Text) ? _ctrl.SesionActual!.NombreCompleto : TxtOcupanteNom.Text.Trim(),
                        CedulaOcupante = string.IsNullOrWhiteSpace(TxtOcupanteCed.Text) ? _ctrl.SesionActual!.Cedula : TxtOcupanteCed.Text.Trim()
                    });
                }
            }
            ActualizarResumenCarrito();
            await CargarEstadioVisualAsync(_partidoActual);
            MostrarSeccion("carrito");
        }

        // ==================== CARRITO & FACTURACIÓN ====================
        private decimal CalcularTotalActual()
        {
            decimal sub = _ctrl.Carrito.Sum(x => x.PrecioUnitario);
            string met = PckMetodo.SelectedItem?.ToString() ?? "EFECTIVO";
            decimal desc = met == "EFECTIVO" ? Math.Round(sub * 0.12m, 2) : 0m;
            decimal iva = Math.Round((sub - desc) * 0.15m, 2);
            return sub - desc + iva;
        }

        private void ActualizarResumenCarrito()
        {
            BtnNavCarrito.Text = $"Carrito ({_ctrl.Carrito.Count})";
            ColCarritoItems.ItemsSource = null;
            ColCarritoItems.ItemsSource = _ctrl.Carrito.ToList();
            decimal sub = _ctrl.Carrito.Sum(x => x.PrecioUnitario);
            string met = PckMetodo.SelectedItem?.ToString() ?? "EFECTIVO";
            decimal desc = met == "EFECTIVO" ? Math.Round(sub * 0.12m, 2) : 0m;
            decimal iva = Math.Round((sub - desc) * 0.15m, 2);
            decimal tot = sub - desc + iva;
            LblCarritoResumen.Text = _ctrl.Carrito.Count == 0 ? "Tu carrito está vacío" : $"RESUMEN DE ENTRADAS ({_ctrl.Carrito.Count})";
            LblTotalesCarrito.Text = $"Subtotal: ${sub:F2} | Dcto: -${desc:F2} | IVA 15%: ${iva:F2} | TOTAL: ${tot:F2}";
        }

        private void OnMetodoCambiado(object? s, EventArgs e) => ActualizarResumenCarrito();

        private async void OnBuscarClienteCarrito(object? s, EventArgs e)
        {
            string ced = TxtCedulaComprador.Text?.Trim() ?? "";
            var lista = await _ctrl.ListarClientesAsync();
            var cli = lista.FirstOrDefault(c => c.Cedula == ced);
            LblInfoComprador.Text = cli != null ? $"Cliente: {cli.Nombre} {cli.Apellido} ({cli.Cedula})" : "Cliente no encontrado.";
        }

        private async void OnQuitarItemCarrito(object? sender, EventArgs e)
        {
            if (sender is Button b && b.CommandParameter is string cod)
            {
                await _ctrl.LiberarAsientosAsync(new[] { cod });
                _ctrl.Carrito.RemoveAll(x => x.AsientoCodigo == cod);
                ActualizarResumenCarrito();
            }
        }

        private async void OnConvertirRapido(object? s, EventArgs e)
        {
            string dest = PckDivRapida.SelectedItem?.ToString() ?? "EUR";
            decimal tot = CalcularTotalActual();
            var r = await _ctrl.ConvertirDivisaAsync("USD", dest, tot > 0 ? tot : 100m);
            LblDivRapida.Text = r.Exito ? $"≈ {r.MontoConvertido:F2} {r.Destino} (Tasa {r.Tasa} • {r.Fuente})" : r.Mensaje;
        }

        private async void OnEvaluarCredito(object? s, EventArgs e)
        {
            string ced = string.IsNullOrWhiteSpace(TxtCedulaComprador.Text) ? _ctrl.SesionActual!.Cedula : TxtCedulaComprador.Text.Trim();
            var ev = await _ctrl.EvaluarCreditoAsync(ced);
            LblResultadoCompra.Text = $"{ev.Mensaje}\n{ev.DetalleReglas}\nProm. Depósitos: ${ev.PromedioDepositos3M:F2} | Retiros: ${ev.PromedioRetiros3M:F2} | Cupo Máx (30%*6): ${ev.MontoMaximoAprobado:F2}";

            int.TryParse(TxtPlazo.Text, out int plazo);
            if (plazo < 3 || plazo > 18) plazo = 6;
            decimal sub = _ctrl.Carrito.Sum(x => x.PrecioUnitario);
            decimal montoSim = Math.Round((sub > 0 ? sub : 450m) * 1.15m, 2);
            var tabla = await _ctrl.SimularAmortizacionAsync(montoSim, plazo);
            ColAmortizacion.ItemsSource = tabla;
            LblTitAmort.IsVisible = tabla.Count > 0;
            ColAmortizacion.IsVisible = tabla.Count > 0;
        }

        private async void OnEscanearQrCarrito(object? s, EventArgs e)
        {
            await Navigation.PushAsync(new EscanearQrPage(async code =>
            {
                _codigoQrCarrito = code;
                PckMetodo.SelectedItem = "QR";
                ActualizarResumenCarrito();
                LblResultadoCompra.Text = $"✅ QR escaneado con cámara: {code}\nPresione PAGAR AHORA para debitar y emitir su factura.";
                await Task.CompletedTask;
            }));
        }

        private async void OnGenerarQrCarrito(object? s, EventArgs e)
        {
            try { await _ctrl.SincronizarCarritoAsync(); ActualizarResumenCarrito(); } catch { }
            decimal tot = CalcularTotalActual();
            if (tot <= 0 || _ctrl.Carrito.Count == 0) { await DisplayAlertAsync("Aviso", "Agregue asientos al carrito primero.", "OK"); return; }
            PckMetodo.SelectedItem = "QR";
            tot = CalcularTotalActual();
            string ced = string.IsNullOrWhiteSpace(TxtCedulaComprador.Text) ? _ctrl.SesionActual!.Cedula : TxtCedulaComprador.Text.Trim();
            string conceptoCarrito = "CARRITO|" + string.Join(",", _ctrl.Carrito.Select(x => x.AsientoCodigo));
            var qr = await _ctrl.GenerarQRAsync(ced, "TicketPremium FIFA 2026", conceptoCarrito, tot);
            if (!qr.Exito) { LblResultadoCompra.Text = qr.Mensaje; return; }
            _codigoQrCarrito = qr.CodigoQR;
            if (!string.IsNullOrEmpty(qr.ImagenQRBase64))
            {
                ImgQrFactura.Source = ImageSource.FromStream(() => new MemoryStream(Convert.FromBase64String(qr.ImagenQRBase64)));
                ImgQrFactura.IsVisible = true;
            }
            LblResultadoCompra.Text = $"Código QR listo: {qr.CodigoQR} (${qr.Monto:F2}). Escanea desde otro dispositivo o presiona PAGAR AHORA.";
        }

        private async void OnPagarCarrito(object? s, EventArgs e)
        {
            if (_ctrl.Carrito.Count == 0) { await DisplayAlertAsync("Aviso", "Carrito vacío.", "OK"); return; }
            string ced = string.IsNullOrWhiteSpace(TxtCedulaComprador.Text) ? _ctrl.SesionActual!.Cedula : TxtCedulaComprador.Text.Trim();
            string met = PckMetodo.SelectedItem?.ToString() ?? "EFECTIVO";
            int.TryParse(TxtPlazo.Text, out int plazo);
            var res = await _ctrl.ProcesarCompraAsync(ced, met, plazo < 3 ? 6 : plazo, met == "QR" ? _codigoQrCarrito : "");
            if (!res.Exito) { LblResultadoCompra.Text = res.Mensaje; return; }

            _ctrl.Carrito.Clear();
            _codigoQrCarrito = "";
            ActualizarResumenCarrito();
            LblResultadoCompra.Text = $"✅ Factura #{res.NumeroFactura} • Total: ${res.Total:F2} ({res.MetodoPago})";
            if (!string.IsNullOrEmpty(res.ImagenQRBase64))
            {
                ImgQrFactura.Source = ImageSource.FromStream(() => new MemoryStream(Convert.FromBase64String(res.ImagenQRBase64)));
                ImgQrFactura.IsVisible = true;
            }
            if (res.TablaAmortizacion.Count > 0)
            {
                ColAmortizacion.ItemsSource = res.TablaAmortizacion;
                LblTitAmort.IsVisible = true;
                ColAmortizacion.IsVisible = true;
            }
            await CargarPartidosAsync();
        }

        private async void OnVaciarCarrito(object? s, EventArgs e)
        {
            if (_ctrl.Carrito.Count > 0)
                await _ctrl.LiberarAsientosAsync(_ctrl.Carrito.Select(x => x.AsientoCodigo).ToArray());
            _ctrl.Carrito.Clear();
            _codigoQrCarrito = "";
            ActualizarResumenCarrito();
        }

        // ==================== MIS COMPRAS, BANCO Y CRÉDITOS ====================
        private async Task CargarComprasYCreditosAsync()
        {
            string ced = _ctrl.SesionActual!.Cedula;
            var cta = await _ctrl.ConsultarCuentaBancoAsync(ced);
            LblSaldoBanco.Text = cta.Encontrada
                ? $"Cuenta {cta.NumeroCuenta} ({cta.TipoCuenta}) • {cta.EstadoCliente} • Saldo: ${cta.Saldo:F2}"
                : "Sin cuenta bancaria asociada";

            ColCompras.ItemsSource = await _ctrl.ListarComprasAsync(ced);

            PanelCreditosCompras.Children.Clear();
            var creditos = await _ctrl.ConsultarCreditosAsync(ced);
            if (creditos.Count == 0)
            {
                PanelCreditosCompras.Children.Add(new Label { Text = "No registra créditos directos aún.", FontSize = 12, TextColor = Colors.Gray });
                return;
            }
            foreach (var cr in creditos)
            {
                var box = new VerticalStackLayout { Spacing = 4 };
                box.Children.Add(new Label
                {
                    Text = $"Crédito #{cr.CreditoCodigo} — ${cr.Monto:F2} a {cr.PlazoMeses} meses ({cr.TasaAnual}% anual) [{cr.Estado}]",
                    FontAttributes = FontAttributes.Bold,
                    FontSize = 12,
                    TextColor = FifaThemeMaui.IsDark ? Color.FromArgb("#E5BC4B") : Color.FromArgb("#B68209")
                });
                foreach (var cu in cr.TablaAmortizacion)
                {
                    box.Children.Add(new Label
                    {
                        Text = cu.ResumenCuota,
                        FontSize = 11,
                        TextColor = FifaThemeMaui.IsDark ? Color.FromArgb("#F1F5F9") : Color.FromArgb("#0F172A")
                    });
                }
                PanelCreditosCompras.Children.Add(new Border
                {
                    BackgroundColor = FifaThemeMaui.IsDark ? Color.FromArgb("#0E1A30") : Colors.White,
                    Stroke = FifaThemeMaui.IsDark ? Color.FromArgb("#22375E") : Color.FromArgb("#DCE4F0"),
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                    Padding = 10,
                    Content = box
                });
            }
        }

        // ==================== DIVISAS ====================
        private async void OnConvertirDivisa(object? s, EventArgs e)
        {
            decimal.TryParse(TxtDivMonto.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal m);
            string orig = PckDivOrigen.SelectedItem?.ToString() ?? "USD";
            string dest = PckDivDestino.SelectedItem?.ToString() ?? "EUR";
            var r = await _ctrl.ConvertirDivisaAsync(orig, dest, m <= 0 ? 100 : m);
            LblDivisaRes.Text = r.Exito
                ? $"{r.MontoOriginal:F2} {r.Origen} = {r.MontoConvertido:F2} {r.Destino}\nTasa: {r.Tasa} • {r.Fecha} • {r.Fuente}"
                : r.Mensaje;
        }

        // ==================== PAGO QR ====================
        private async Task CargarQrDatosAsync()
        {
            string ced = _ctrl.SesionActual!.Cedula;
            var cta = await _ctrl.ConsultarCuentaBancoAsync(ced);
            LblSaldoQr.Text = cta.Encontrada ? $"Cuenta {cta.NumeroCuenta} ({cta.TipoCuenta}) • Saldo: ${cta.Saldo:F2}" : "Sin cuenta bancaria asociada";
            ColHistorialQr.ItemsSource = await _ctrl.ListarHistorialQRAsync(ced);
        }

        private async void OnGenerarQR(object? s, EventArgs e)
        {
            decimal.TryParse(TxtQrMonto.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal m);
            var qr = await _ctrl.GenerarQRAsync(_ctrl.SesionActual!.Cedula, TxtQrComercio.Text?.Trim() ?? "TicketPremium", TxtQrConcepto.Text?.Trim() ?? "Pago QR", m <= 0 ? 100 : m);
            TxtQrToken.Text = qr.CodigoQR;
            if (!string.IsNullOrEmpty(qr.ImagenQRBase64))
            {
                ImgQrMashup.Source = ImageSource.FromStream(() => new MemoryStream(Convert.FromBase64String(qr.ImagenQRBase64)));
                ImgQrMashup.IsVisible = true;
            }
            LblQrRes.Text = qr.Mensaje;
            await CargarQrDatosAsync();
        }

        private async void OnEscanearQrCamara(object? s, EventArgs e)
        {
            await Navigation.PushAsync(new EscanearQrPage(async code =>
            {
                TxtQrToken.Text = code;
                LblQrRes.Text = $"✅ QR escaneado con cámara: {code}";
                if (SwAutoPagarQr.IsToggled)
                {
                    await ConfirmarPagoQrActualAsync();
                }
            }));
        }

        private async void OnConfirmarQR(object? s, EventArgs e) => await ConfirmarPagoQrActualAsync();

        private async Task ConfirmarPagoQrActualAsync()
        {
            var r = await _ctrl.ConfirmarQRAsync(TxtQrToken.Text?.Trim() ?? "", _ctrl.SesionActual!.Cedula);
            if (r.Exito && !string.IsNullOrEmpty(r.FacturaNumero))
            {
                LblQrRes.Text = $"✅ FACTURA #{r.FacturaNumero} EMITIDA Y PAGADA CON QR!\nOperación: {r.NumeroOperacionBanco} | Total: ${r.Monto:F2} | Saldo: ${r.SaldoRestanteBanco:F2}";
                _ctrl.Carrito.Clear();
                ActualizarResumenCarrito();
                _ = CargarPartidosAsync();
            }
            else
            {
                LblQrRes.Text = r.Exito ? $"✅ Comprobante {r.NumeroOperacionBanco} | Debitado: ${r.Monto:F2} | Saldo: ${r.SaldoRestanteBanco:F2}" : r.Mensaje;
            }
            await CargarQrDatosAsync();
        }

        // ==================== ADMIN CRUD + REPORTE VENTAS ====================
        private async void OnEntidadAdminChanged(object? s, EventArgs e) => await CargarAdminListaAsync();
        private async void OnAdminRefrescar(object? s, EventArgs e) => await CargarAdminListaAsync();

        private async Task CargarAdminListaAsync()
        {
            string ent = PckEntidadAdmin.SelectedItem?.ToString() ?? "Partidos";
            _adminObjetos.Clear();
            var textos = new List<string>();
            try
            {
                switch (ent)
                {
                    case "Países":
                        foreach (var p in await _ctrl.ListarPaisesAsync()) { _adminObjetos.Add(p); textos.Add($"{p.Codigo} — {p.Nombre} ({p.Continente})"); }
                        break;
                    case "Estadios":
                        foreach (var e in await _ctrl.ListarEstadiosAsync()) { _adminObjetos.Add(e); textos.Add($"{e.Codigo} — {e.Nombre} | {e.Ciudad} ({e.PaisCodigo}) Cap:{e.CapacidadTotal:N0}"); }
                        break;
                    case "Localidades":
                        foreach (var l in await _ctrl.ListarLocalidadesAsync(null)) { _adminObjetos.Add(l); textos.Add($"{l.Codigo} — {l.Descripcion} | {l.EstadioCodigo} (${l.PrecioBase:F2})"); }
                        break;
                    case "Clientes":
                        foreach (var c in await _ctrl.ListarClientesAsync()) { _adminObjetos.Add(c); textos.Add($"{c.Cedula} — {c.Nombre} {c.Apellido} [{c.Rol}] ({c.FechaNacimiento})"); }
                        break;
                    default:
                        foreach (var p in await _ctrl.ListarTodosPartidosAsync()) { _adminObjetos.Add(p); textos.Add($"{p.Codigo} — {p.EquipoLocal} vs {p.EquipoVisitante} | {p.FechaHora} ({p.EstadioCodigo})"); }
                        break;
                }
                ColAdminLista.ItemsSource = textos;
            }
            catch (Exception ex) { LblAdminMsg.Text = "Error: " + ex.Message; }
        }

        private void OnAdminItemSelected(object? s, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is not string txt) return;
            var list = ColAdminLista.ItemsSource as List<string>;
            int idx = list?.IndexOf(txt) ?? -1;
            if (idx < 0 || idx >= _adminObjetos.Count) return;

            var obj = _adminObjetos[idx];
            if (obj is PaisDto pa) { TxtAdm1.Text = pa.Codigo; TxtAdm2.Text = pa.Nombre; TxtAdm3.Text = pa.Continente; TxtAdm4.Text = ""; TxtAdm5.Text = ""; }
            else if (obj is EstadioDto es) { TxtAdm1.Text = es.Codigo; TxtAdm2.Text = es.Nombre; TxtAdm3.Text = es.Ciudad; TxtAdm4.Text = es.CapacidadTotal.ToString(); TxtAdm5.Text = es.PaisCodigo; }
            else if (obj is LocalidadDto l) { TxtAdm1.Text = l.Codigo; TxtAdm2.Text = l.Descripcion; TxtAdm3.Text = l.Capacidad.ToString(); TxtAdm4.Text = l.PrecioBase.ToString(CultureInfo.InvariantCulture); TxtAdm5.Text = l.EstadioCodigo; }
            else if (obj is PartidoCatalogoDto p) { TxtAdm1.Text = p.Codigo; TxtAdm2.Text = p.EquipoLocal; TxtAdm3.Text = p.EquipoVisitante; TxtAdm4.Text = p.FechaHora; TxtAdm5.Text = p.EstadioCodigo; }
            else if (obj is ClienteDto c) { TxtAdm1.Text = c.Cedula; TxtAdm2.Text = c.Nombre; TxtAdm3.Text = c.Apellido; TxtAdm4.Text = c.FechaNacimiento; TxtAdm5.Text = c.Rol; }
        }

        private async void OnAdminGuardar(object? s, EventArgs e)
        {
            string ent = PckEntidadAdmin.SelectedItem?.ToString() ?? "Partidos";
            try
            {
                RespuestaOperacionDto r = ent switch
                {
                    "Países" => await _ctrl.GuardarPaisAsync(new PaisDto { Codigo = TxtAdm1.Text ?? "", Nombre = TxtAdm2.Text ?? "", Continente = TxtAdm3.Text ?? "América" }),
                    "Estadios" => await _ctrl.GuardarEstadioAsync(new EstadioDto { Codigo = TxtAdm1.Text ?? "", Nombre = TxtAdm2.Text ?? "", Ciudad = TxtAdm3.Text ?? "", CapacidadTotal = int.TryParse(TxtAdm4.Text, out int c) ? c : 50000, PaisCodigo = TxtAdm5.Text ?? "USA" }),
                    "Localidades" => await _ctrl.GuardarLocalidadAsync(new LocalidadDto { Codigo = TxtAdm1.Text ?? "", Descripcion = TxtAdm2.Text ?? "", Capacidad = int.TryParse(TxtAdm3.Text, out int cap) ? cap : 1000, PrecioBase = decimal.TryParse(TxtAdm4.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal pr) ? pr : 100, EstadioCodigo = TxtAdm5.Text ?? "EST-001" }),
                    "Clientes" => await _ctrl.GuardarClienteAdminAsync(new ClienteDto { Cedula = TxtAdm1.Text ?? "", Nombre = TxtAdm2.Text ?? "", Apellido = TxtAdm3.Text ?? "", FechaNacimiento = TxtAdm4.Text ?? "01/01/1995", Genero = "MASCULINO", Rol = string.IsNullOrWhiteSpace(TxtAdm5.Text) ? "CLIENTE" : TxtAdm5.Text }, "cliente123"),
                    _ => await _ctrl.GuardarPartidoAsync(new PartidoCatalogoDto { Codigo = TxtAdm1.Text ?? "", EquipoLocal = TxtAdm2.Text ?? "", EquipoVisitante = TxtAdm3.Text ?? "", FechaHora = TxtAdm4.Text ?? DateTime.Today.AddDays(7).ToString("dd/MM/yyyy") + " 18:00", EstadioCodigo = TxtAdm5.Text ?? "EST-001" })
                };
                LblAdminMsg.Text = r.Mensaje;
                await CargarAdminListaAsync();
            }
            catch (Exception ex) { LblAdminMsg.Text = "Error: " + ex.Message; }
        }

        private async void OnAdminEliminar(object? s, EventArgs e)
        {
            string ent = PckEntidadAdmin.SelectedItem?.ToString() ?? "Partidos";
            string id = TxtAdm1.Text?.Trim() ?? "";
            if (string.IsNullOrEmpty(id)) { LblAdminMsg.Text = "Ingrese Código o Cédula."; return; }
            try
            {
                RespuestaOperacionDto r = ent switch
                {
                    "Países" => await _ctrl.EliminarPaisAsync(id),
                    "Estadios" => await _ctrl.EliminarEstadioAsync(id),
                    "Localidades" => await _ctrl.EliminarLocalidadAsync(id),
                    "Clientes" => await _ctrl.EliminarClienteAsync(id),
                    _ => await _ctrl.EliminarPartidoAsync(id)
                };
                LblAdminMsg.Text = r.Mensaje;
                await CargarAdminListaAsync();
            }
            catch (Exception ex) { LblAdminMsg.Text = "Error: " + ex.Message; }
        }

        private async void OnGenerarReporte(object? s, EventArgs e)
        {
            string cod = TxtPartidoReporte.Text?.Trim() ?? "PAR-001";
            try
            {
                var rep = await _ctrl.ObtenerReporteVentasAsync(cod);
                var lines = new List<string>
                {
                    $"Partido: {rep.Partido}",
                    $"Fecha: {rep.Fecha} | Estadio: {rep.Estadio}",
                    "----------------------------------"
                };
                foreach (var d in rep.Detalles)
                    lines.Add($"• {d.Localidad}: {d.Vendidos} vendidos — ${d.TotalRecaudado:F2}");
                lines.Add($"TOTAL GENERAL: {rep.TotalVendidos} vendidos — ${rep.TotalRecaudado:F2}");
                LblReporteResumen.Text = string.Join("\n", lines);
            }
            catch (Exception ex) { LblReporteResumen.Text = "Error: " + ex.Message; }
        }
    }
}
