using System.Collections.Concurrent;
using System.Globalization;
using System.Text;

namespace ec.edu.monster.model
{
    public static class FifaVisualHelper
    {
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(6) };
        private static readonly ConcurrentDictionary<string, Image?> FlagCache = new(StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<string, Image?> LocalImgCache = new(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, string> EquipoIso = new(StringComparer.OrdinalIgnoreCase)
        {
            ["mexico"] = "mx", ["sudafrica"] = "za", ["corea del sur"] = "kr", ["chequia"] = "cz",
            ["republica checa"] = "cz", ["canada"] = "ca", ["bosnia y herzegovina"] = "ba",
            ["bosnia y herz."] = "ba", ["bosnia y herz"] = "ba", ["ee. uu."] = "us", ["ee.uu."] = "us",
            ["estados unidos"] = "us", ["usa"] = "us", ["paraguay"] = "py", ["qatar"] = "qa", ["catar"] = "qa",
            ["suiza"] = "ch", ["brasil"] = "br", ["marruecos"] = "ma", ["haiti"] = "ht", ["escocia"] = "gb-sct",
            ["australia"] = "au", ["turkiye"] = "tr", ["turquia"] = "tr", ["alemania"] = "de", ["curazao"] = "cw",
            ["paises bajos"] = "nl", ["holanda"] = "nl", ["japon"] = "jp", ["costa de marfil"] = "ci",
            ["ecuador"] = "ec", ["suecia"] = "se", ["tunez"] = "tn", ["espana"] = "es", ["cabo verde"] = "cv",
            ["belgica"] = "be", ["egipto"] = "eg", ["arabia saudita"] = "sa", ["uruguay"] = "uy", ["iran"] = "ir",
            ["nueva zelanda"] = "nz", ["francia"] = "fr", ["senegal"] = "sn", ["irak"] = "iq", ["noruega"] = "no",
            ["argentina"] = "ar", ["argelia"] = "dz", ["austria"] = "at", ["jordania"] = "jo", ["portugal"] = "pt",
            ["rd congo"] = "cd", ["inglaterra"] = "gb-eng", ["croacia"] = "hr", ["ghana"] = "gh", ["panama"] = "pa",
            ["uzbekistan"] = "uz", ["colombia"] = "co", ["italia"] = "it", ["chile"] = "cl", ["peru"] = "pe",
            ["venezuela"] = "ve", ["bolivia"] = "bo", ["costa rica"] = "cr", ["honduras"] = "hn", ["jamaica"] = "jm",
            ["polonia"] = "pl", ["dinamarca"] = "dk", ["serbia"] = "rs", ["gales"] = "gb-wls", ["camerun"] = "cm",
            ["nigeria"] = "ng", ["ucrania"] = "ua"
        };

        private static readonly Dictionary<string, (string Capacidad, string Destacado, string Pais)> EstadioMeta = new(StringComparer.OrdinalIgnoreCase)
        {
            ["EST-001"] = ("82,500", "Sede de la Gran Final · East Rutherford, NJ", "USA"),
            ["EST-002"] = ("80,000", "Estadio techado icónico · Arlington, Texas", "USA"),
            ["EST-003"] = ("76,416", "El estadio más ruidoso de Norteamérica · Kansas City", "USA"),
            ["EST-004"] = ("72,220", "Techo retráctil · Houston, Texas", "USA"),
            ["EST-005"] = ("71,000", "Cúpula arquitectónica · Atlanta, Georgia", "USA"),
            ["EST-006"] = ("70,240", "Sede inaugural de EE. UU. · Inglewood, Los Ángeles", "USA"),
            ["EST-007"] = ("69,796", "Cuna histórica · Philadelphia, Pennsylvania", "USA"),
            ["EST-008"] = ("69,000", "Vista al Pacífico · Seattle, Washington", "USA"),
            ["EST-009"] = ("68,500", "Silicon Valley · Santa Clara, California", "USA"),
            ["EST-010"] = ("65,878", "Nueva Inglaterra · Foxborough, Boston", "USA"),
            ["EST-011"] = ("64,767", "Sede Tercer Puesto · Miami Gardens, Florida", "USA"),
            ["EST-012"] = ("83,264", "Estadio Inaugural FIFA 2026 (3 veces mundialista)", "MEX"),
            ["EST-013"] = ("53,500", "El Gigante de Acero · Guadalupe, Monterrey", "MEX"),
            ["EST-014"] = ("49,850", "Diseño volcánico · Zapopan, Guadalajara", "MEX"),
            ["EST-015"] = ("54,500", "Techo retráctil · Vancouver, Columbia Británica", "CAN"),
            ["EST-016"] = ("45,000", "Sede inaugural de Canadá · Toronto, Ontario", "CAN")
        };

        private static string Normalizar(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return string.Empty;
            string formD = valor.Trim().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(formD.Length);
            foreach (char ch in formD)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToLowerInvariant(ch));
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        public static string? ObtenerIsoEquipo(string? equipo)
        {
            string key = Normalizar(equipo);
            return !string.IsNullOrEmpty(key) && EquipoIso.TryGetValue(key, out string? iso) ? iso : null;
        }

        public static string ObtenerIsoSede(string? paisCodigo) =>
            (paisCodigo ?? "").Trim().ToUpperInvariant() switch
            {
                "MEX" => "mx",
                "CAN" => "ca",
                _ => "us"
            };

        public static Color ObtenerColorSede(string? paisCodigo) =>
            (paisCodigo ?? "").Trim().ToUpperInvariant() switch
            {
                "CAN" => Color.FromArgb(216, 6, 33),
                "MEX" => Color.FromArgb(0, 132, 61),
                "USA" => Color.FromArgb(0, 71, 171),
                _ => Color.FromArgb(182, 130, 9)
            };

        public static string ObtenerCapacidadEstadio(string? estadioCodigo) =>
            EstadioMeta.TryGetValue(estadioCodigo ?? "", out var m) ? m.Capacidad : "65,000+";

        public static string ObtenerDestacadoEstadio(string? estadioCodigo) =>
            EstadioMeta.TryGetValue(estadioCodigo ?? "", out var m) ? m.Destacado : "Sede Oficial Copa Mundial FIFA 2026";

        public static Image? ObtenerMascotasImage() => CargarImagenLocal("mascotas_fifa2026.jpg");

        public static Image? ObtenerEstadioImage(string? estadioCodigo)
        {
            string cod = (estadioCodigo ?? "EST-001").Trim().ToUpperInvariant();
            return CargarImagenLocal(Path.Combine("estadios", $"{cod}.jpg")) ?? ObtenerMascotasImage();
        }

        private static Image? CargarImagenLocal(string relPath)
        {
            return LocalImgCache.GetOrAdd(relPath, key =>
            {
                string full = Path.Combine(AppContext.BaseDirectory, "Assets", "images", key);
                if (!File.Exists(full)) return null;
                try
                {
                    byte[] bytes = File.ReadAllBytes(full);
                    using var ms = new MemoryStream(bytes);
                    return Image.FromStream(ms);
                }
                catch { return null; }
            });
        }

        public static async Task<Image?> ObtenerBanderaPorIsoAsync(string? iso, int ancho = 80)
        {
            if (string.IsNullOrWhiteSpace(iso)) return CrearInsigniaTrofeo();
            string cacheKey = $"{ancho}_{iso}";
            if (FlagCache.TryGetValue(cacheKey, out var cached)) return cached;

            try
            {
                string url = $"https://flagcdn.com/w{ancho}/{iso}.png";
                byte[] bytes = await Http.GetByteArrayAsync(url);
                using var ms = new MemoryStream(bytes);
                var img = Image.FromStream(ms);
                FlagCache[cacheKey] = img;
                return img;
            }
            catch
            {
                var fallback = CrearInsigniaTrofeo();
                FlagCache[cacheKey] = fallback;
                return fallback;
            }
        }

        public static Task<Image?> ObtenerBanderaEquipoAsync(string? equipo, int ancho = 80) =>
            ObtenerBanderaPorIsoAsync(ObtenerIsoEquipo(equipo), ancho);

        public static Task<Image?> ObtenerBanderaSedeAsync(string? paisCodigo, int ancho = 40) =>
            ObtenerBanderaPorIsoAsync(ObtenerIsoSede(paisCodigo), ancho);

        public static Image CrearInsigniaTrofeo()
        {
            return LocalImgCache.GetOrAdd("__trophy__", _ =>
            {
                var bmp = new Bitmap(60, 40);
                using var g = Graphics.FromImage(bmp);
                g.Clear(Color.FromArgb(0, 71, 171));
                using (var b1 = new SolidBrush(Color.FromArgb(216, 6, 33))) g.FillRectangle(b1, 0, 0, 20, 40);
                using (var b2 = new SolidBrush(Color.FromArgb(0, 132, 61))) g.FillRectangle(b2, 20, 0, 20, 40);
                using (var b3 = new SolidBrush(Color.FromArgb(0, 71, 171))) g.FillRectangle(b3, 40, 0, 20, 40);
                using var font = new Font("Segoe UI", 9, FontStyle.Bold);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("FIFA", font, Brushes.White, new RectangleF(0, 0, 60, 40), sf);
                return bmp;
            })!;
        }

        public static void CargarBanderaEnPictureBox(PictureBox pic, string? equipo, int ancho = 80)
        {
            string? iso = ObtenerIsoEquipo(equipo);
            if (iso == null)
            {
                pic.Image = CrearInsigniaTrofeo();
                return;
            }
            _ = Task.Run(async () =>
            {
                var img = await ObtenerBanderaPorIsoAsync(iso, ancho);
                if (!pic.IsDisposed && pic.IsHandleCreated)
                {
                    try { pic.BeginInvoke(() => { if (!pic.IsDisposed) pic.Image = img; }); } catch { }
                }
                else if (!pic.IsDisposed)
                {
                    pic.HandleCreated += (_, _) =>
                    {
                        try { pic.BeginInvoke(() => { if (!pic.IsDisposed) pic.Image = img; }); } catch { }
                    };
                }
            });
        }

        public static void CargarBanderaSedeEnPictureBox(PictureBox pic, string? paisCodigo, int ancho = 40)
        {
            string iso = ObtenerIsoSede(paisCodigo);
            _ = Task.Run(async () =>
            {
                var img = await ObtenerBanderaPorIsoAsync(iso, ancho);
                if (!pic.IsDisposed && pic.IsHandleCreated)
                {
                    try { pic.BeginInvoke(() => { if (!pic.IsDisposed) pic.Image = img; }); } catch { }
                }
                else if (!pic.IsDisposed)
                {
                    pic.HandleCreated += (_, _) =>
                    {
                        try { pic.BeginInvoke(() => { if (!pic.IsDisposed) pic.Image = img; }); } catch { }
                    };
                }
            });
        }
    }
}
