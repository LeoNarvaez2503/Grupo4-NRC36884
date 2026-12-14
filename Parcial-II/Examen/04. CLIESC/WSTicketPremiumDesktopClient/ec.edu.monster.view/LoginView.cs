using ec.edu.monster.controller;
using ec.edu.monster.model;

namespace ec.edu.monster.view
{
    public class LoginView : Form
    {
        private readonly AppControlador _ctrl;
        private readonly Panel _leftCard = new();
        private readonly Panel _rightCard = new();
        private readonly Panel _trioPanel = new();
        private readonly TextBox _txtEndpoint = new();
        private readonly TextBox _txtUser = new();
        private readonly TextBox _txtPass = new();
        private readonly Label _lblEstado = new();
        private readonly Button _btnTheme = new();
        private readonly Button _btnLogin = new();
        private readonly Button _btnRegistro = new();
        private readonly List<Label> _titleLabels = new();
        private readonly List<Label> _mutedLabels = new();
        private readonly List<Panel> _mascotPills = new();
        private readonly List<Button> _outlineBtns = new();

        public LoginView(AppControlador ctrl)
        {
            _ctrl = ctrl;
            Text = "TicketPremium FIFA 2026 (#WeAre26) — Login Escritorio";
            Size = new Size(980, 590);
            MinimumSize = new Size(920, 560);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 9.5f);

            var ribbon = FifaTheme.CrearRibbonTricolor(6);

            var topStrip = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(16, 6, 16, 6) };
            var lblBrand = new Label
            {
                Text = "⚽ TICKET PREMIUM MONSTER   |   #WeAre26",
                AutoSize = true,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Location = new Point(16, 10)
            };
            _titleLabels.Add(lblBrand);

            _btnTheme.Text = FifaTheme.ThemeButtonText;
            _btnTheme.Size = new Size(105, 30);
            _btnTheme.Location = new Point(840, 7);
            _btnTheme.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnTheme.FlatStyle = FlatStyle.Flat;
            _btnTheme.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            _btnTheme.Cursor = Cursors.Hand;
            _btnTheme.Click += (_, _) =>
            {
                FifaTheme.IsDark = !FifaTheme.IsDark;
                AplicarTema();
            };

            topStrip.Controls.Add(lblBrand);
            topStrip.Controls.Add(_btnTheme);

            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(18, 8, 18, 18)
            };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 53f));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 47f));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            ConstruirPanelMascotas();
            ConstruirPanelFormulario();

            body.Controls.Add(_leftCard, 0, 0);
            body.Controls.Add(_rightCard, 1, 0);

            Controls.Add(body);
            Controls.Add(topStrip);
            Controls.Add(ribbon);

            AcceptButton = _btnLogin;
            AplicarTema();
        }

        private void ConstruirPanelMascotas()
        {
            _leftCard.Dock = DockStyle.Fill;
            _leftCard.Margin = new Padding(0, 0, 10, 0);
            _leftCard.Padding = new Padding(0);

            var picMascots = new PictureBox
            {
                Dock = DockStyle.Top,
                Height = 255,
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = FifaVisualHelper.ObtenerMascotasImage(),
                BackColor = Color.FromArgb(14, 26, 48)
            };

            var info = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 14) };

            var hostRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 28, FlowDirection = FlowDirection.LeftToRight };
            hostRow.Controls.Add(CrearHostBadge("CAN", FifaTheme.WcRed));
            hostRow.Controls.Add(CrearHostBadge("MEX", FifaTheme.WcGreen));
            hostRow.Controls.Add(CrearHostBadge("USA", FifaTheme.WcBlue));

            var lblH = new Label
            {
                Text = "#WeAre26 • Mascotas Oficiales FIFA 2026",
                Dock = DockStyle.Top,
                Height = 30,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                Padding = new Padding(0, 4, 0, 0)
            };
            _titleLabels.Add(lblH);

            var lblDesc = new Label
            {
                Text = "Reserva tus boletos en los 16 estadios reales de Norteamérica con el espíritu de Maple™, Zayu™ y Clutch™.",
                Dock = DockStyle.Top,
                Height = 42,
                Font = new Font("Segoe UI", 9.5f)
            };
            _mutedLabels.Add(lblDesc);

            _trioPanel.Dock = DockStyle.Bottom;
            _trioPanel.Height = 82;
            var trioGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
            trioGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            trioGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            trioGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.4f));
            trioGrid.Controls.Add(CrearMascotPill("CAN", "Maple™", "Alce · Arquero", FifaTheme.WcRed), 0, 0);
            trioGrid.Controls.Add(CrearMascotPill("MEX", "Zayu™", "Jaguar · Delantero", FifaTheme.WcGreen), 1, 0);
            trioGrid.Controls.Add(CrearMascotPill("USA", "Clutch™", "Águila · Medio", FifaTheme.WcBlue), 2, 0);
            _trioPanel.Controls.Add(trioGrid);

            info.Controls.Add(_trioPanel);
            info.Controls.Add(lblDesc);
            info.Controls.Add(lblH);
            info.Controls.Add(hostRow);

            _leftCard.Controls.Add(info);
            _leftCard.Controls.Add(picMascots);
        }

        private Panel CrearHostBadge(string pais, Color accent)
        {
            var p = new Panel { Width = 72, Height = 24, Margin = new Padding(0, 0, 6, 0), BackColor = accent };
            var pic = new PictureBox { Location = new Point(6, 4), Size = new Size(22, 15), SizeMode = PictureBoxSizeMode.StretchImage };
            FifaVisualHelper.CargarBanderaSedeEnPictureBox(pic, pais, 40);
            var lbl = new Label { Text = pais, Location = new Point(32, 3), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            p.Controls.Add(pic);
            p.Controls.Add(lbl);
            return p;
        }

        private Panel CrearMascotPill(string pais, string nombre, string rol, Color accent)
        {
            var card = new Panel { Dock = DockStyle.Fill, Margin = new Padding(3), Padding = new Padding(6, 8, 6, 4) };
            var topBar = new Panel { Dock = DockStyle.Top, Height = 4, BackColor = accent };
            var pic = new PictureBox { Size = new Size(24, 16), Location = new Point(52, 10), SizeMode = PictureBoxSizeMode.StretchImage };
            FifaVisualHelper.CargarBanderaSedeEnPictureBox(pic, pais, 40);
            var lblN = new Label { Text = nombre, Dock = DockStyle.Bottom, Height = 22, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            var lblR = new Label { Text = rol, Dock = DockStyle.Bottom, Height = 20, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8f) };
            _titleLabels.Add(lblN);
            _mutedLabels.Add(lblR);
            card.Controls.Add(pic);
            card.Controls.Add(lblN);
            card.Controls.Add(lblR);
            card.Controls.Add(topBar);
            _mascotPills.Add(card);
            return card;
        }

        private void ConstruirPanelFormulario()
        {
            _rightCard.Dock = DockStyle.Fill;
            _rightCard.Margin = new Padding(10, 0, 0, 0);
            _rightCard.Padding = new Padding(24, 18, 24, 16);

            var topAccent = new Panel { Dock = DockStyle.Top, Height = 4, BackColor = FifaTheme.WcBlue };

            var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 12, 0, 0) };

            var lblTitle = new Label
            {
                Text = "Iniciar Sesión",
                Location = new Point(0, 6),
                Width = 370,
                Height = 32,
                Font = new Font("Segoe UI", 17, FontStyle.Bold)
            };
            _titleLabels.Add(lblTitle);

            var lblSub = new Label
            {
                Text = "Mundial FIFA 2026 — RESTful .NET + AWS RDS SQL Server",
                Location = new Point(0, 38),
                Width = 380,
                Height = 20,
                Font = new Font("Segoe UI", 8.5f)
            };
            _mutedLabels.Add(lblSub);

            var l1 = new Label { Text = "Endpoint REST API:", Location = new Point(0, 68), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _mutedLabels.Add(l1);
            _txtEndpoint.Location = new Point(0, 88);
            _txtEndpoint.Width = 370;
            _txtEndpoint.Text = _ctrl.EndpointActual;

            var l2 = new Label { Text = "Cédula o Correo:", Location = new Point(0, 124), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _mutedLabels.Add(l2);
            _txtUser.Location = new Point(0, 144);
            _txtUser.Width = 370;
            _txtUser.Text = "1712345675";

            var l3 = new Label { Text = "Contraseña:", Location = new Point(0, 180), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _mutedLabels.Add(l3);
            _txtPass.Location = new Point(0, 200);
            _txtPass.Width = 370;
            _txtPass.Text = "Monster9";
            _txtPass.UseSystemPasswordChar = true;

            _btnLogin.Text = "INGRESAR AL SISTEMA";
            _btnLogin.Location = new Point(0, 240);
            _btnLogin.Size = new Size(370, 40);
            _btnLogin.FlatStyle = FlatStyle.Flat;
            _btnLogin.FlatAppearance.BorderSize = 0;
            _btnLogin.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            _btnLogin.Cursor = Cursors.Hand;
            _btnLogin.Click += (_, _) => Autenticar();

            var lQuick = new Label { Text = "Accesos rápidos de prueba:", Location = new Point(0, 292), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _mutedLabels.Add(lQuick);

            var flowQuick = new FlowLayoutPanel { Location = new Point(0, 314), Size = new Size(375, 68) };
            flowQuick.Controls.Add(CrearPresetBtn("Admin (Monster)", "1712345675", "Monster9"));
            flowQuick.Controls.Add(CrearPresetBtn("Maria (Aprobada)", "1718765439", "cliente123"));
            flowQuick.Controls.Add(CrearPresetBtn("Ana Clienta", "1712345683", "cliente123"));
            flowQuick.Controls.Add(CrearPresetBtn("Pedro (<25)", "1712345680", "cliente123"));

            _btnRegistro.Text = "¿No tienes cuenta? Regístrate aquí";
            _btnRegistro.Location = new Point(0, 388);
            _btnRegistro.Size = new Size(370, 32);
            _btnRegistro.FlatStyle = FlatStyle.Flat;
            _btnRegistro.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            _btnRegistro.Cursor = Cursors.Hand;
            _btnRegistro.Click += (_, _) => AbrirRegistro();
            _outlineBtns.Add(_btnRegistro);

            _lblEstado.Location = new Point(0, 426);
            _lblEstado.Size = new Size(370, 32);
            _lblEstado.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);

            content.Controls.AddRange(new Control[] { lblTitle, lblSub, l1, _txtEndpoint, l2, _txtUser, l3, _txtPass, _btnLogin, lQuick, flowQuick, _btnRegistro, _lblEstado });
            _rightCard.Controls.Add(content);
            _rightCard.Controls.Add(topAccent);
        }

        private Button CrearPresetBtn(string label, string u, string p)
        {
            var b = new Button
            {
                Text = label,
                Width = 178,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 6, 6)
            };
            b.Click += (_, _) => { _txtUser.Text = u; _txtPass.Text = p; };
            _outlineBtns.Add(b);
            return b;
        }

        private void AplicarTema()
        {
            BackColor = FifaTheme.Bg;
            ForeColor = FifaTheme.Text;
            _leftCard.BackColor = FifaTheme.Surface;
            _rightCard.BackColor = FifaTheme.Surface;
            _btnTheme.Text = FifaTheme.ThemeButtonText;
            _btnTheme.BackColor = FifaTheme.SurfaceAlt;
            _btnTheme.ForeColor = FifaTheme.Text;
            _btnTheme.FlatAppearance.BorderColor = FifaTheme.Border;

            _btnLogin.BackColor = FifaTheme.PrimaryBg;
            _btnLogin.ForeColor = FifaTheme.PrimaryText;

            foreach (var l in _titleLabels) l.ForeColor = FifaTheme.TextStrong;
            foreach (var l in _mutedLabels) l.ForeColor = FifaTheme.Muted;
            foreach (var p in _mascotPills) p.BackColor = FifaTheme.SurfaceAlt;

            foreach (var tb in new[] { _txtEndpoint, _txtUser, _txtPass })
            {
                tb.BackColor = FifaTheme.SurfaceAlt;
                tb.ForeColor = FifaTheme.Text;
            }
            foreach (var b in _outlineBtns)
            {
                b.BackColor = FifaTheme.Surface;
                b.ForeColor = FifaTheme.IsDark ? FifaTheme.Gold : FifaTheme.WcBlue;
                b.FlatAppearance.BorderColor = FifaTheme.IsDark ? FifaTheme.Gold : FifaTheme.WcBlue;
            }
            _lblEstado.ForeColor = FifaTheme.ErrText;
        }

        private void AbrirRegistro()
        {
            _ctrl.ConfigurarEndpoint(_txtEndpoint.Text.Trim());
            using var dlg = new RegistroClienteDialog(_ctrl);
            if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.CedulaRegistrada))
            {
                _txtUser.Text = dlg.CedulaRegistrada;
                _txtPass.Text = dlg.PasswordRegistrado;
                _lblEstado.ForeColor = FifaTheme.OkText;
                _lblEstado.Text = "Cuenta creada correctamente. Ya puedes iniciar sesión.";
            }
        }

        private void Autenticar()
        {
            _lblEstado.ForeColor = FifaTheme.Muted;
            _lblEstado.Text = "Conectando vía REST...";
            Application.DoEvents();
            try
            {
                _ctrl.ConfigurarEndpoint(_txtEndpoint.Text.Trim());
                var res = _ctrl.Login(_txtUser.Text.Trim(), _txtPass.Text);
                if (!res.Autenticado)
                {
                    _lblEstado.ForeColor = FifaTheme.ErrText;
                    _lblEstado.Text = res.Mensaje;
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                _lblEstado.ForeColor = FifaTheme.ErrText;
                _lblEstado.Text = "Error REST: " + ex.Message;
            }
        }
    }

    public class RegistroClienteDialog : Form
    {
        private readonly AppControlador _ctrl;
        public string CedulaRegistrada { get; private set; } = "";
        public string PasswordRegistrado { get; private set; } = "";

        public RegistroClienteDialog(AppControlador ctrl)
        {
            _ctrl = ctrl;
            Text = "Registro de Nuevo Cliente — FIFA 2026";
            Size = new Size(520, 440);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = FifaTheme.Surface;
            ForeColor = FifaTheme.Text;

            var ribbon = FifaTheme.CrearRibbonTricolor(5);
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(18, 12, 18, 12) };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            TextBox AddField(string lbl, string def = "", bool pwd = false)
            {
                var p = new Panel { Dock = DockStyle.Fill, Height = 56, Margin = new Padding(4) };
                var l = new Label { Text = lbl, Dock = DockStyle.Top, Height = 18, ForeColor = FifaTheme.Muted, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
                var tb = new TextBox { Dock = DockStyle.Top, Text = def, UseSystemPasswordChar = pwd, BackColor = FifaTheme.SurfaceAlt, ForeColor = FifaTheme.Text };
                p.Controls.Add(tb);
                p.Controls.Add(l);
                grid.Controls.Add(p);
                return tb;
            }

            var txtCed = AddField("Cédula");
            var txtNom = AddField("Nombre");
            var txtApe = AddField("Apellido");
            var txtFec = AddField("Fecha Nac. (dd/MM/yyyy)", "15/05/1995");

            var pGen = new Panel { Dock = DockStyle.Fill, Height = 56, Margin = new Padding(4) };
            var lGen = new Label { Text = "Género", Dock = DockStyle.Top, Height = 18, ForeColor = FifaTheme.Muted, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            var cmbGen = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = FifaTheme.SurfaceAlt, ForeColor = FifaTheme.Text };
            cmbGen.Items.AddRange(new object[] { "MASCULINO", "FEMENINO" });
            cmbGen.SelectedIndex = 0;
            pGen.Controls.Add(cmbGen);
            pGen.Controls.Add(lGen);
            grid.Controls.Add(pGen);

            var txtTel = AddField("Teléfono", "0999999999");
            var txtMail = AddField("Correo electrónico");
            var txtPass = AddField("Contraseña", "", true);

            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(18, 8, 18, 8), FlowDirection = FlowDirection.RightToLeft };
            var btnCrear = new Button
            {
                Text = "CREAR CUENTA",
                Width = 150,
                Height = 34,
                BackColor = FifaTheme.PrimaryBg,
                ForeColor = FifaTheme.PrimaryText,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            var btnCancel = new Button
            {
                Text = "CANCELAR",
                Width = 110,
                Height = 34,
                BackColor = FifaTheme.SurfaceAlt,
                ForeColor = FifaTheme.Text,
                FlatStyle = FlatStyle.Flat
            };
            btnCancel.Click += (_, _) => Close();
            btnCrear.Click += (_, _) =>
            {
                try
                {
                    var r = _ctrl.RegistrarCliente(new ClienteDto
                    {
                        Cedula = txtCed.Text.Trim(),
                        Nombre = txtNom.Text.Trim(),
                        Apellido = txtApe.Text.Trim(),
                        FechaNacimiento = txtFec.Text.Trim(),
                        Genero = cmbGen.SelectedItem?.ToString() ?? "MASCULINO",
                        Telefono = txtTel.Text.Trim(),
                        Email = txtMail.Text.Trim(),
                        Rol = "CLIENTE"
                    }, txtPass.Text);
                    if (!r.Exito) { MessageBox.Show(r.Mensaje, "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    CedulaRegistrada = txtCed.Text.Trim();
                    PasswordRegistrado = txtPass.Text;
                    DialogResult = DialogResult.OK;
                    Close();
                }
                catch (Exception ex) { MessageBox.Show("Error registrando cliente: " + ex.Message); }
            };

            bottom.Controls.Add(btnCrear);
            bottom.Controls.Add(btnCancel);

            Controls.Add(grid);
            Controls.Add(bottom);
            Controls.Add(ribbon);
        }
    }
}
