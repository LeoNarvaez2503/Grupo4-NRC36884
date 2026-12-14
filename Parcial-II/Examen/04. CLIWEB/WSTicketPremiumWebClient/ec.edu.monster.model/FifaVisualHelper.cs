using System.Globalization;
using System.Text;

namespace ec.edu.monster.model
{
    public static class FifaVisualHelper
    {
        private static readonly Dictionary<string, string> EquipoIso = new(StringComparer.OrdinalIgnoreCase)
        {
            ["mexico"] = "mx",
            ["sudafrica"] = "za",
            ["corea del sur"] = "kr",
            ["chequia"] = "cz",
            ["republica checa"] = "cz",
            ["canada"] = "ca",
            ["bosnia y herzegovina"] = "ba",
            ["bosnia y herz."] = "ba",
            ["bosnia y herz"] = "ba",
            ["ee. uu."] = "us",
            ["ee.uu."] = "us",
            ["estados unidos"] = "us",
            ["usa"] = "us",
            ["paraguay"] = "py",
            ["qatar"] = "qa",
            ["catar"] = "qa",
            ["suiza"] = "ch",
            ["brasil"] = "br",
            ["marruecos"] = "ma",
            ["haiti"] = "ht",
            ["escocia"] = "gb-sct",
            ["australia"] = "au",
            ["turkiye"] = "tr",
            ["turquia"] = "tr",
            ["alemania"] = "de",
            ["curazao"] = "cw",
            ["paises bajos"] = "nl",
            ["holanda"] = "nl",
            ["japon"] = "jp",
            ["costa de marfil"] = "ci",
            ["ecuador"] = "ec",
            ["suecia"] = "se",
            ["tunez"] = "tn",
            ["espana"] = "es",
            ["cabo verde"] = "cv",
            ["belgica"] = "be",
            ["egipto"] = "eg",
            ["arabia saudita"] = "sa",
            ["uruguay"] = "uy",
            ["iran"] = "ir",
            ["nueva zelanda"] = "nz",
            ["francia"] = "fr",
            ["senegal"] = "sn",
            ["irak"] = "iq",
            ["noruega"] = "no",
            ["argentina"] = "ar",
            ["argelia"] = "dz",
            ["austria"] = "at",
            ["jordania"] = "jo",
            ["portugal"] = "pt",
            ["rd congo"] = "cd",
            ["inglaterra"] = "gb-eng",
            ["croacia"] = "hr",
            ["ghana"] = "gh",
            ["panama"] = "pa",
            ["uzbekistan"] = "uz",
            ["colombia"] = "co",
            // Selecciones adicionales por si se crean partidos desde Admin
            ["italia"] = "it",
            ["chile"] = "cl",
            ["peru"] = "pe",
            ["venezuela"] = "ve",
            ["bolivia"] = "bo",
            ["costa rica"] = "cr",
            ["honduras"] = "hn",
            ["jamaica"] = "jm",
            ["polonia"] = "pl",
            ["dinamarca"] = "dk",
            ["serbia"] = "rs",
            ["gales"] = "gb-wls",
            ["camerun"] = "cm",
            ["nigeria"] = "ng",
            ["ucrania"] = "ua"
        };

        private static readonly HashSet<string> EstadiosConFoto = new(StringComparer.OrdinalIgnoreCase)
        {
            "EST-001", "EST-002", "EST-003", "EST-004",
            "EST-005", "EST-006", "EST-007", "EST-008",
            "EST-009", "EST-010", "EST-011", "EST-012",
            "EST-013", "EST-014", "EST-015", "EST-016"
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
                var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToLowerInvariant(ch));
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        public static string? ObtenerIsoEquipo(string? equipo)
        {
            string key = Normalizar(equipo);
            if (string.IsNullOrEmpty(key)) return null;
            return EquipoIso.TryGetValue(key, out string? iso) ? iso : null;
        }

        public static string? ObtenerBanderaUrl(string? equipo, int ancho = 80)
        {
            string? iso = ObtenerIsoEquipo(equipo);
            return iso == null ? null : $"https://flagcdn.com/w{ancho}/{iso}.png";
        }

        public static string ObtenerBanderaSedeUrl(string? paisCodigo, int ancho = 40)
        {
            string iso = (paisCodigo ?? string.Empty).Trim().ToUpperInvariant() switch
            {
                "MEX" => "mx",
                "CAN" => "ca",
                "USA" => "us",
                _ => "us"
            };
            return $"https://flagcdn.com/w{ancho}/{iso}.png";
        }

        public static string ObtenerImagenEstadio(string? estadioCodigo)
        {
            string cod = (estadioCodigo ?? string.Empty).Trim().ToUpperInvariant();
            if (EstadiosConFoto.Contains(cod))
                return $"/images/estadios/{cod}.jpg";
            return "/images/mascotas_fifa2026.jpg";
        }

        public static string ObtenerCapacidadEstadio(string? estadioCodigo) =>
            EstadioMeta.TryGetValue(estadioCodigo ?? "", out var m) ? m.Capacidad : "65,000+";

        public static string ObtenerDestacadoEstadio(string? estadioCodigo) =>
            EstadioMeta.TryGetValue(estadioCodigo ?? "", out var m) ? m.Destacado : "Sede Oficial Copa Mundial FIFA 2026";

        public static string ObtenerColorPaisSede(string? paisCodigo) =>
            (paisCodigo ?? string.Empty).Trim().ToUpperInvariant() switch
            {
                "CAN" => "#D80621",
                "MEX" => "#00843D",
                "USA" => "#0047AB",
                _ => "#C9971C"
            };

        public static string ObtenerCodigoCortoEquipo(string? equipo)
        {
            if (string.IsNullOrWhiteSpace(equipo)) return "FIFA";
            string limpio = equipo.Trim();
            if (limpio.StartsWith("Ganador", StringComparison.OrdinalIgnoreCase))
            {
                var parts = limpio.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                return parts.Length >= 2 ? parts[1].ToUpperInvariant() : "KO";
            }
            string norm = Normalizar(limpio).Replace(".", "").Replace(" ", "");
            return norm.Length >= 3 ? norm[..3].ToUpperInvariant() : norm.ToUpperInvariant();
        }
    }
}
