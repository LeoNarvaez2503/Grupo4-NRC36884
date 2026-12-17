using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.Web.WebView2.WinForms;
using ec.edu.monster.controller;
using ec.edu.monster.model;

namespace ec.edu.monster.view
{
    public class DashboardView : Form
    {
        private readonly AppControlador _ctrl;
        public bool CerrarSesionSolicitado { get; private set; }

        // Top bar & Navigation
        private readonly Panel _topBar = new();
        private readonly Panel _contentHost = new();
        private readonly Button _btnTheme = new();
        private readonly Button _btnNavCarrito = new();
        private readonly Dictionary<string, Button> _navButtons = new();
        private readonly Dictionary<string, Control> _views = new();
        private string _vistaActiva = "inicio";

        // Partidos (with visual cards, flags & pagination)
        private List<PartidoCatalogoDto> _partidosCache = new();
        private List<PartidoCatalogoDto> _partidosFiltrados = new();
        private string _filtroPais = "";
        private int _paginaActual = 0;
        private const int TamPagina = 9;
        private readonly ComboBox _grupo = new() { Width = 155, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox _txtFiltroPartido = new() { Width = 280 };
        private readonly FlowLayoutPanel _flowPartidos = new();
        private readonly Label _lblPaginacion = new() { AutoSize = true };

        // Estadio & Asientos (Template Estadio + Estadio Real al lado)
        private string _partidoActual = "PAR-001";
        private PartidoCatalogoDto? _partidoActualDto;
        private readonly PictureBox _picFlagLocal = new() { Size = new Size(48, 32), SizeMode = PictureBoxSizeMode.StretchImage };
        private readonly PictureBox _picFlagVisitante = new() { Size = new Size(48, 32), SizeMode = PictureBoxSizeMode.StretchImage };
        private readonly PictureBox _picFlagSede = new() { Size = new Size(24, 16), SizeMode = PictureBoxSizeMode.StretchImage };
        private readonly Label _lblScoreTeams = new() { AutoSize = true, Font = new Font("Segoe UI", 14, FontStyle.Bold) };
        private readonly Label _lblScoreVenue = new() { AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        private readonly FlowLayoutPanel _flowLocalidades = new() { Dock = DockStyle.Top, Height = 44, AutoScroll = true, Padding = new Padding(4) };
        private readonly Panel _pnlEstadioBoard = new() { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(10) };
        private readonly PictureBox _picEstadioReal = new() { Dock = DockStyle.Top, Height = 195, SizeMode = PictureBoxSizeMode.Zoom, Cursor = Cursors.Hand };
        private readonly Label _lblEstadioRealNom = new() { AutoSize = true, Font = new Font("Segoe UI", 12, FontStyle.Bold) };
        private readonly Label _lblEstadioRealMeta = new() { AutoSize = true, MaximumSize = new Size(310, 0), Font = new Font("Segoe UI", 8.5f) };
        private readonly TextBox _txtOcupanteNom = new() { Dock = DockStyle.Top };
        private readonly TextBox _txtOcupanteCed = new() { Dock = DockStyle.Top };
        private readonly List<AsientoMapaDto> _asientosSeleccionados = new();
        private readonly Label _lblSelAsientos = new() { AutoSize = true, MaximumSize = new Size(310, 0), Font = new Font("Segoe UI", 9f) };
        private readonly Label _lblSubSel = new() { AutoSize = true, Font = new Font("Segoe UI", 12, FontStyle.Bold) };

        // Carrito & Facturación
        private readonly DataGridView _dgvCarrito = CrearGrid();
        private readonly TextBox _txtCedulaComprador = new() { Width = 150 };
        private readonly Label _lblClienteComprador = new() { AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
        private readonly ComboBox _cmbMetodoPago = new() { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown _numPlazo = new() { Minimum = 3, Maximum = 18, Value = 6, Width = 68 };
        private readonly Label _lblResumenTotales = new() { AutoSize = true, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
        private readonly Label _lblEvalCredito = new() { AutoSize = true, MaximumSize = new Size(760, 0) };
        private readonly DataGridView _dgvAmortizacion = CrearGrid();
        private readonly PictureBox _picQrCarrito = new() { Width = 120, Height = 120, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White };
        private readonly ComboBox _cmbDivRapida = new() { Width = 80, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Label _lblDivRapida = new() { AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
        private string _codigoQrCarrito = "";

        // Mis Compras & Créditos
        private readonly DataGridView _dgvCompras = CrearGrid();
        private readonly DataGridView _dgvCreditos = CrearGrid();
        private readonly DataGridView _dgvAmortCompra = CrearGrid();
        private readonly Label _lblSaldoBanco = new() { AutoSize = true, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
        private List<CreditoBancoDto> _creditosCache = new();

        // Divisas
        private readonly ComboBox _cmbOrigenDiv = new() { Width = 95, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _cmbDestinoDiv = new() { Width = 95, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox _txtMontoDiv = new() { Width = 130, Text = "100.00" };
        private readonly Label _lblResultadoDiv = new() { AutoSize = true, Font = new Font("Segoe UI", 18, FontStyle.Bold) };
        private readonly Label _lblMetaDiv = new() { AutoSize = true, Font = new Font("Segoe UI", 9.5f) };

        // Mapa Estadios
        private List<EstadioMapaDto> _estadiosMapaCache = new();
        private (double lat, double lon, string nom) _origenMapa = (40.7580, -73.9855, "Times Square NYC");
        private readonly Label _lblOrigenMapa = new() { AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
        private readonly DataGridView _dgvEstadiosMapa = CrearGrid();
        private readonly PictureBox _picEstadioMapa = new() { Dock = DockStyle.Top, Height = 185, SizeMode = PictureBoxSizeMode.Zoom };
        private readonly Label _lblInfoEstadioMapa = new() { AutoSize = true, MaximumSize = new Size(340, 0), Font = new Font("Segoe UI", 9f) };
        private readonly Label _lblRutaOsrm = new() { AutoSize = true, MaximumSize = new Size(340, 0), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        private readonly ListBox _lstPasosOsrm = new() { Dock = DockStyle.Fill };

        // Pago QR
        private readonly Label _lblSaldoQr = new() { AutoSize = true, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };
        private readonly TextBox _txtQrComercio = new() { Width = 210, Text = "TicketPremium FIFA 2026" };
        private readonly TextBox _txtQrConcepto = new() { Width = 210, Text = "Pago de localidades FIFA 2026" };
        private readonly TextBox _txtQrMonto = new() { Width = 100, Text = "100.00" };
        private readonly TextBox _txtQrToken = new() { Width = 310 };
        private readonly PictureBox _picQrMashup = new() { Width = 150, Height = 150, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White };
        private readonly Label _lblComprobanteQr = new() { AutoSize = true, MaximumSize = new Size(420, 0), Font = new Font("Segoe UI", 9f) };
        private readonly DataGridView _dgvHistorialQr = CrearGrid();

        // Admin CRUD & Reporte
        private readonly ComboBox _cmbEntidadCrud = new() { Width = 175, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly DataGridView _dgvCrud = CrearGrid();
        private readonly TextBox _crud1 = new() { Width = 125, PlaceholderText = "Código / Cédula" };
        private readonly TextBox _crud2 = new() { Width = 150, PlaceholderText = "Nombre / Local" };
        private readonly TextBox _crud3 = new() { Width = 150, PlaceholderText = "Ciudad / Visitante / Apellido" };
        private readonly TextBox _crud4 = new() { Width = 135, PlaceholderText = "Fecha / Cap / País" };
        private readonly TextBox _crud5 = new() { Width = 135, PlaceholderText = "Estadio / Precio / Rol" };
        private readonly ComboBox _cmbPartidoReporte = new() { Width = 360, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Label _lblCabeceraReporte = new() { AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
        private readonly DataGridView _dgvReporte = CrearGrid();

        private readonly System.Windows.Forms.Timer _qrPollTimer = new() { Interval = 2500 };
        private readonly WebView2 _webMapa = new() { Dock = DockStyle.Fill };
        private bool _webMapaInicializado = false;
        public DashboardView(AppControlador ctrl)
        {
            _ctrl = ctrl;
            _qrPollTimer.Tick += (_, _) => VerificarPagoQrRemoto();
            FormClosed += (_, _) => _qrPollTimer.Dispose();
            var ses = _ctrl.SesionActual!;
            Text = $"TicketPremium FIFA 2026 (#WeAre26) — {ses.NombreCompleto} [{ses.Rol}]";
            Size = new Size(1340, 820);
            MinimumSize = new Size(1160, 720);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.2f);

            var ribbon = FifaTheme.CrearRibbonTricolor(5);
            ConstruirTopBar(ses);

            _contentHost.Dock = DockStyle.Fill;
            _contentHost.Padding = new Padding(14, 10, 14, 12);

            _views["inicio"] = CrearVistaInicio();
            _views["partidos"] = CrearVistaPartidos();
            _views["asientos"] = CrearVistaAsientos();
            _views["carrito"] = CrearVistaCarrito();
            _views["compras"] = CrearVistaCompras();
            _views["divisas"] = CrearVistaDivisas();
            _views["mapa"] = CrearVistaMapa();
            _views["qr"] = CrearVistaQR();
            _views["admin"] = CrearVistaAdmin();

            foreach (var v in _views.Values)
            {
                v.Dock = DockStyle.Fill;
                v.Visible = false;
                _contentHost.Controls.Add(v);
            }

            Controls.Add(_contentHost);
            Controls.Add(_topBar);
            Controls.Add(ribbon);

            MostrarVista("inicio");
            AplicarTemaGlobal();
            Load += (_, _) => CargarInicial();
        }

        private void ConstruirTopBar(UsuarioSesionDto ses)
        {
            _topBar.Dock = DockStyle.Top;
            _topBar.Height = 88;
            _topBar.Padding = new Padding(14, 6, 14, 4);

            var row1 = new Panel { Dock = DockStyle.Top, Height = 36, Tag = "card" };
            var lblBrand = new Label
            {
                Text = "⚽ TICKET PREMIUM #WeAre26",
                AutoSize = true,
                Dock = DockStyle.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Tag = "title"
            };

            var flowRight = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Tag = "card"
            };

            var btnSalir = new Button
            {
                Text = "SALIR",
                AutoSize = true,
                Height = 30,
                Padding = new Padding(10, 0, 10, 0),
                BackColor = FifaTheme.WcRed,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Tag = "fixed"
            };
            btnSalir.FlatAppearance.BorderSize = 0;
            btnSalir.Click += (_, _) => { CerrarSesionSolicitado = true; Close(); };

            _btnTheme.Text = FifaTheme.ThemeButtonText;
            _btnTheme.AutoSize = true;
            _btnTheme.Height = 30;
            _btnTheme.Padding = new Padding(8, 0, 8, 0);
            _btnTheme.FlatStyle = FlatStyle.Flat;
            _btnTheme.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnTheme.Cursor = Cursors.Hand;
            _btnTheme.Margin = new Padding(6, 0, 6, 0);
            _btnTheme.Click += (_, _) =>
            {
                FifaTheme.IsDark = !FifaTheme.IsDark;
                AplicarTemaGlobal();
                if (_vistaActiva == "partidos") RenderizarTarjetasPartidos();
                if (_vistaActiva == "asientos") CargarAsientos(_partidoActual);
            };

            var lblUser = new Label
            {
                Text = $"{ses.NombreCompleto} ({ses.Rol})",
                AutoSize = true,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Margin = new Padding(0, 7, 8, 0),
                Tag = "gold"
            };

            flowRight.Controls.Add(btnSalir);
            flowRight.Controls.Add(_btnTheme);
            flowRight.Controls.Add(lblUser);
            row1.Controls.Add(lblBrand);
            row1.Controls.Add(flowRight);

            var row2 = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 40,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(0, 4, 0, 0),
                Tag = "card"
            };

            void AddNav(string key, string texto, Button? customBtn = null)
            {
                var b = customBtn ?? new Button();
                b.Text = texto;
                b.AutoSize = true;
                b.Height = 30;
                b.Padding = new Padding(8, 0, 8, 0);
                b.Margin = new Padding(0, 1, 6, 0);
                b.FlatStyle = FlatStyle.Flat;
                b.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
                b.Cursor = Cursors.Hand;
                b.Click += (_, _) => MostrarVista(key);
                _navButtons[key] = b;
                row2.Controls.Add(b);
            }

            AddNav("inicio", "Inicio");
            AddNav("partidos", "Partidos");
            AddNav("asientos", "Estadio");
            AddNav("carrito", "Carrito (0)", _btnNavCarrito);
            AddNav("compras", "Mis Compras");
            AddNav("divisas", "Divisas");
            AddNav("mapa", "Mapa Estadios");
            AddNav("qr", "Pago QR");
            AddNav("admin", "🛡 Admin");

            _topBar.Controls.Add(row2);
            _topBar.Controls.Add(row1);
        }

        private void MostrarVista(string key)
        {
            _vistaActiva = key;
            foreach (var kv in _views) kv.Value.Visible = kv.Key == key;
            ActualizarEstiloNav();

            if (key == "partidos" && _partidosCache.Count == 0) CargarPartidos();
            else if (key == "asientos" && _pnlEstadioBoard.Controls.Count == 0) CargarAsientos(_partidoActual);
            else if (key == "carrito") { try { _ctrl.SincronizarCarritoDesdeServidor(); } catch { } RefrescarCarrito(); }
            else if (key == "compras") CargarComprasYCreditos();
            else if (key == "mapa") { if (_estadiosMapaCache.Count == 0) CargarEstadiosMapa(); _ = InicializarMapaWebViewAsync(); }
            else if (key == "qr") CargarHistorialQr();
            else if (key == "admin" && _dgvCrud.DataSource == null) CargarCrud();
        }

        private void ActualizarEstiloNav()
        {
            foreach (var kv in _navButtons)
            {
                bool active = kv.Key == _vistaActiva;
                kv.Value.BackColor = active ? FifaTheme.PrimaryBg : FifaTheme.SurfaceAlt;
                kv.Value.ForeColor = active ? FifaTheme.PrimaryText : FifaTheme.Text;
                kv.Value.FlatAppearance.BorderColor = active ? FifaTheme.PrimaryBg : FifaTheme.Border;
            }
        }

        private static DataGridView CrearGrid() => new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            MultiSelect = false
        };

        private static Button CrearBoton(string txt, string styleTag = "primary", int w = 150, int h = 34)
        {
            var b = new Button
            {
                Text = txt,
                Width = w,
                Height = h,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Tag = styleTag
            };
            if (styleTag == "danger") { b.BackColor = FifaTheme.WcRed; b.ForeColor = Color.White; b.FlatAppearance.BorderSize = 0; }
            else if (styleTag == "green") { b.BackColor = FifaTheme.WcGreen; b.ForeColor = Color.White; b.FlatAppearance.BorderSize = 0; }
            return b;
        }

        private static Panel CrearHeroBanner(string titulo, string subtitulo)
        {
            var p = new Panel { Dock = DockStyle.Top, Height = 72, Padding = new Padding(16, 10, 16, 10), Margin = new Padding(0, 0, 0, 10), Tag = "card" };
            var leftBar = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = FifaTheme.WcBlue, Tag = "fixed" };
            var lblT = new Label { Text = titulo, Dock = DockStyle.Top, Height = 30, Font = new Font("Segoe UI", 15, FontStyle.Bold), Padding = new Padding(8, 0, 0, 0), Tag = "title" };
            var lblS = new Label { Text = subtitulo, Dock = DockStyle.Top, Height = 20, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Padding = new Padding(8, 0, 0, 0), Tag = "muted" };
            p.Controls.Add(lblS);
            p.Controls.Add(lblT);
            p.Controls.Add(leftBar);
            p.Controls.Add(FifaTheme.CrearRibbonTricolor(3));
            return p;
        }

        // ==================== 1. INICIO (MISMA INTERFAZ QUE CLIWEB) ====================
        private Control CrearVistaInicio()
        {
            var scroll = new Panel { AutoScroll = true, Tag = "bg" };
            var root = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Padding = new Padding(4) };

            var hero = new TableLayoutPanel { Dock = DockStyle.Top, Height = 450, ColumnCount = 2, Padding = new Padding(18), Tag = "card" };
            hero.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
            hero.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));

            // Izquierda
            var left = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 10, 14, 6), Tag = "card" };
            var hosts = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 30, Tag = "card" };
            hosts.Controls.Add(CrearChipSede("CAN", "CANADÁ", FifaTheme.WcRed));
            hosts.Controls.Add(CrearChipSede("MEX", "MÉXICO", FifaTheme.WcGreen));
            hosts.Controls.Add(CrearChipSede("USA", "ESTADOS UNIDOS", FifaTheme.WcBlue));

            var lblH1 = new Label { Text = "MUNDIAL DE FÚTBOL\nFIFA 2026 • #WeAre26", Dock = DockStyle.Top, Padding = new Padding(0, 14, 0, 8), Font = new Font("Segoe UI", 22, FontStyle.Bold), Tag = "title" };
            var lblP = new Label
            {
                Text = "Explora los partidos por grupo, conoce los estadios y elige tus asientos.",
                Dock = DockStyle.Top, Padding = new Padding(0, 0, 0, 14), Font = new Font("Segoe UI", 10f), Tag = "muted"
            };

            var kpis = new TableLayoutPanel { Dock = DockStyle.Top, Height = 94, RowCount = 1, ColumnCount = 4, Padding = new Padding(0, 8, 0, 8), Tag = "card" };
            kpis.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            for (int i = 0; i < 4; i++) kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            kpis.Controls.Add(CrearKpi("3", "PAÍSES SEDE", FifaTheme.WcRed), 0, 0);
            kpis.Controls.Add(CrearKpi("48", "SELECCIONES", FifaTheme.WcGreen), 1, 0);
            kpis.Controls.Add(CrearKpi("104", "PARTIDOS", FifaTheme.WcBlue), 2, 0);
            kpis.Controls.Add(CrearKpi("16", "ESTADIOS", Color.FromArgb(182, 130, 9)), 3, 0);

            var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(0, 12, 0, 0), Tag = "card" };
            var bPar = CrearBoton("⚽ VER PARTIDOS", "primary", 160, 38);
            bPar.Click += (_, _) => MostrarVista("partidos");
            var bMap = CrearBoton("🌎 VER MAPA", "outline", 136, 38);
            bMap.Click += (_, _) => MostrarVista("mapa");
            var bDiv = CrearBoton("💱 DIVISAS", "outline", 110, 38);
            bDiv.Click += (_, _) => MostrarVista("divisas");
            foreach (var boton in new[] { bPar, bMap, bDiv })
            {
                boton.AutoSize = true;
                boton.MinimumSize = boton.Size;
                boton.Padding = new Padding(8, 2, 8, 2);
            }
            actions.Controls.AddRange(new Control[] { bPar, bMap, bDiv });

            left.Controls.Add(actions);
            left.Controls.Add(kpis);
            left.Controls.Add(lblP);
            left.Controls.Add(lblH1);
            left.Controls.Add(hosts);

            // Derecha: Mascotas oficiales
            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0), Tag = "card" };
            var pic = new PictureBox { Dock = DockStyle.Top, Height = 285, SizeMode = PictureBoxSizeMode.Zoom, Image = FifaVisualHelper.ObtenerMascotasImage(), BackColor = Color.FromArgb(14, 26, 48) };
            var mascGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Padding = new Padding(6), Tag = "subpanel" };
            for (int i = 0; i < 3; i++) mascGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            mascGrid.Controls.Add(CrearMascotCard("CAN", "Maple™", "Alce canadiense\nArquero", FifaTheme.WcRed), 0, 0);
            mascGrid.Controls.Add(CrearMascotCard("MEX", "Zayu™", "Jaguar mexicano\nDelantero", FifaTheme.WcGreen), 1, 0);
            mascGrid.Controls.Add(CrearMascotCard("USA", "Clutch™", "Águila EE. UU.\nMediocampista", FifaTheme.WcBlue), 2, 0);
            right.Controls.Add(mascGrid);
            right.Controls.Add(pic);

            hero.Controls.Add(left, 0, 0);
            hero.Controls.Add(right, 1, 0);

            // Tira de 4 módulos
            var strip = new TableLayoutPanel { Dock = DockStyle.Top, Height = 128, ColumnCount = 4, Padding = new Padding(0, 14, 0, 0), Tag = "bg" };
            strip.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            for (int i = 0; i < 4; i++) strip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            strip.Controls.Add(CrearFeatureTile("✅ Pago en Efectivo", "12 % de descuento, IVA del 15 % y factura al instante.", FifaTheme.WcGreen), 0, 0);
            strip.Controls.Add(CrearFeatureTile("🏦 Crédito Directo", "Consulta tu cupo y simula de 3 a 18 cuotas.", FifaTheme.WcBlue), 1, 0);
            strip.Controls.Add(CrearFeatureTile("📱 Pago QR Instantáneo", "Genera o escanea un QR para pagar desde tu cuenta.", FifaTheme.WcRed), 2, 0);
            strip.Controls.Add(CrearFeatureTile("🏟 Estadios Reales", "Explora los 16 estadios y calcula la ruta en el mapa.", Color.FromArgb(182, 130, 9)), 3, 0);

            // Medir después de distribuir las columnas: el ancho disponible y la escala
            // de Windows determinan cuántas líneas ocupa cada texto.
            void AjustarInicio()
            {
                int ancho = left.ClientSize.Width - left.Padding.Horizontal;
                if (ancho < 100) return;
                var limite = new Size(ancho, 0);
                hosts.Height = hosts.GetPreferredSize(limite).Height;
                lblH1.Height = lblH1.GetPreferredSize(limite).Height;
                lblP.Height = lblP.GetPreferredSize(limite).Height;
                actions.Height = actions.GetPreferredSize(limite).Height;
                int contenido = left.Padding.Vertical + hosts.Height + lblH1.Height + lblP.Height
                    + kpis.Height + actions.Height + left.Margin.Vertical + hero.Padding.Vertical;
                hero.Height = Math.Max(450, contenido);
                strip.Height = strip.Padding.Vertical + strip.Controls.Cast<Control>().Max(tile =>
                {
                    int disponible = Math.Max(1, tile.ClientSize.Width - tile.Padding.Horizontal - 4);
                    return tile.Margin.Vertical + tile.Padding.Vertical + tile.Controls.OfType<Label>()
                        .Sum(label => Math.Max(label.Dock == DockStyle.Top ? label.Height : 0,
                            label.GetPreferredSize(new Size(disponible, 0)).Height));
                }) + 8;
            }

            root.Controls.Add(hero);
            root.Controls.Add(strip);
            scroll.Controls.Add(root);
            scroll.ClientSizeChanged += (_, _) => AjustarInicio();
            scroll.VisibleChanged += (_, _) => { if (scroll.Visible) AjustarInicio(); };
            scroll.DpiChangedAfterParent += (_, _) => AjustarInicio();
            return scroll;
        }

        private Panel CrearChipSede(string pais, string texto, Color accent)
        {
            var p = new Panel { Height = 26, AutoSize = true, Padding = new Padding(6, 3, 10, 3), Margin = new Padding(0, 0, 8, 0), BackColor = accent, Tag = "fixed" };
            var pic = new PictureBox { Location = new Point(6, 5), Size = new Size(20, 14), SizeMode = PictureBoxSizeMode.StretchImage };
            FifaVisualHelper.CargarBanderaSedeEnPictureBox(pic, pais, 40);
            var l = new Label { Text = texto, Location = new Point(30, 4), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.2f, FontStyle.Bold), Tag = "fixed" };
            p.Controls.Add(pic);
            p.Controls.Add(l);
            return p;
        }

        private Panel CrearKpi(string num, string lbl, Color accent)
        {
            var p = new Panel { Dock = DockStyle.Fill, Margin = new Padding(4), Tag = "subpanel" };
            var bar = new Panel { Dock = DockStyle.Top, Height = 3, BackColor = accent, Tag = "fixed" };
            var l1 = new Label { Text = num, Dock = DockStyle.Top, Height = 42, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = accent, Tag = "fixed" };
            var l2 = new Label { Text = lbl, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 7.5f, FontStyle.Bold), Tag = "muted" };
            p.Controls.Add(l2);
            p.Controls.Add(l1);
            p.Controls.Add(bar);
            return p;
        }

        private Panel CrearMascotCard(string pais, string nombre, string desc, Color accent)
        {
            var p = new Panel { Dock = DockStyle.Fill, Margin = new Padding(4), Padding = new Padding(8, 6, 8, 6), Tag = "card" };
            var bar = new Panel { Dock = DockStyle.Top, Height = 4, BackColor = accent, Tag = "fixed" };
            var head = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 26, Tag = "card" };
            var pic = new PictureBox { Size = new Size(22, 15), Margin = new Padding(0, 4, 4, 0), SizeMode = PictureBoxSizeMode.StretchImage };
            FifaVisualHelper.CargarBanderaSedeEnPictureBox(pic, pais, 40);
            var lN = new Label { Text = nombre, AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Margin = new Padding(0, 2, 0, 0), Tag = "title" };
            head.Controls.Add(pic);
            head.Controls.Add(lN);
            var lD = new Label { Text = desc, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.2f), Tag = "muted" };
            p.Controls.Add(lD);
            p.Controls.Add(head);
            p.Controls.Add(bar);
            return p;
        }

        private Panel CrearFeatureTile(string titulo, string desc, Color accent)
        {
            var p = new Panel { Dock = DockStyle.Fill, Margin = new Padding(5), Padding = new Padding(12, 10, 12, 10), Tag = "card" };
            var bar = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = accent, Tag = "fixed" };
            var l1 = new Label { Text = titulo, Dock = DockStyle.Top, Height = 24, Font = new Font("Segoe UI", 9.8f, FontStyle.Bold), Padding = new Padding(6, 0, 0, 0), Tag = "title" };
            var l2 = new Label { Text = desc, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.5f), Padding = new Padding(6, 4, 0, 0), Tag = "muted" };
            p.Controls.Add(l2);
            p.Controls.Add(l1);
            p.Controls.Add(bar);
            return p;
        }

        // ==================== 2. CATÁLOGO DE PARTIDOS CON BANDERAS Y FOTOS ====================
        private Control CrearVistaPartidos()
        {
            var panel = new Panel { Tag = "bg" };
            var hero = CrearHeroBanner("CATÁLOGO DE PARTIDOS FIFA 2026", "#WeAre26 • 48 SELECCIONES CON BANDERAS • 16 ESTADIOS REALES");

            var filterBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10, 9, 10, 8), Tag = "card" };
            _grupo.Items.AddRange(GruposMundial.Opciones);
            _grupo.SelectedIndex = 0;
            _grupo.SelectedIndexChanged += (_, _) => { _paginaActual = 0; AplicarFiltroPartidos(); };
            _txtFiltroPartido.PlaceholderText = "Buscar selección, estadio o código (ej. Ecuador, Brasil, Azteca)...";
            var btnFiltrar = CrearBoton("FILTRAR", "primary", 95, 30);
            btnFiltrar.Click += (_, _) => { _paginaActual = 0; AplicarFiltroPartidos(); };
            var btnTodos = CrearBoton("TODOS", "outline", 82, 30);
            btnTodos.Click += (_, _) => { _grupo.SelectedIndex = 0; _txtFiltroPartido.Text = ""; _filtroPais = ""; _paginaActual = 0; AplicarFiltroPartidos(); };
            var btnCan = CrearBoton("CAN", "outline", 65, 30);
            btnCan.Click += (_, _) => { _filtroPais = "CAN"; _paginaActual = 0; AplicarFiltroPartidos(); };
            var btnMex = CrearBoton("MEX", "outline", 65, 30);
            btnMex.Click += (_, _) => { _filtroPais = "MEX"; _paginaActual = 0; AplicarFiltroPartidos(); };
            var btnUsa = CrearBoton("USA", "outline", 65, 30);
            btnUsa.Click += (_, _) => { _filtroPais = "USA"; _paginaActual = 0; AplicarFiltroPartidos(); };

            var btnPrev = CrearBoton("◀ Anterior", "outline", 96, 30);
            btnPrev.Click += (_, _) => { if (_paginaActual > 0) { _paginaActual--; RenderizarTarjetasPartidos(); } };
            var btnNext = CrearBoton("Siguiente ▶", "outline", 100, 30);
            btnNext.Click += (_, _) => { if ((_paginaActual + 1) * TamPagina < _partidosFiltrados.Count) { _paginaActual++; RenderizarTarjetasPartidos(); } };
            _lblPaginacion.Margin = new Padding(8, 7, 8, 0);
            _lblPaginacion.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            _lblPaginacion.Tag = "gold";

            filterBar.Controls.AddRange(new Control[] { _txtFiltroPartido, _grupo, btnFiltrar, btnTodos, btnCan, btnMex, btnUsa, btnPrev, _lblPaginacion, btnNext });

            _flowPartidos.Dock = DockStyle.Fill;
            _flowPartidos.AutoScroll = true;
            _flowPartidos.Padding = new Padding(4, 10, 4, 10);
            _flowPartidos.Tag = "bg";

            panel.Controls.Add(_flowPartidos);
            panel.Controls.Add(filterBar);
            panel.Controls.Add(hero);
            return panel;
        }

        private void CargarPartidos()
        {
            try
            {
                _partidosCache = _ctrl.ListarPartidosDisponibles();
                _cmbPartidoReporte.DataSource = _partidosCache.ToList();
                _cmbPartidoReporte.DisplayMember = "DetallePartido";
                _cmbPartidoReporte.ValueMember = "Codigo";
                AplicarFiltroPartidos();
            }
            catch (Exception ex) { MessageBox.Show("Error cargando partidos: " + ex.Message); }
        }

        private void AplicarFiltroPartidos()
        {
            string q = _txtFiltroPartido.Text.Trim();
            _partidosFiltrados = _partidosCache.Where(p =>
                (_grupo.SelectedIndex <= 0 || p.Grupo == _grupo.Text) &&
                (string.IsNullOrEmpty(_filtroPais) || p.PaisCodigo.Equals(_filtroPais, StringComparison.OrdinalIgnoreCase)) &&
                (string.IsNullOrEmpty(q)
                    || p.EquipoLocal.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || p.EquipoVisitante.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || p.EstadioNombre.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || p.Codigo.Contains(q, StringComparison.OrdinalIgnoreCase))
            ).ToList();
            RenderizarTarjetasPartidos();
        }

        private void RenderizarTarjetasPartidos()
        {
            _flowPartidos.SuspendLayout();
            _flowPartidos.Controls.Clear();

            int totalPags = Math.Max(1, (int)Math.Ceiling(_partidosFiltrados.Count / (double)TamPagina));
            if (_paginaActual >= totalPags) _paginaActual = totalPags - 1;
            _lblPaginacion.Text = $"Pág. {_paginaActual + 1}/{totalPags} ({_partidosFiltrados.Count})";

            var slice = _partidosFiltrados.Skip(_paginaActual * TamPagina).Take(TamPagina);
            foreach (var p in slice)
            {
                var card = new Panel
                {
                    Width = 402,
                    Height = 278,
                    Margin = new Padding(7),
                    BackColor = FifaTheme.Surface,
                    BorderStyle = BorderStyle.FixedSingle
                };

                var accent = new Panel { Dock = DockStyle.Top, Height = 4, BackColor = FifaVisualHelper.ObtenerColorSede(p.PaisCodigo) };

                // Banner foto real del estadio
                var banner = new Panel { Dock = DockStyle.Top, Height = 104, BackColor = Color.FromArgb(14, 26, 48) };
                var picEst = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.StretchImage, Image = FifaVisualHelper.ObtenerEstadioImage(p.EstadioCodigo) };
                var lblCode = new Label
                {
                    Text = $" {p.Codigo} • {p.Grupo} ",
                    Location = new Point(8, 8),
                    AutoSize = true,
                    BackColor = Color.FromArgb(200, 7, 13, 25),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                    Padding = new Padding(3, 2, 3, 2)
                };
                var lblDisp = new Label
                {
                    Text = $" {p.TotalDisponibles} disp. ",
                    Location = new Point(312, 8),
                    AutoSize = true,
                    BackColor = FifaTheme.WcGreen,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                    Padding = new Padding(3, 2, 3, 2)
                };
                var lblEstCap = new Label
                {
                    Text = $" 🏟 {p.EstadioNombre} — {p.Ciudad} ",
                    Dock = DockStyle.Bottom,
                    Height = 22,
                    BackColor = Color.FromArgb(205, 7, 13, 25),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleLeft
                };
                banner.Controls.Add(lblCode);
                banner.Controls.Add(lblDisp);
                banner.Controls.Add(lblEstCap);
                banner.Controls.Add(picEst);
                lblCode.BringToFront();
                lblDisp.BringToFront();
                lblEstCap.BringToFront();

                // Equipos con banderas
                var teams = new TableLayoutPanel { Dock = DockStyle.Top, Height = 92, ColumnCount = 3, BackColor = FifaTheme.Surface, Padding = new Padding(8, 8, 8, 2) };
                teams.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
                teams.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));
                teams.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

                Panel CrearColEquipo(string nombre)
                {
                    var col = new Panel { Dock = DockStyle.Fill, BackColor = FifaTheme.Surface };
                    var pic = new PictureBox { Size = new Size(48, 32), Location = new Point(52, 4), SizeMode = PictureBoxSizeMode.StretchImage, BorderStyle = BorderStyle.FixedSingle };
                    FifaVisualHelper.CargarBanderaEnPictureBox(pic, nombre, 80);
                    var lbl = new Label { Text = nombre, Dock = DockStyle.Bottom, Height = 38, TextAlign = ContentAlignment.TopCenter, ForeColor = FifaTheme.TextStrong, Font = new Font("Segoe UI", 9.2f, FontStyle.Bold) };
                    col.Controls.Add(pic);
                    col.Controls.Add(lbl);
                    return col;
                }

                var vsLbl = new Label { Text = "VS\n2026", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = FifaTheme.Gold, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
                teams.Controls.Add(CrearColEquipo(p.EquipoLocal), 0, 0);
                teams.Controls.Add(vsLbl, 1, 0);
                teams.Controls.Add(CrearColEquipo(p.EquipoVisitante), 2, 0);

                var meta = new Label
                {
                    Text = $"📅 {p.FechaHora}   |   {p.Ciudad} ({p.PaisCodigo})",
                    Dock = DockStyle.Top,
                    Height = 24,
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = FifaTheme.Muted,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
                };

                var btnVer = new Button
                {
                    Text = "VER ESTADIO Y ASIENTOS",
                    Dock = DockStyle.Bottom,
                    Height = 36,
                    BackColor = FifaTheme.PrimaryBg,
                    ForeColor = FifaTheme.PrimaryText,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnVer.FlatAppearance.BorderSize = 0;
                btnVer.Click += (_, _) =>
                {
                    _partidoActual = p.Codigo;
                    CargarAsientos(p.Codigo);
                    MostrarVista("asientos");
                };

                card.Controls.Add(btnVer);
                card.Controls.Add(meta);
                card.Controls.Add(teams);
                card.Controls.Add(banner);
                card.Controls.Add(accent);
                _flowPartidos.Controls.Add(card);
            }
            _flowPartidos.ResumeLayout();
        }

        // ==================== 3. ESTADIO & ASIENTOS + FOTO REAL AL LADO ====================
        private Control CrearVistaAsientos()
        {
            var panel = new Panel { Tag = "bg" };

            // Marcador superior con banderas
            var header = new Panel { Dock = DockStyle.Top, Height = 64, Padding = new Padding(14, 10, 14, 10), Tag = "card" };
            var scoreFlow = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 780, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Tag = "card" };
            _picFlagLocal.Margin = new Padding(0, 6, 8, 0);
            _picFlagVisitante.Margin = new Padding(8, 6, 0, 0);
            _lblScoreTeams.Margin = new Padding(0, 9, 0, 0);
            _lblScoreTeams.Tag = "title";
            scoreFlow.Controls.Add(_picFlagLocal);
            scoreFlow.Controls.Add(_lblScoreTeams);
            scoreFlow.Controls.Add(_picFlagVisitante);

            var venueFlow = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 440, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(0, 10, 0, 0), Tag = "card" };
            _lblScoreVenue.Tag = "gold";
            _picFlagSede.Margin = new Padding(6, 3, 0, 0);
            venueFlow.Controls.Add(_lblScoreVenue);
            venueFlow.Controls.Add(_picFlagSede);

            header.Controls.Add(scoreFlow);
            header.Controls.Add(venueFlow);
            header.Controls.Add(FifaTheme.CrearRibbonTricolor(3));

            _flowLocalidades.Tag = "card";

            // Layout principal: Izquierda mapa estadio (66%) | Derecha foto real estadio + selección (34%)
            var mainSplit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 8, 0, 0), Tag = "bg" };
            mainSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 67f));
            mainSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33f));

            _pnlEstadioBoard.Tag = "stadium";

            // Panel lateral derecho: Foto real del estadio + Carrito selección
            var sideScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(10, 0, 0, 0), Tag = "bg" };
            var sideStack = new Panel { Dock = DockStyle.Top, AutoSize = true, Tag = "bg" };

            // Tarjeta Estadio Real
            var cardEstadio = new Panel { Dock = DockStyle.Top, Height = 305, Padding = new Padding(10), Margin = new Padding(0, 0, 0, 10), Tag = "card" };
            var lblTagEst = new Label { Text = "🏟 ESTADIO REAL SEDE FIFA 2026 (clic para ampliar)", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Tag = "gold" };
            _picEstadioReal.Click += (_, _) => AmpliarFotoEstadio();
            _lblEstadioRealNom.Dock = DockStyle.Top;
            _lblEstadioRealNom.Height = 26;
            _lblEstadioRealNom.Padding = new Padding(0, 4, 0, 0);
            _lblEstadioRealNom.Tag = "title";
            _lblEstadioRealMeta.Dock = DockStyle.Top;
            _lblEstadioRealMeta.Height = 46;
            _lblEstadioRealMeta.Tag = "muted";

            cardEstadio.Controls.Add(_lblEstadioRealMeta);
            cardEstadio.Controls.Add(_lblEstadioRealNom);
            cardEstadio.Controls.Add(_picEstadioReal);
            cardEstadio.Controls.Add(lblTagEst);

            // Tarjeta Selección de entradas
            var cardSel = new Panel { Dock = DockStyle.Top, Height = 320, Padding = new Padding(12), Tag = "card" };
            var lblSelTit = new Label { Text = "🛒 TUS ENTRADAS SELECCIONADAS", Dock = DockStyle.Top, Height = 24, Font = new Font("Segoe UI", 10, FontStyle.Bold), Tag = "gold" };
            _lblSelAsientos.Dock = DockStyle.Top;
            _lblSelAsientos.Height = 68;
            _lblSelAsientos.Tag = "muted";
            var lOcNom = new Label { Text = "Nombre del ocupante:", Dock = DockStyle.Top, Height = 18, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Tag = "muted" };
            var lOcCed = new Label { Text = "Cédula del ocupante:", Dock = DockStyle.Top, Height = 18, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Tag = "muted" };
            _lblSubSel.Dock = DockStyle.Top;
            _lblSubSel.Height = 28;
            _lblSubSel.Text = "Subtotal: $0.00";
            _lblSubSel.Tag = "gold";
            var btnAdd = CrearBoton("RESERVAR Y AGREGAR AL CARRITO", "primary", 280, 36);
            btnAdd.Dock = DockStyle.Top;
            btnAdd.Click += (_, _) => AgregarAsientosAlCarrito();
            var btnIrCart = CrearBoton("IR A FACTURACIÓN", "outline", 280, 32);
            btnIrCart.Dock = DockStyle.Top;
            btnIrCart.Click += (_, _) => MostrarVista("carrito");

            cardSel.Controls.Add(btnIrCart);
            cardSel.Controls.Add(btnAdd);
            cardSel.Controls.Add(_lblSubSel);
            cardSel.Controls.Add(_txtOcupanteCed);
            cardSel.Controls.Add(lOcCed);
            cardSel.Controls.Add(_txtOcupanteNom);
            cardSel.Controls.Add(lOcNom);
            cardSel.Controls.Add(_lblSelAsientos);
            cardSel.Controls.Add(lblSelTit);

            var spacer = new Panel { Dock = DockStyle.Top, Height = 10, Tag = "bg" };
            sideStack.Controls.Add(cardSel);
            sideStack.Controls.Add(spacer);
            sideStack.Controls.Add(cardEstadio);
            sideScroll.Controls.Add(sideStack);

            mainSplit.Controls.Add(_pnlEstadioBoard, 0, 0);
            mainSplit.Controls.Add(sideScroll, 1, 0);

            panel.Controls.Add(mainSplit);
            panel.Controls.Add(_flowLocalidades);
            panel.Controls.Add(header);
            return panel;
        }

        private void AmpliarFotoEstadio()
        {
            if (_partidoActualDto == null) return;
            using var dlg = new Form
            {
                Text = $"{_partidoActualDto.EstadioNombre} — {_partidoActualDto.Ciudad} ({_partidoActualDto.PaisCodigo})",
                Size = new Size(820, 560),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = FifaTheme.Surface,
                ForeColor = FifaTheme.Text
            };
            var pic = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Image = FifaVisualHelper.ObtenerEstadioImage(_partidoActualDto.EstadioCodigo) };
            var lbl = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Text = $"{_partidoActualDto.EstadioNombre} • {_partidoActualDto.Ciudad} • Capacidad {FifaVisualHelper.ObtenerCapacidadEstadio(_partidoActualDto.EstadioCodigo)} • {FifaVisualHelper.ObtenerDestacadoEstadio(_partidoActualDto.EstadioCodigo)}"
            };
            dlg.Controls.Add(pic);
            dlg.Controls.Add(lbl);
            dlg.ShowDialog(this);
        }

        private void CargarAsientos(string codigoPartido)
        {
            _asientosSeleccionados.Clear();
            _lblSelAsientos.Text = "Haz clic en los asientos verdes del estadio para seleccionarlos.";
            _lblSubSel.Text = "Subtotal: $0.00";
            _pnlEstadioBoard.SuspendLayout();
            _pnlEstadioBoard.Controls.Clear();
            _flowLocalidades.Controls.Clear();

            var par = _partidosCache.FirstOrDefault(x => x.Codigo == codigoPartido);
            _partidoActualDto = par;

            if (par != null)
            {
                _lblScoreTeams.Text = $"{par.EquipoLocal}  VS  {par.EquipoVisitante}";
                _lblScoreVenue.Text = $"{par.EstadioNombre} ({par.Ciudad}) • {par.FechaHora}";
                FifaVisualHelper.CargarBanderaEnPictureBox(_picFlagLocal, par.EquipoLocal, 160);
                FifaVisualHelper.CargarBanderaEnPictureBox(_picFlagVisitante, par.EquipoVisitante, 160);
                FifaVisualHelper.CargarBanderaSedeEnPictureBox(_picFlagSede, par.PaisCodigo, 40);
                _picEstadioReal.Image = FifaVisualHelper.ObtenerEstadioImage(par.EstadioCodigo);
                _lblEstadioRealNom.Text = par.EstadioNombre;
                _lblEstadioRealMeta.Text = $"{FifaVisualHelper.ObtenerDestacadoEstadio(par.EstadioCodigo)}\nCapacidad FIFA: {FifaVisualHelper.ObtenerCapacidadEstadio(par.EstadioCodigo)} • {par.EstadioCodigo} ({par.PaisCodigo})";
            }

            List<AsientoMapaDto> asientos;
            try { asientos = _ctrl.ListarAsientosPartido(codigoPartido); }
            catch (Exception ex) { MessageBox.Show("Error cargando asientos: " + ex.Message); _pnlEstadioBoard.ResumeLayout(); return; }

            // Chips localidades
            foreach (var grp in asientos.GroupBy(a => new { a.LocalidadCodigo, a.DescripcionLocalidad, a.Precio }).OrderBy(g => g.Key.LocalidadCodigo))
            {
                int libres = grp.Count(x => x.Estado == "LIBRE");
                var chip = new Label
                {
                    Text = $" {grp.Key.DescripcionLocalidad} • ${grp.Key.Precio:F2} • {libres} libres ",
                    AutoSize = true,
                    Padding = new Padding(6, 5, 6, 5),
                    Margin = new Padding(4, 4, 4, 4),
                    BackColor = FifaTheme.SurfaceAlt,
                    ForeColor = FifaTheme.Text,
                    BorderStyle = BorderStyle.FixedSingle,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
                };
                _flowLocalidades.Controls.Add(chip);
            }

            var vipNorte = asientos.Where(a => a.LocalidadCodigo.EndsWith("-1")).ToList();
            var vipSur = asientos.Where(a => a.LocalidadCodigo.EndsWith("-2")).ToList();
            var tribuna = asientos.Where(a => a.LocalidadCodigo.EndsWith("-3")).ToList();
            var genNorte = asientos.Where(a => a.LocalidadCodigo.EndsWith("-4")).ToList();
            var genSur = asientos.Where(a => a.LocalidadCodigo.EndsWith("-5")).ToList();

            int y = 6;
            // Leyenda
            var legend = new Label
            {
                Text = "🟩 Libre (Click elegir)   🟨 Seleccionado   🟧 Reservado (Inspeccionar)   🟥 Comprado (Ver Factura/Ocupante)",
                Location = new Point(10, y), Width = 790, Height = 24,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = FifaTheme.Text, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold)
            };
            _pnlEstadioBoard.Controls.Add(legend);
            y += 30;

            y = DibujarZonaAsientos("GENERAL CABECERA NORTE ($100.00)", genNorte, 10, y, 790, 14);

            // Centro: Palco VIP Norte | Cancha FIFA 2026 | Palco VIP Sur
            int hMid = 192;
            DibujarZonaAsientos("PALCO VIP NORTE ($450)", vipNorte, 10, y, 128, 2, hMid);

            var cancha = new Panel { Location = new Point(146, y), Size = new Size(518, hMid), BackColor = Color.FromArgb(18, 118, 56), BorderStyle = BorderStyle.FixedSingle };
            cancha.Paint += (_, e) =>
            {
                using var pen = new Pen(Color.FromArgb(210, 255, 255, 255), 2);
                int w = cancha.Width, h = cancha.Height;
                e.Graphics.DrawRectangle(pen, 10, 10, w - 20, h - 20);
                e.Graphics.DrawLine(pen, w / 2, 10, w / 2, h - 10);
                e.Graphics.DrawEllipse(pen, w / 2 - 34, h / 2 - 34, 68, 68);
                e.Graphics.DrawRectangle(pen, 10, h / 2 - 44, 52, 88);
                e.Graphics.DrawRectangle(pen, w - 62, h / 2 - 44, 52, 88);
                using var f1 = new Font("Segoe UI", 13, FontStyle.Bold);
                using var f2 = new Font("Segoe UI", 9, FontStyle.Bold);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                e.Graphics.DrawString("FIFA 2026", f1, Brushes.White, new RectangleF(0, h / 2 - 22, w, 24), sf);
                e.Graphics.DrawString("#WeAre26", f2, Brushes.White, new RectangleF(0, h / 2 + 2, w, 20), sf);
            };
            _pnlEstadioBoard.Controls.Add(cancha);

            DibujarZonaAsientos("PALCO VIP SUR ($450)", vipSur, 672, y, 128, 2, hMid);
            y += hMid + 10;

            y = DibujarZonaAsientos("TRIBUNA LATERAL ($250.00)", tribuna, 10, y, 790, 14);
            DibujarZonaAsientos("GENERAL CABECERA SUR ($100.00)", genSur, 10, y, 790, 14);

            _pnlEstadioBoard.ResumeLayout();
        }

        private int DibujarZonaAsientos(string titulo, List<AsientoMapaDto> lista, int x, int y, int width, int cols, int fixedHeight = 0)
        {
            int rows = Math.Max(1, (int)Math.Ceiling(lista.Count / (double)cols));
            int btnH = 22;
            int gap = 3;
            int h = fixedHeight > 0 ? fixedHeight : 28 + rows * (btnH + gap) + 10;

            var box = new Panel { Location = new Point(x, y), Size = new Size(width, h), BackColor = FifaTheme.ZoneBg, BorderStyle = BorderStyle.FixedSingle };
            var lbl = new Label
            {
                Text = titulo,
                Location = new Point(2, 4),
                Width = width - 6,
                Height = 18,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = FifaTheme.Gold,
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold)
            };
            box.Controls.Add(lbl);

            int innerW = width - 16;
            int btnW = Math.Max(34, (innerW - (cols - 1) * gap) / cols);
            int idx = 0;
            foreach (var a in lista)
            {
                int r = idx / cols;
                int c = idx % cols;
                var btn = new Button
                {
                    Text = $"{a.Fila}{a.Numero}",
                    Location = new Point(8 + c * (btnW + gap), 24 + r * (btnH + gap)),
                    Size = new Size(btnW, btnH),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 7f, FontStyle.Bold),
                    BackColor = a.Estado == "LIBRE" ? FifaTheme.WcGreen : a.Estado == "RESERVADO" ? Color.FromArgb(217, 119, 6) : FifaTheme.WcRed,
                    ForeColor = Color.White,
                    Cursor = Cursors.Hand,
                    Tag = a
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.Click += (_, _) => ClickAsiento(btn, a);
                box.Controls.Add(btn);
                idx++;
            }

            _pnlEstadioBoard.Controls.Add(box);
            return y + h + 8;
        }

        private void ClickAsiento(Button btn, AsientoMapaDto a)
        {
            if (a.Estado != "LIBRE")
            {
                var det = _ctrl.ObtenerDetalleOcupanteAsiento(a.Codigo);
                MessageBox.Show(
                    $"Asiento: {det.AsientoCodigo}\nEstado: {det.Estado}\nPartido: {det.Partido}\nLocalidad: {det.Localidad} (${det.PrecioUnitario:F2})\n\n# Factura: {det.FacturaNumero}\nFecha compra: {det.FechaCompra}\nCliente comprador: {det.ClienteComprador} ({det.CedulaComprador})\nQuién está sentado: {det.NombreOcupante} ({det.CedulaOcupante})",
                    "Detalle de Localidad — Mashup Estadio", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_asientosSeleccionados.Any(x => x.Codigo == a.Codigo))
            {
                _asientosSeleccionados.RemoveAll(x => x.Codigo == a.Codigo);
                btn.BackColor = FifaTheme.WcGreen;
                btn.ForeColor = Color.White;
            }
            else
            {
                _asientosSeleccionados.Add(a);
                btn.BackColor = Color.FromArgb(245, 197, 24);
                btn.ForeColor = Color.FromArgb(11, 18, 33);
            }

            _lblSelAsientos.Text = _asientosSeleccionados.Count == 0
                ? "Haz clic en los asientos verdes del estadio para seleccionarlos."
                : string.Join("\n", _asientosSeleccionados.Select(x => $"• {x.Codigo} ({x.DescripcionLocalidad}) — ${x.Precio:F2}"));
            _lblSubSel.Text = $"Subtotal: ${_asientosSeleccionados.Sum(x => x.Precio):F2}";
        }

        private void AgregarAsientosAlCarrito()
        {
            if (_asientosSeleccionados.Count == 0) { MessageBox.Show("Seleccione al menos un asiento libre."); return; }
            var res = _ctrl.ReservarAsientos(_partidoActual, _asientosSeleccionados.Select(x => x.Codigo).ToArray(), _ctrl.SesionActual!.Cedula);
            if (!res.Exito) { MessageBox.Show(res.Mensaje); return; }

            foreach (var a in _asientosSeleccionados)
            {
                if (!_ctrl.Carrito.Any(c => c.AsientoCodigo == a.Codigo))
                {
                    _ctrl.Carrito.Add(new ItemCompraDto
                    {
                        PartidoCodigo = _partidoActual,
                        LocalidadCodigo = a.LocalidadCodigo,
                        AsientoCodigo = a.Codigo,
                        PrecioUnitario = a.Precio,
                        NombreOcupante = string.IsNullOrWhiteSpace(_txtOcupanteNom.Text) ? _ctrl.SesionActual!.NombreCompleto : _txtOcupanteNom.Text.Trim(),
                        CedulaOcupante = string.IsNullOrWhiteSpace(_txtOcupanteCed.Text) ? _ctrl.SesionActual!.Cedula : _txtOcupanteCed.Text.Trim()
                    });
                }
            }
            RefrescarCarrito();
            CargarAsientos(_partidoActual);
            MostrarVista("carrito");
        }

        // ==================== 4. CARRITO & FACTURACIÓN ====================
        private Control CrearVistaCarrito()
        {
            var panel = new Panel { Tag = "bg" };
            var hero = CrearHeroBanner("FACTURACIÓN Y CARRITO", "COMPRA MULTI-PARTIDO • EFECTIVO (-12%) • CRÉDITO DIRECTO (16.5%) • PAGO QR");

            var topBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 82, Padding = new Padding(10, 8, 10, 6), Tag = "card" };
            _cmbMetodoPago.Items.AddRange(new object[] { "EFECTIVO", "CREDITO", "QR" });
            _cmbMetodoPago.SelectedIndex = 0;
            _cmbMetodoPago.SelectedIndexChanged += (_, _) => RefrescarCarrito();

            var btnBuscarCli = CrearBoton("Buscar", "outline", 75, 28);
            btnBuscarCli.Click += (_, _) =>
            {
                try
                {
                    var cli = _ctrl.ListarClientes().FirstOrDefault(c => c.Cedula == _txtCedulaComprador.Text.Trim());
                    _lblClienteComprador.Text = cli != null ? $"Cliente: {cli.Nombre} {cli.Apellido} ({cli.Cedula})" : "Cliente no encontrado en TicketPremium.";
                    _lblClienteComprador.ForeColor = cli != null ? FifaTheme.OkText : FifaTheme.ErrText;
                }
                catch { }
            };
            var btnEval = CrearBoton("Evaluar 4 Reglas Crédito", "outline", 175, 30);
            btnEval.Click += (_, _) => EvaluarCreditoUI();
            var btnCamQrCart = CrearBoton("📷 ESCANEAR QR", "outline", 130, 30); btnCamQrCart.AutoSize = true; btnCamQrCart.Padding = new Padding(8, 0, 8, 0);
            btnCamQrCart.Click += (_, _) =>
            {
                using var dlg = new EscanearQrCamaraDialog();
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.CodigoDetectado))
                {
                    _codigoQrCarrito = dlg.CodigoDetectado;
                    _cmbMetodoPago.SelectedItem = "QR";
                    _lblEvalCredito.ForeColor = FifaTheme.OkText;
                    _lblEvalCredito.Text = $"✅ QR escaneado con cámara: {_codigoQrCarrito}\nPresione PAGAR AHORA para debitar de su cuenta bancaria.";
                }
            };
            var btnGenQrCart = CrearBoton("Generar QR", "outline", 108, 30);
            btnGenQrCart.Click += (_, _) => GenerarQrCarritoUI();
            var btnPagar = CrearBoton("PAGAR AHORA", "primary", 140, 32);
            btnPagar.Click += (_, _) => PagarCarritoUI();
            var btnVaciar = CrearBoton("Vaciar", "danger", 82, 30);
            btnVaciar.Click += (_, _) =>
            {
                if (_ctrl.Carrito.Count > 0) _ctrl.LiberarAsientos(_ctrl.Carrito.Select(x => x.AsientoCodigo).ToArray());
                _ctrl.Carrito.Clear();
                _codigoQrCarrito = "";
                RefrescarCarrito();
            };

            _cmbDivRapida.Items.AddRange(new object[] { "EUR", "MXN", "CAD", "GBP" });
            _cmbDivRapida.SelectedIndex = 0;
            var btnDivR = CrearBoton("Convertir", "outline", 88, 28);
            btnDivR.Click += (_, _) =>
            {
                var r = _ctrl.ConvertirDivisa("USD", _cmbDivRapida.Text, CalcularTotalCarrito());
                _lblDivRapida.Text = r.Exito ? $"≈ {r.MontoConvertido:F2} {r.Destino} (Tasa {r.Tasa})" : r.Mensaje;
            };

            _lblClienteComprador.Tag = "ok";
            _lblResumenTotales.Tag = "gold";
            _lblDivRapida.Tag = "title";

            topBar.Controls.AddRange(new Control[]
            {
                new Label { Text = "Cédula:", AutoSize = true, Margin = new Padding(4, 7, 2, 0), Tag = "muted" },
                _txtCedulaComprador, btnBuscarCli, _lblClienteComprador,
                new Label { Text = "Método:", AutoSize = true, Margin = new Padding(10, 7, 2, 0), Tag = "muted" },
                _cmbMetodoPago,
                new Label { Text = "Plazo:", AutoSize = true, Margin = new Padding(6, 7, 2, 0), Tag = "muted" },
                _numPlazo, btnEval, btnGenQrCart, btnCamQrCart, btnPagar, btnVaciar,
                _lblResumenTotales, _cmbDivRapida, btnDivR, _lblDivRapida
            });

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 215, Tag = "bg" };
            split.Panel1.Controls.Add(_dgvCarrito);

            var bottomPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0), Tag = "bg" };
            var infoBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 128, Padding = new Padding(8), Tag = "card" };
            _lblEvalCredito.Tag = "title";
            infoBar.Controls.Add(_picQrCarrito);
            infoBar.Controls.Add(_lblEvalCredito);
            bottomPanel.Controls.Add(_dgvAmortizacion);
            bottomPanel.Controls.Add(infoBar);
            split.Panel2.Controls.Add(bottomPanel);

            panel.Controls.Add(split);
            panel.Controls.Add(topBar);
            panel.Controls.Add(hero);
            return panel;
        }

        private decimal CalcularTotalCarrito()
        {
            decimal sub = _ctrl.Carrito.Sum(x => x.PrecioUnitario);
            string met = _cmbMetodoPago.SelectedItem?.ToString() ?? "EFECTIVO";
            decimal desc = met == "EFECTIVO" ? Math.Round(sub * 0.12m, 2) : 0m;
            decimal iva = Math.Round((sub - desc) * 0.15m, 2);
            return sub - desc + iva;
        }

        private void RefrescarCarrito()
        {
            _btnNavCarrito.Text = $"Carrito ({_ctrl.Carrito.Count})";
            _dgvCarrito.DataSource = null;
            _dgvCarrito.DataSource = _ctrl.Carrito.ToList();
            decimal sub = _ctrl.Carrito.Sum(x => x.PrecioUnitario);
            string met = _cmbMetodoPago.SelectedItem?.ToString() ?? "EFECTIVO";
            decimal desc = met == "EFECTIVO" ? Math.Round(sub * 0.12m, 2) : 0m;
            decimal iva = Math.Round((sub - desc) * 0.15m, 2);
            decimal tot = sub - desc + iva;
            _lblResumenTotales.Text = $"   Subtotal: ${sub:F2} | Dcto: -${desc:F2} | IVA 15%: ${iva:F2} | TOTAL: ${tot:F2}";
        }

        private void EvaluarCreditoUI()
        {
            string ced = _txtCedulaComprador.Text.Trim();
            var eval = _ctrl.EvaluarCreditoDirecto(ced);
            _lblEvalCredito.ForeColor = eval.EsSujetoCredito ? FifaTheme.OkText : FifaTheme.ErrText;
            _lblEvalCredito.Text = $"{eval.Mensaje}\n{eval.DetalleReglas}\nProm. Depósitos: ${eval.PromedioDepositos3M:F2} | Prom. Retiros: ${eval.PromedioRetiros3M:F2} | Cupo Máx (30%*6): ${eval.MontoMaximoAprobado:F2}";
            decimal sub = _ctrl.Carrito.Sum(x => x.PrecioUnitario);
            decimal tot = Math.Round((sub > 0 ? sub : 450m) * 1.15m, 2);
            _dgvAmortizacion.DataSource = _ctrl.SimularTablaAmortizacion(tot, (int)_numPlazo.Value);
        }

        private void GenerarQrCarritoUI()
        {
            try { _ctrl.SincronizarCarritoDesdeServidor(); RefrescarCarrito(); } catch { }
            decimal tot = CalcularTotalCarrito();
            if (tot <= 0 || _ctrl.Carrito.Count == 0) { MessageBox.Show("Agregue asientos al carrito primero."); return; }
            _cmbMetodoPago.SelectedItem = "QR";
            tot = CalcularTotalCarrito();
            string conceptoCarrito = "CARRITO|" + string.Join(",", _ctrl.Carrito.Select(x => x.AsientoCodigo));
            var qr = _ctrl.GenerarCodigoQRPago(_txtCedulaComprador.Text.Trim(), "TicketPremium FIFA 2026", conceptoCarrito, tot, null);
            if (!qr.Exito) { MessageBox.Show(qr.Mensaje); return; }
            _codigoQrCarrito = qr.CodigoQR;
            if (!string.IsNullOrEmpty(qr.ImagenQRBase64))
                _picQrCarrito.Image = Image.FromStream(new MemoryStream(Convert.FromBase64String(qr.ImagenQRBase64)));
            _lblEvalCredito.ForeColor = FifaTheme.OkText;
            _lblEvalCredito.Text = $"Código QR listo: {qr.CodigoQR}\nMonto: ${qr.Monto:F2} — Escanea este QR con tu celular (APK) para facturar automáticamente o presiona PAGAR AHORA.";
            _qrPollTimer.Start();
        }

        private void VerificarPagoQrRemoto()
        {
            if (string.IsNullOrWhiteSpace(_codigoQrCarrito)) { _qrPollTimer.Stop(); return; }
            try
            {
                var st = _ctrl.ConsultarEstadoQR(_codigoQrCarrito);
                if (st.Exito && st.Estado == "COMPLETADO")
                {
                    _qrPollTimer.Stop();
                    string fac = st.FacturaNumero;
                    _ctrl.Carrito.Clear();
                    _codigoQrCarrito = "";
                    RefrescarCarrito();
                    CargarPartidos();
                    CargarComprasYCreditos();
                    _lblEvalCredito.ForeColor = FifaTheme.OkText;
                    _lblEvalCredito.Text = $"✅ ¡PAGO QR CONFIRMADO! Factura #{fac} emitida y pagada.";
                    MessageBox.Show($"¡Pago QR confirmado desde cámara!\nFactura #{fac} generada correctamente.", "Pago QR Completado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch { }
        }

        private void PagarCarritoUI()
        {
            if (_ctrl.Carrito.Count == 0) { MessageBox.Show("Carrito vacío."); return; }
            string met = _cmbMetodoPago.SelectedItem?.ToString() ?? "EFECTIVO";
            var res = _ctrl.ProcesarCompra(_txtCedulaComprador.Text.Trim(), met, (int)_numPlazo.Value, met == "QR" ? _codigoQrCarrito : "");
            if (!res.Exito) { MessageBox.Show(res.Mensaje, "Compra no procesada", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            _ctrl.Carrito.Clear();
            _codigoQrCarrito = "";
            RefrescarCarrito();
            if (res.TablaAmortizacion.Count > 0) _dgvAmortizacion.DataSource = res.TablaAmortizacion;
            if (!string.IsNullOrEmpty(res.ImagenQRBase64))
                _picQrCarrito.Image = Image.FromStream(new MemoryStream(Convert.FromBase64String(res.ImagenQRBase64)));

            CargarPartidos();
            CargarComprasYCreditos();
            MessageBox.Show($"Factura #{res.NumeroFactura} generada.\nTotal: ${res.Total:F2} ({res.MetodoPago})", "Compra Confirmada", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ==================== 5. MIS COMPRAS Y CRÉDITOS ====================
        private Control CrearVistaCompras()
        {
            var panel = new Panel { Tag = "bg" };
            var hero = CrearHeroBanner("MIS COMPRAS Y CRÉDITOS", "HISTORIAL DE BOLETOS, OCUPANTES, CUENTA BANCARIA Y TABLAS DE AMORTIZACIÓN");

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(10, 8, 10, 6), Tag = "card" };
            var btnRef = CrearBoton("Actualizar", "primary", 110, 30);
            btnRef.Click += (_, _) => CargarComprasYCreditos();
            _lblSaldoBanco.Margin = new Padding(14, 6, 0, 0);
            _lblSaldoBanco.Tag = "ok";
            bar.Controls.Add(btnRef);
            bar.Controls.Add(_lblSaldoBanco);

            var splitMain = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 240, Tag = "bg" };
            splitMain.Panel1.Controls.Add(_dgvCompras);

            var splitCred = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 460, Tag = "bg" };
            _dgvCreditos.SelectionChanged += (_, _) =>
            {
                if (_dgvCreditos.CurrentRow?.DataBoundItem is CreditoBancoDto cr)
                    _dgvAmortCompra.DataSource = cr.TablaAmortizacion;
            };
            splitCred.Panel1.Controls.Add(_dgvCreditos);
            splitCred.Panel2.Controls.Add(_dgvAmortCompra);
            splitMain.Panel2.Controls.Add(splitCred);

            panel.Controls.Add(splitMain);
            panel.Controls.Add(bar);
            panel.Controls.Add(hero);
            return panel;
        }

        private void CargarComprasYCreditos()
        {
            try
            {
                string ced = _ctrl.SesionActual!.Cedula;
                _dgvCompras.DataSource = _ctrl.ListarComprasCliente(ced);
                var cta = _ctrl.ConsultarCuentaBancoCliente(ced);
                _lblSaldoBanco.Text = cta.Encontrada
                    ? $"CORE BANCARIO • Cuenta {cta.NumeroCuenta} ({cta.TipoCuenta}) | Estado: {cta.EstadoCliente} | Saldo: ${cta.Saldo:F2}"
                    : "Sin cuenta bancaria vinculada";
                _creditosCache = _ctrl.ConsultarCreditosCliente(ced);
                _dgvCreditos.DataSource = _creditosCache;
                if (_creditosCache.Count > 0) _dgvAmortCompra.DataSource = _creditosCache[0].TablaAmortizacion;
            }
            catch { }
        }

        // ==================== 6. MASHUP DIVISAS ====================
        private Control CrearVistaDivisas()
        {
            var panel = new Panel { Tag = "bg" };
            var hero = CrearHeroBanner("CONVERSIÓN DE DIVISAS EN VIVO", "MASHUP REST EXTERNO • FRANKFURTER API V2 + CACHÉ DE 5 MINUTOS");

            var grid = new TableLayoutPanel { Dock = DockStyle.Top, Height = 260, ColumnCount = 2, Padding = new Padding(0, 10, 0, 0), Tag = "bg" };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));

            var left = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(18), Tag = "card" };
            _cmbOrigenDiv.Items.AddRange(new object[] { "USD", "EUR", "MXN", "CAD", "GBP", "CHF", "BRL", "JPY" });
            _cmbDestinoDiv.Items.AddRange(new object[] { "EUR", "USD", "MXN", "CAD", "GBP", "CHF", "BRL", "JPY" });
            _cmbOrigenDiv.SelectedIndex = 0;
            _cmbDestinoDiv.SelectedIndex = 0;
            var flow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 70, Tag = "card" };
            flow.Controls.AddRange(new Control[]
            {
                new Label { Text = "Origen:", AutoSize = true, Margin = new Padding(0, 7, 4, 0), Tag = "muted" }, _cmbOrigenDiv,
                new Label { Text = "Destino:", AutoSize = true, Margin = new Padding(10, 7, 4, 0), Tag = "muted" }, _cmbDestinoDiv,
                new Label { Text = "Monto:", AutoSize = true, Margin = new Padding(10, 7, 4, 0), Tag = "muted" }, _txtMontoDiv
            });
            var btnConv = CrearBoton("CONVERTIR DIVISA", "primary", 220, 38);
            btnConv.Dock = DockStyle.Top;
            btnConv.Click += (_, _) =>
            {
                decimal.TryParse(_txtMontoDiv.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal m);
                var r = _ctrl.ConvertirDivisa(_cmbOrigenDiv.Text, _cmbDestinoDiv.Text, m <= 0 ? 100 : m);
                _lblResultadoDiv.Text = r.Exito ? $"{r.MontoConvertido:F2} {r.Destino}" : r.Mensaje;
                _lblMetaDiv.Text = r.Exito ? $"{r.MontoOriginal:F2} {r.Origen} • Tasa: 1 {r.Origen} = {r.Tasa} {r.Destino}\nFecha: {r.Fecha} • Fuente: {r.Fuente}" : "";
            };
            left.Controls.Add(btnConv);
            left.Controls.Add(flow);

            var right = new Panel { Dock = DockStyle.Fill, Margin = new Padding(10, 0, 0, 0), Padding = new Padding(20), Tag = "card" };
            var lTit = new Label { Text = "Resultado de Conversión", Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI", 12, FontStyle.Bold), Tag = "gold" };
            _lblResultadoDiv.Dock = DockStyle.Top;
            _lblResultadoDiv.Height = 52;
            _lblResultadoDiv.Text = "Presione CONVERTIR DIVISA";
            _lblResultadoDiv.Tag = "gold";
            _lblMetaDiv.Dock = DockStyle.Top;
            _lblMetaDiv.Height = 54;
            _lblMetaDiv.Text = "Referencia FIFA 2026: Palco VIP ($450 USD) • Tribuna ($250 USD) • General ($100 USD)";
            _lblMetaDiv.Tag = "muted";
            right.Controls.Add(_lblMetaDiv);
            right.Controls.Add(_lblResultadoDiv);
            right.Controls.Add(lTit);

            grid.Controls.Add(left, 0, 0);
            grid.Controls.Add(right, 1, 0);

            panel.Controls.Add(grid);
            panel.Controls.Add(hero);
            return panel;
        }

        // ==================== 7. MASHUP MAPA 16 ESTADIOS + FOTOS REALES + OSRM ====================
        private Control CrearVistaMapa()
        {
            var panel = new Panel { Tag = "bg" };
            var hero = CrearHeroBanner("MAPA DE ESTADIOS SEDE FIFA 2026", "16 ESTADIOS REALES • RUTAS OSRM • DISTANCIA Y TIEMPO ESTIMADO");

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(10, 8, 10, 6), Tag = "card" };
            var bNyc = CrearBoton("Origen NYC", "outline", 96, 30); bNyc.AutoSize = true; bNyc.Padding = new Padding(8, 0, 8, 0); bNyc.Click += (_, _) => FijarOrigenMapa(40.7580, -73.9855, "Times Square NYC");
            var bCdmx = CrearBoton("Origen CDMX", "outline", 104, 30); bCdmx.AutoSize = true; bCdmx.Padding = new Padding(8, 0, 8, 0); bCdmx.Click += (_, _) => FijarOrigenMapa(19.4326, -99.1332, "Zócalo CDMX");
            var bTor = CrearBoton("Origen Toronto", "outline", 115, 30); bTor.AutoSize = true; bTor.Padding = new Padding(8, 0, 8, 0); bTor.Click += (_, _) => FijarOrigenMapa(43.6532, -79.3832, "Downtown Toronto");
            var bOsrm = CrearBoton("CALCULAR RUTAS OSRM", "primary", 190, 30); bOsrm.AutoSize = true; bOsrm.Padding = new Padding(10, 0, 10, 0); bOsrm.Click += async (_, _) => await CalcularOsrmAsync();
            var bWeb = CrearBoton("Abrir Mapa Leaflet Web", "green", 190, 30); bWeb.AutoSize = true; bWeb.Padding = new Padding(10, 0, 10, 0);
            bWeb.Click += (_, _) => Process.Start(new ProcessStartInfo("http://localhost:5231/Mashups/Mapa") { UseShellExecute = true });
            _lblOrigenMapa.Margin = new Padding(10, 7, 0, 0);
            _lblOrigenMapa.Text = "Origen: Times Square NYC";
            _lblOrigenMapa.Tag = "ok";
            bar.Controls.AddRange(new Control[] { bNyc, bCdmx, bTor, bOsrm, bWeb, _lblOrigenMapa });

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(0, 8, 0, 0), Tag = "bg" };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));

            _dgvEstadiosMapa.SelectionChanged += (_, _) => ActualizarPreviewEstadioMapa();

            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(10, 0, 0, 0), Tag = "card" };
            _lblInfoEstadioMapa.Dock = DockStyle.Top;
            _lblInfoEstadioMapa.Height = 64;
            _lblInfoEstadioMapa.Tag = "title";
            _lblRutaOsrm.Dock = DockStyle.Top;
            _lblRutaOsrm.Height = 46;
            _lblRutaOsrm.Tag = "ok";
            right.Controls.Add(_lstPasosOsrm);
            right.Controls.Add(_lblRutaOsrm);
            right.Controls.Add(_lblInfoEstadioMapa);
            right.Controls.Add(_picEstadioMapa);

            var mapaPanel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
            mapaPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 65));
            mapaPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 35));
            mapaPanel.Controls.Add(_webMapa, 0, 0);
            mapaPanel.Controls.Add(_dgvEstadiosMapa, 0, 1);
            split.Controls.Add(mapaPanel, 0, 0);
            split.Controls.Add(right, 1, 0);

            panel.Controls.Add(split);
            panel.Controls.Add(bar);
            panel.Controls.Add(hero);
            return panel;
        }

        private async Task InicializarMapaWebViewAsync()
        {
            if (_webMapaInicializado) return;
            try
            {
                await _webMapa.EnsureCoreWebView2Async();
                _webMapaInicializado = true;
                RenderizarMapaLeafletEnWebView();
            }
            catch (Exception ex)
            {
                _lblRutaOsrm.Text = "WebView2 no disponible: " + ex.Message;
            }
        }

        private void RenderizarMapaLeafletEnWebView()
        {
            if (!_webMapaInicializado) return;
            string jsonEst = JsonSerializer.Serialize(_estadiosMapaCache);
            string html = $@"<!DOCTYPE html>
<html lang='es'>
<head>
<meta charset='utf-8'/>
<link rel='stylesheet' href='https://unpkg.com/leaflet@1.9.4/dist/leaflet.css'/>
<script src='https://unpkg.com/leaflet@1.9.4/dist/leaflet.js'></script>
<style>html,body,#map{{margin:0;padding:0;width:100%;height:100%;background:#070d19;font-family:'Segoe UI',sans-serif;}}</style>
</head>
<body>
<div id='map'></div>
<script>
const estadios = {jsonEst};
let origen = {{ lat: 40.7580, lon: -73.9855, nom: 'Times Square NYC' }};
const map = L.map('map').setView([36.5, -95.0], 4);
L.tileLayer('https://{{s}}.tile.openstreetmap.org/{{z}}/{{x}}/{{y}}.png', {{ attribution: '© OpenStreetMap' }}).addTo(map);
let mOrig = L.marker([origen.lat, origen.lon]).addTo(map).bindPopup('Origen: ' + origen.nom);
let rutaLayers = [];
estadios.forEach(e => {{
    const m = L.circleMarker([e.Latitud, e.Longitud], {{ radius: 8, color: '#d9b24c', fillColor: '#22c55e', fillOpacity: 0.92 }}).addTo(map);
    m.bindPopup(`<b>${{e.Nombre}}</b><br/>${{e.Ciudad}} (${{e.PaisNombre}})<br/>Capacidad: ${{e.CapacidadTotal.toLocaleString()}}<br/><small>${{e.ProximoPartido}}</small>`);
}});
map.on('click', ev => setOrigen(ev.latlng.lat, ev.latlng.lng, 'Punto en mapa'));
window.setOrigen = function(lat, lon, nom) {{
    origen = {{ lat, lon, nom }};
    mOrig.setLatLng([lat, lon]).setPopupContent('Origen: ' + nom).openPopup();
}};
window.enfocarEstadio = function(cod) {{
    const e = estadios.find(x => x.Codigo === cod);
    if (e) map.setView([e.Latitud, e.Longitud], 7);
}};
window.dibujarRuta = async function(latDest, lonDest) {{
    rutaLayers.forEach(l => map.removeLayer(l));
    rutaLayers = [];
    const urls = [
        `https://router.project-osrm.org/route/v1/driving/${{origen.lon}},${{origen.lat}};${{lonDest}},${{latDest}}?alternatives=true&overview=full&geometries=geojson`,
        `https://routing.openstreetmap.de/routed-car/route/v1/driving/${{origen.lon}},${{origen.lat}};${{lonDest}},${{latDest}}?alternatives=true&overview=full&geometries=geojson`
    ];
    for (const u of urls) {{
        try {{
            const r = await fetch(u);
            if (!r.ok) continue;
            const d = await r.json();
            if (d.routes && d.routes.length > 0) {{
                d.routes.forEach((rt, idx) => {{
                    const col = idx === 0 ? '#22c55e' : '#38bdf8';
                    rutaLayers.push(L.geoJSON(rt.geometry, {{ style: {{ color: col, weight: idx === 0 ? 5 : 3, opacity: 0.9 }} }}).addTo(map));
                }});
                map.fitBounds(L.latLngBounds([[origen.lat, origen.lon], [latDest, lonDest]]), {{ padding: [30, 30] }});
                return;
            }}
        }} catch {{ }}
    }}
    rutaLayers.push(L.polyline([[origen.lat, origen.lon], [latDest, lonDest]], {{ color: '#d9b24c', dashArray: '6' }}).addTo(map));
    map.fitBounds(L.latLngBounds([[origen.lat, origen.lon], [latDest, lonDest]]), {{ padding: [30, 30] }});
}};
</script>
</body>
</html>";
            _webMapa.NavigateToString(html);
        }

        private void FijarOrigenMapa(double lat, double lon, string nom)
        {
            _origenMapa = (lat, lon, nom);
            if (_webMapaInicializado)
                _ = _webMapa.ExecuteScriptAsync(string.Format(CultureInfo.InvariantCulture, "if(window.setOrigen)setOrigen({0},{1},'{2}');", lat, lon, nom.Replace("'", "")));
            _lblOrigenMapa.Text = $"Origen: {nom} ({lat:F4}, {lon:F4})";
        }

        private void CargarEstadiosMapa()
        {
            try
            {
                _estadiosMapaCache = _ctrl.ListarEstadiosMapa();
                _dgvEstadiosMapa.DataSource = _estadiosMapaCache;
                ActualizarPreviewEstadioMapa();
            }
            catch { }
        }

        private void ActualizarPreviewEstadioMapa()
        {
            if (_dgvEstadiosMapa.CurrentRow?.DataBoundItem is not EstadioMapaDto e) return;
            if (_webMapaInicializado) _ = _webMapa.ExecuteScriptAsync($"window.enfocarEstadio?.({System.Text.Json.JsonSerializer.Serialize(e.Codigo)})");
            _picEstadioMapa.Image = FifaVisualHelper.ObtenerEstadioImage(e.Codigo);
            _lblInfoEstadioMapa.Text = $"{e.Nombre} — {e.Ciudad} ({e.PaisNombre})\nCapacidad: {e.CapacidadTotal:N0} | Próximo: {e.ProximoPartido}";
        }

        private static double DistanciaHaversineKm(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371.0;
            double dLat = (lat2 - lat1) * Math.PI / 180.0;
            double dLon = (lon2 - lon1) * Math.PI / 180.0;
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }

        private async Task CalcularOsrmAsync()
        {
            if (_dgvEstadiosMapa.CurrentRow?.DataBoundItem is not EstadioMapaDto e) { MessageBox.Show("Seleccione un estadio."); return; }
            if (_webMapaInicializado)
                _ = _webMapa.ExecuteScriptAsync(string.Format(CultureInfo.InvariantCulture, "if(window.dibujarRuta)dibujarRuta({0},{1});", e.Latitud, e.Longitud));
            _lblRutaOsrm.Text = "Consultando OSRM...";
            _lstPasosOsrm.Items.Clear();

            string[] endpoints =
            {
                string.Format(CultureInfo.InvariantCulture, "https://router.project-osrm.org/route/v1/driving/{0},{1};{2},{3}?alternatives=true&overview=false&steps=true", _origenMapa.lon, _origenMapa.lat, e.Longitud, e.Latitud),
                string.Format(CultureInfo.InvariantCulture, "https://routing.openstreetmap.de/routed-car/route/v1/driving/{0},{1};{2},{3}?alternatives=true&overview=false&steps=true", _origenMapa.lon, _origenMapa.lat, e.Longitud, e.Latitud)
            };

            string? json = null;
            string ultimoError = "";
            using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) })
            {
                http.DefaultRequestHeaders.UserAgent.ParseAdd("TicketPremiumFIFA2026/1.0 (https://espe.edu.ec)");
                http.DefaultRequestHeaders.Accept.ParseAdd("application/json");
                foreach (var url in endpoints)
                {
                    try
                    {
                        using var resp = await http.GetAsync(url);
                        if (resp.IsSuccessStatusCode)
                        {
                            json = await resp.Content.ReadAsStringAsync();
                            break;
                        }
                        ultimoError = $"HTTP {(int)resp.StatusCode}";
                    }
                    catch (Exception ex) { ultimoError = ex.Message; }
                }
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                double distAerea = DistanciaHaversineKm(_origenMapa.lat, _origenMapa.lon, e.Latitud, e.Longitud);
                _lblRutaOsrm.Text = $"Ruta directa {_origenMapa.nom} → {e.Nombre}\nDistancia geodésica: {distAerea:F1} km (OSRM: {ultimoError})";
                return;
            }

            try
            {
                using var doc = JsonDocument.Parse(json);
                var routes = doc.RootElement.GetProperty("routes");
                if (routes.GetArrayLength() == 0)
                {
                    double distAerea = DistanciaHaversineKm(_origenMapa.lat, _origenMapa.lon, e.Latitud, e.Longitud);
                    _lblRutaOsrm.Text = $"Sin conexión vial directa OSRM ({distAerea:F1} km en línea recta).";
                    return;
                }
                for (int rIdx = 0; rIdx < routes.GetArrayLength(); rIdx++)
                {
                    var rtItem = routes[rIdx];
                    double rKm = rtItem.GetProperty("distance").GetDouble() / 1000.0;
                    double rMin = rtItem.GetProperty("duration").GetDouble() / 60.0;
                    string tag = rIdx == 0 ? "Recomendada" : $"Alternativa {rIdx}";
                    _lstPasosOsrm.Items.Add($"[Ruta {rIdx + 1} - {tag}] {rKm:F1} km ({(rMin >= 60 ? $"{rMin / 60:F1} h" : $"{rMin:F0} min")})");
                }
                _lstPasosOsrm.Items.Add("--------------------------------------------");

                var rt = routes[0];
                double km = rt.GetProperty("distance").GetDouble() / 1000.0;
                double min = rt.GetProperty("duration").GetDouble() / 60.0;
                string durTxt = min >= 60 ? $"{min / 60.0:F1} h" : $"{min:F0} min";
                _lblRutaOsrm.Text = $"Ruta {_origenMapa.nom} → {e.Nombre}\nDistancia: {km:F1} km | Tiempo: {durTxt} ({routes.GetArrayLength()} rutas)";

                foreach (var st in rt.GetProperty("legs")[0].GetProperty("steps").EnumerateArray().Take(30))
                {
                    string tipo = st.GetProperty("maneuver").GetProperty("type").GetString() ?? "";
                    string nom = st.TryGetProperty("name", out var nEl) ? nEl.GetString() ?? "" : "";
                    double d = st.GetProperty("distance").GetDouble() / 1000.0;
                    _lstPasosOsrm.Items.Add($"• {tipo} {nom} ({d:F2} km)");
                }
            }
            catch (Exception ex) { _lblRutaOsrm.Text = "Error procesando ruta: " + ex.Message; }
        }

        // ==================== 8. MASHUP PAGOS QR ====================
        private Control CrearVistaQR()
        {
            var panel = new Panel { Tag = "bg" };
            var hero = CrearHeroBanner("PAGOS CON CÓDIGO QR", "MASHUP QR • GENERACIÓN QRCODER + DÉBITO BANCARIO + HISTORIAL");

            var topSaldo = new Panel { Dock = DockStyle.Top, Height = 38, Padding = new Padding(12, 8, 12, 6), Tag = "card" };
            _lblSaldoQr.Dock = DockStyle.Fill;
            _lblSaldoQr.Tag = "ok";
            topSaldo.Controls.Add(_lblSaldoQr);

            var barQr = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 205, AutoScroll = true, Padding = new Padding(10), Tag = "card" };
            var btnGenQr = CrearBoton("GENERAR QR", "primary", 120, 32);
            var btnGuardarPng = CrearBoton("Guardar PNG", "outline", 110, 32);
            var btnCamQr = CrearBoton("📷 ESCANEAR CON CÁMARA", "primary", 190, 32); btnCamQr.AutoSize = true; btnCamQr.Padding = new Padding(8, 0, 8, 0);
            var btnLeerImg = CrearBoton("🖼 LEER IMAGEN QR", "outline", 145, 32); btnLeerImg.AutoSize = true; btnLeerImg.Padding = new Padding(8, 0, 8, 0);
            var chkAutoConfirm = new CheckBox { Text = "Confirmar pago al escanear", AutoSize = true, Tag = "muted", Checked = false, Margin = new Padding(8, 7, 8, 0) };
            var btnPagarQr = CrearBoton("CONFIRMAR PAGO QR", "green", 160, 32);

            btnGenQr.Click += (_, _) =>
            {
                decimal.TryParse(_txtQrMonto.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal m);
                var qr = _ctrl.GenerarCodigoQRPago(_ctrl.SesionActual!.Cedula, _txtQrComercio.Text.Trim(), _txtQrConcepto.Text.Trim(), m <= 0 ? 100 : m, null);
                _txtQrToken.Text = qr.CodigoQR;
                if (!string.IsNullOrEmpty(qr.ImagenQRBase64))
                    _picQrMashup.Image = Image.FromStream(new MemoryStream(Convert.FromBase64String(qr.ImagenQRBase64)));
                _lblComprobanteQr.Text = qr.Mensaje;
                CargarHistorialQr();
            };
            btnGuardarPng.Click += (_, _) =>
            {
                if (_picQrMashup.Image == null) { MessageBox.Show("Primero genere un código QR."); return; }
                using var sfd = new SaveFileDialog { Filter = "PNG Image|*.png", FileName = "pago_qr_fifa2026.png" };
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    _picQrMashup.Image.Save(sfd.FileName);
                    MessageBox.Show("QR guardado en: " + sfd.FileName);
                }
            };
            btnCamQr.Click += (_, _) =>
            {
                using var dlg = new EscanearQrCamaraDialog();
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.CodigoDetectado))
                {
                    _txtQrToken.Text = dlg.CodigoDetectado;
                    _lblComprobanteQr.ForeColor = FifaTheme.OkText;
                    _lblComprobanteQr.Text = "✅ QR escaneado con cámara: " + dlg.CodigoDetectado;
                    if (chkAutoConfirm.Checked) EjecutarConfirmacionQr();
                }
            };
            btnLeerImg.Click += (_, _) =>
            {
                using var ofd = new OpenFileDialog { Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp", Title = "Seleccionar imagen QR" };
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                string? code = EscanearQrCamaraDialog.DecodificarDesdeArchivo(ofd.FileName);
                if (string.IsNullOrWhiteSpace(code)) { MessageBox.Show("No se detectó un código QR válido en la imagen."); return; }
                _txtQrToken.Text = code;
                _lblComprobanteQr.ForeColor = FifaTheme.OkText;
                _lblComprobanteQr.Text = "✅ QR leído desde imagen: " + code;
                if (chkAutoConfirm.Checked) EjecutarConfirmacionQr();
            };
            btnPagarQr.Click += (_, _) => EjecutarConfirmacionQr();
            void EjecutarConfirmacionQr()
            {
                var r = _ctrl.ConfirmarPagoQRIndependiente(_txtQrToken.Text.Trim(), _ctrl.SesionActual!.Cedula);
                _lblComprobanteQr.ForeColor = r.Exito ? FifaTheme.OkText : FifaTheme.ErrText;
                _lblComprobanteQr.Text = r.Exito
                    ? $"✅ COMPROBANTE QR • Operación: {r.NumeroOperacionBanco} | Monto: ${r.Monto:F2} | Saldo restante: ${r.SaldoRestanteBanco:F2}"
                    : r.Mensaje;
                CargarHistorialQr();
                CargarComprasYCreditos();
            };

            barQr.Controls.AddRange(new Control[]
            {
                new Label { Text = "Comercio:", AutoSize = true, Margin = new Padding(4, 7, 2, 0), Tag = "muted" }, _txtQrComercio,
                new Label { Text = "Concepto:", AutoSize = true, Margin = new Padding(6, 7, 2, 0), Tag = "muted" }, _txtQrConcepto,
                new Label { Text = "Monto:", AutoSize = true, Margin = new Padding(6, 7, 2, 0), Tag = "muted" }, _txtQrMonto,
                btnGenQr, btnGuardarPng, btnCamQr, btnLeerImg, chkAutoConfirm,
                new Label { Text = "Token QR:", AutoSize = true, Margin = new Padding(8, 7, 2, 0), Tag = "muted" }, _txtQrToken,
                btnPagarQr, _picQrMashup, _lblComprobanteQr
            });

            panel.Controls.Add(_dgvHistorialQr);
            panel.Controls.Add(barQr);
            panel.Controls.Add(topSaldo);
            panel.Controls.Add(hero);
            return panel;
        }

        private void CargarHistorialQr()
        {
            try
            {
                string ced = _ctrl.SesionActual!.Cedula;
                var cta = _ctrl.ConsultarCuentaBancoCliente(ced);
                _lblSaldoQr.Text = cta.Encontrada ? $"Cuenta {cta.NumeroCuenta} ({cta.TipoCuenta}) • Saldo disponible: ${cta.Saldo:F2}" : "Sin cuenta bancaria asociada";
                _dgvHistorialQr.DataSource = _ctrl.ListarHistorialPagosQR(ced);
            }
            catch { }
        }

        // ==================== 9. ADMIN CRUD + REPORTE VENTAS ====================
        private Control CrearVistaAdmin()
        {
            var panel = new Panel { Tag = "bg" };
            var hero = CrearHeroBanner("ADMINISTRACIÓN DEL SISTEMA Y REPORTES", "CRUD PATRÓN MVC (PAÍSES, ESTADIOS, LOCALIDADES, PARTIDOS, CLIENTES) + RESUMEN DE VENTAS");

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 365, Tag = "bg" };

            // Arriba: CRUD
            var barCrud = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 82, Padding = new Padding(8), Tag = "card" };
            _cmbEntidadCrud.Items.AddRange(new object[] { "Partidos", "Países", "Estadios", "Localidades", "Clientes" });
            _cmbEntidadCrud.SelectedIndex = 0;
            _cmbEntidadCrud.SelectedIndexChanged += (_, _) => CargarCrud();

            var btnCargar = CrearBoton("Refrescar", "outline", 90, 30); btnCargar.Click += (_, _) => CargarCrud();
            var btnGuardar = CrearBoton("Guardar / Actualizar", "primary", 150, 30); btnGuardar.Click += (_, _) => GuardarCrud();
            var btnEliminar = CrearBoton("Eliminar", "danger", 90, 30); btnEliminar.Click += (_, _) => EliminarCrud();
            barCrud.Controls.AddRange(new Control[] { _cmbEntidadCrud, _crud1, _crud2, _crud3, _crud4, _crud5, btnCargar, btnGuardar, btnEliminar });

            _dgvCrud.SelectionChanged += (_, _) => PoblarFormularioDesdeFilaCrud();
            split.Panel1.Controls.Add(_dgvCrud);
            split.Panel1.Controls.Add(barCrud);

            // Abajo: Reporte Resumen de Ventas
            var barRep = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8), Tag = "card" };
            var btnRep = CrearBoton("GENERAR REPORTE", "primary", 148, 30);
            btnRep.Click += (_, _) =>
            {
                string cod = _cmbPartidoReporte.SelectedValue?.ToString() ?? "PAR-001";
                var rep = _ctrl.ObtenerReporteVentasPartido(cod);
                _lblCabeceraReporte.Text = $"  {rep.Partido} | {rep.Fecha} | {rep.Estadio} | Vendidos: {rep.TotalVendidos} | Total: ${rep.TotalRecaudado:F2}";
                _dgvReporte.DataSource = rep.Detalles;
            };
            _lblCabeceraReporte.Margin = new Padding(8, 7, 0, 0);
            _lblCabeceraReporte.Tag = "gold";
            barRep.Controls.AddRange(new Control[]
            {
                new Label { Text = "Reporte Ventas Partido:", AutoSize = true, Margin = new Padding(4, 7, 4, 0), Tag = "muted" },
                _cmbPartidoReporte, btnRep, _lblCabeceraReporte
            });
            split.Panel2.Controls.Add(_dgvReporte);
            split.Panel2.Controls.Add(barRep);

            panel.Controls.Add(split);
            panel.Controls.Add(hero);
            return panel;
        }

        private void CargarCrud()
        {
            string ent = _cmbEntidadCrud.SelectedItem?.ToString() ?? "Partidos";
            try
            {
                _dgvCrud.DataSource = ent switch
                {
                    "Países" => _ctrl.ListarPaises(),
                    "Estadios" => _ctrl.ListarEstadios(),
                    "Localidades" => _ctrl.ListarLocalidades(null),
                    "Partidos" => _ctrl.ListarTodosPartidos(),
                    _ => _ctrl.ListarClientes()
                };
            }
            catch { }
        }

        private void PoblarFormularioDesdeFilaCrud()
        {
            var item = _dgvCrud.CurrentRow?.DataBoundItem;
            if (item is PaisDto pa) { _crud1.Text = pa.Codigo; _crud2.Text = pa.Nombre; _crud3.Text = pa.Continente; _crud4.Text = ""; _crud5.Text = ""; }
            else if (item is EstadioDto e) { _crud1.Text = e.Codigo; _crud2.Text = e.Nombre; _crud3.Text = e.Ciudad; _crud4.Text = e.CapacidadTotal.ToString(); _crud5.Text = e.PaisCodigo; }
            else if (item is LocalidadDto l) { _crud1.Text = l.Codigo; _crud2.Text = l.Descripcion; _crud3.Text = l.Capacidad.ToString(); _crud4.Text = l.PrecioBase.ToString(CultureInfo.InvariantCulture); _crud5.Text = l.EstadioCodigo; }
            else if (item is PartidoCatalogoDto p) { _crud1.Text = p.Codigo; _crud2.Text = p.EquipoLocal; _crud3.Text = p.EquipoVisitante; _crud4.Text = p.FechaHora; _crud5.Text = p.EstadioCodigo; }
            else if (item is ClienteDto c) { _crud1.Text = c.Cedula; _crud2.Text = c.Nombre; _crud3.Text = c.Apellido; _crud4.Text = c.FechaNacimiento; _crud5.Text = c.Rol; }
        }

        private void GuardarCrud()
        {
            string ent = _cmbEntidadCrud.SelectedItem?.ToString() ?? "Partidos";
            RespuestaOperacionDto r = ent switch
            {
                "Países" => _ctrl.GuardarPais(new PaisDto { Codigo = _crud1.Text, Nombre = _crud2.Text, Continente = _crud3.Text }),
                "Estadios" => _ctrl.GuardarEstadio(new EstadioDto { Codigo = _crud1.Text, Nombre = _crud2.Text, Ciudad = _crud3.Text, CapacidadTotal = int.TryParse(_crud4.Text, out int c) ? c : 50000, PaisCodigo = _crud5.Text }),
                "Localidades" => _ctrl.GuardarLocalidad(new LocalidadDto { Codigo = _crud1.Text, Descripcion = _crud2.Text, Capacidad = int.TryParse(_crud3.Text, out int cap) ? cap : 1000, PrecioBase = decimal.TryParse(_crud4.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal pr) ? pr : 100, EstadioCodigo = _crud5.Text }),
                "Partidos" => _ctrl.GuardarPartido(new PartidoCatalogoDto { Codigo = _crud1.Text, EquipoLocal = _crud2.Text, EquipoVisitante = _crud3.Text, FechaHora = _crud4.Text, EstadioCodigo = _crud5.Text }),
                _ => _ctrl.GuardarClienteAdmin(new ClienteDto { Cedula = _crud1.Text, Nombre = _crud2.Text, Apellido = _crud3.Text, FechaNacimiento = _crud4.Text, Genero = "MASCULINO", Rol = string.IsNullOrWhiteSpace(_crud5.Text) ? "CLIENTE" : _crud5.Text }, "cliente123")
            };
            MessageBox.Show(r.Mensaje);
            CargarCrud();
        }

        private void EliminarCrud()
        {
            string ent = _cmbEntidadCrud.SelectedItem?.ToString() ?? "Partidos";
            string id = _crud1.Text.Trim();
            if (string.IsNullOrEmpty(id)) { MessageBox.Show("Seleccione una fila o ingrese Código/Cédula."); return; }
            RespuestaOperacionDto r = ent switch
            {
                "Países" => _ctrl.EliminarPais(id),
                "Estadios" => _ctrl.EliminarEstadio(id),
                "Localidades" => _ctrl.EliminarLocalidad(id),
                "Partidos" => _ctrl.EliminarPartido(id),
                _ => _ctrl.EliminarCliente(id)
            };
            MessageBox.Show(r.Mensaje);
            CargarCrud();
        }

        // ==================== CARGA INICIAL & TEMA CLARO / OSCURO ====================
        private void CargarInicial()
        {
            _txtCedulaComprador.Text = _ctrl.SesionActual!.Cedula;
            _lblClienteComprador.Text = $"Cliente: {_ctrl.SesionActual!.NombreCompleto} ({_ctrl.SesionActual!.Cedula})";
            _txtOcupanteNom.Text = _ctrl.SesionActual!.NombreCompleto;
            _txtOcupanteCed.Text = _ctrl.SesionActual!.Cedula;
            try { _ctrl.SincronizarCarritoDesdeServidor(); } catch { }
            CargarPartidos();
            RefrescarCarrito();
        }

        private void AplicarTemaGlobal()
        {
            BackColor = FifaTheme.Bg;
            ForeColor = FifaTheme.Text;
            _topBar.BackColor = FifaTheme.Surface;
            _contentHost.BackColor = FifaTheme.Bg;
            _btnTheme.Text = FifaTheme.ThemeButtonText;
            _btnTheme.BackColor = FifaTheme.SurfaceAlt;
            _btnTheme.ForeColor = FifaTheme.Text;
            _btnTheme.FlatAppearance.BorderColor = FifaTheme.Border;

            AplicarTemaRecursivo(this);
            ActualizarEstiloNav();

            foreach (var g in new[] { _dgvCarrito, _dgvAmortizacion, _dgvCompras, _dgvCreditos, _dgvAmortCompra, _dgvEstadiosMapa, _dgvHistorialQr, _dgvCrud, _dgvReporte })
                FifaTheme.EstilizarGrid(g);

            _lstPasosOsrm.BackColor = FifaTheme.SurfaceAlt;
            _lstPasosOsrm.ForeColor = FifaTheme.Text;
        }

        private void AplicarTemaRecursivo(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                string tag = c.Tag as string ?? "";
                if (tag == "fixed") { continue; }
                else if (tag == "card") { c.BackColor = FifaTheme.Surface; c.ForeColor = FifaTheme.Text; }
                else if (tag == "subpanel") { c.BackColor = FifaTheme.SurfaceAlt; c.ForeColor = FifaTheme.Text; }
                else if (tag == "bg") { c.BackColor = FifaTheme.Bg; c.ForeColor = FifaTheme.Text; }
                else if (tag == "stadium") { c.BackColor = FifaTheme.StadiumBoardBg; c.ForeColor = FifaTheme.Text; }
                else if (tag == "title") { c.ForeColor = FifaTheme.TextStrong; }
                else if (tag == "muted") { c.ForeColor = FifaTheme.Muted; }
                else if (tag == "gold") { c.ForeColor = FifaTheme.Gold; }
                else if (tag == "ok") { c.ForeColor = FifaTheme.OkText; }
                else if (c is Button b && tag == "primary")
                {
                    b.BackColor = FifaTheme.PrimaryBg;
                    b.ForeColor = FifaTheme.PrimaryText;
                    b.FlatAppearance.BorderSize = 0;
                }
                else if (c is Button bo && tag == "outline")
                {
                    bo.BackColor = FifaTheme.Surface;
                    bo.ForeColor = FifaTheme.IsDark ? FifaTheme.Gold : FifaTheme.WcBlue;
                    bo.FlatAppearance.BorderColor = FifaTheme.IsDark ? FifaTheme.Gold : FifaTheme.WcBlue;
                }
                else if (c is TextBox or ComboBox or NumericUpDown)
                {
                    c.BackColor = FifaTheme.SurfaceAlt;
                    c.ForeColor = FifaTheme.Text;
                }

                if (c.HasChildren && c != _flowPartidos && c != _pnlEstadioBoard && c != _flowLocalidades)
                    AplicarTemaRecursivo(c);
            }
        }
    }
}
