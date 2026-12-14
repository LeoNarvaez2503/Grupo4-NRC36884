namespace ec.edu.monster.model
{
    public static class FifaTheme
    {
        public static bool IsDark { get; set; } = false; // Inicia en Modo Claro igual que CLIWEB

        public static readonly Color WcRed = Color.FromArgb(216, 6, 33);
        public static readonly Color WcGreen = Color.FromArgb(0, 132, 61);
        public static readonly Color WcBlue = Color.FromArgb(0, 71, 171);

        public static Color Bg => IsDark ? Color.FromArgb(7, 13, 25) : Color.FromArgb(243, 246, 251);
        public static Color Surface => IsDark ? Color.FromArgb(14, 26, 48) : Color.White;
        public static Color SurfaceAlt => IsDark ? Color.FromArgb(9, 19, 38) : Color.FromArgb(238, 243, 250);
        public static Color Border => IsDark ? Color.FromArgb(34, 55, 94) : Color.FromArgb(220, 228, 240);
        public static Color Text => IsDark ? Color.FromArgb(241, 245, 249) : Color.FromArgb(15, 23, 42);
        public static Color TextStrong => IsDark ? Color.White : Color.FromArgb(2, 6, 23);
        public static Color Muted => IsDark ? Color.FromArgb(148, 163, 184) : Color.FromArgb(71, 85, 105);
        public static Color Gold => IsDark ? Color.FromArgb(229, 188, 75) : Color.FromArgb(182, 130, 9);
        public static Color PrimaryBg => IsDark ? Color.FromArgb(229, 188, 75) : WcBlue;
        public static Color PrimaryText => IsDark ? Color.FromArgb(11, 18, 33) : Color.White;
        public static Color OkText => IsDark ? Color.FromArgb(134, 239, 172) : Color.FromArgb(0, 107, 49);
        public static Color ErrText => IsDark ? Color.FromArgb(253, 164, 175) : Color.FromArgb(184, 0, 26);
        public static Color StadiumBoardBg => IsDark ? Color.FromArgb(10, 21, 41) : Color.FromArgb(235, 241, 248);
        public static Color ZoneBg => IsDark ? Color.FromArgb(16, 32, 61) : Color.White;

        public static string ThemeButtonText => IsDark ? "☀ Claro" : "🌙 Oscuro";

        public static Panel CrearRibbonTricolor(int height = 5)
        {
            var p = new Panel { Dock = DockStyle.Top, Height = height };
            p.Paint += (_, e) =>
            {
                int w = Math.Max(3, p.Width);
                int w1 = w / 3;
                int w2 = w / 3;
                int w3 = w - w1 - w2;
                using var b1 = new SolidBrush(WcRed);
                using var b2 = new SolidBrush(WcGreen);
                using var b3 = new SolidBrush(WcBlue);
                e.Graphics.FillRectangle(b1, 0, 0, w1, p.Height);
                e.Graphics.FillRectangle(b2, w1, 0, w2, p.Height);
                e.Graphics.FillRectangle(b3, w1 + w2, 0, w3, p.Height);
            };
            p.Resize += (_, _) => p.Invalidate();
            return p;
        }

        public static void EstilizarGrid(DataGridView g)
        {
            g.EnableHeadersVisualStyles = false;
            g.BackgroundColor = Surface;
            g.GridColor = Border;
            g.BorderStyle = BorderStyle.FixedSingle;
            g.ColumnHeadersDefaultCellStyle.BackColor = SurfaceAlt;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Gold;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            g.ColumnHeadersHeight = 32;
            g.DefaultCellStyle.BackColor = Surface;
            g.DefaultCellStyle.ForeColor = Text;
            g.DefaultCellStyle.SelectionBackColor = WcBlue;
            g.DefaultCellStyle.SelectionForeColor = Color.White;
            g.AlternatingRowsDefaultCellStyle.BackColor = SurfaceAlt;
            g.AlternatingRowsDefaultCellStyle.ForeColor = Text;
            g.RowHeadersVisible = false;
        }
    }
}
