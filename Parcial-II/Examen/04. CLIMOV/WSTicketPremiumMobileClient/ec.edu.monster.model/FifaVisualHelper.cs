using System.Globalization;
using System.Text;

namespace ec.edu.monster.model
{
    public static class FifaVisualHelper
    {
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

        private static readonly HashSet<string> EstadiosConFoto = new(StringComparer.OrdinalIgnoreCase)
        {
            "EST-001", "EST-002", "EST-003", "EST-004",
            "EST-005", "EST-006", "EST-007", "EST-008",
            "EST-009", "EST-010", "EST-011", "EST-012",
            "EST-013", "EST-014", "EST-015", "EST-016"
        };

        private static readonly Dictionary<string, (string Capacidad, string Destacado)> EstadioMeta = new(StringComparer.OrdinalIgnoreCase)
        {
            ["EST-001"] = ("82,500", "Sede de la Gran Final · East Rutherford, NJ"),
            ["EST-002"] = ("80,000", "Estadio techado icónico · Arlington, Texas"),
            ["EST-003"] = ("76,416", "El estadio más ruidoso de Norteamérica · Kansas City"),
            ["EST-004"] = ("72,220", "Techo retráctil · Houston, Texas"),
            ["EST-005"] = ("71,000", "Cúpula arquitectónica · Atlanta, Georgia"),
            ["EST-006"] = ("70,240", "Sede inaugural de EE. UU. · Inglewood, Los Ángeles"),
            ["EST-007"] = ("69,796", "Cuna histórica · Philadelphia, Pennsylvania"),
            ["EST-008"] = ("69,000", "Vista al Pacífico · Seattle, Washington"),
            ["EST-009"] = ("68,500", "Silicon Valley · Santa Clara, California"),
            ["EST-010"] = ("65,878", "Nueva Inglaterra · Foxborough, Boston"),
            ["EST-011"] = ("64,767", "Sede Tercer Puesto · Miami Gardens, Florida"),
            ["EST-012"] = ("83,264", "Estadio Inaugural FIFA 2026 (3 veces mundialista)"),
            ["EST-013"] = ("53,500", "El Gigante de Acero · Guadalupe, Monterrey"),
            ["EST-014"] = ("49,850", "Diseño volcánico · Zapopan, Guadalajara"),
            ["EST-015"] = ("54,500", "Techo retráctil · Vancouver, Columbia Británica"),
            ["EST-016"] = ("45,000", "Sede inaugural de Canadá · Toronto, Ontario")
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

        public static string? ObtenerBanderaUrl(string? equipo, int ancho = 80)
        {
            string? iso = ObtenerIsoEquipo(equipo);
            return iso == null ? null : $"https://flagcdn.com/w{ancho}/{iso}.png";
        }

        public static string ObtenerBanderaSedeUrl(string? paisCodigo, int ancho = 40)
        {
            string iso = (paisCodigo ?? "").Trim().ToUpperInvariant() switch
            {
                "MEX" => "mx",
                "CAN" => "ca",
                _ => "us"
            };
            return $"https://flagcdn.com/w{ancho}/{iso}.png";
        }

        public static string ObtenerImagenEstadioMaui(string? estadioCodigo)
        {
            string cod = (estadioCodigo ?? "").Trim().ToUpperInvariant();
            if (EstadiosConFoto.Contains(cod))
                return cod.ToLowerInvariant().Replace('-', '_') + ".jpg";
            return "mascotas_fifa2026.jpg";
        }

        public static string ObtenerCapacidadEstadio(string? estadioCodigo) =>
            EstadioMeta.TryGetValue(estadioCodigo ?? "", out var m) ? m.Capacidad : "65,000+";

        public static string ObtenerDestacadoEstadio(string? estadioCodigo) =>
            EstadioMeta.TryGetValue(estadioCodigo ?? "", out var m) ? m.Destacado : "Sede Oficial Copa Mundial FIFA 2026";

        public static Color ObtenerColorSede(string? paisCodigo) =>
            (paisCodigo ?? "").Trim().ToUpperInvariant() switch
            {
                "CAN" => Color.FromArgb("#D80621"),
                "MEX" => Color.FromArgb("#00843D"),
                "USA" => Color.FromArgb("#0047AB"),
                _ => Color.FromArgb("#B68209")
            };
    }
}
