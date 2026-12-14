using System.Text.Json;

namespace ec.edu.monster.model
{
    public class CarritoItemWeb
    {
        public string PartidoCodigo { get; set; } = string.Empty;
        public string PartidoNombre { get; set; } = string.Empty;
        public string EstadioNombre { get; set; } = string.Empty;
        public string FechaPartido { get; set; } = string.Empty;
        public string LocalidadCodigo { get; set; } = string.Empty;
        public string LocalidadNombre { get; set; } = string.Empty;
        public string AsientoCodigo { get; set; } = string.Empty;
        public decimal PrecioUnitario { get; set; }
        public string NombreOcupante { get; set; } = string.Empty;
        public string CedulaOcupante { get; set; } = string.Empty;
    }

    public class AsientosPageVm
    {
        public PartidoCatalogoDto Partido { get; set; } = new();
        public List<LocalidadPartidoDto> Localidades { get; set; } = new();
        public List<AsientoMapaDto> Asientos { get; set; } = new();
        public List<CarritoItemWeb> Carrito { get; set; } = new();
    }

    public class CarritoPageVm
    {
        public UsuarioSesionDto Usuario { get; set; } = new();
        public List<CarritoItemWeb> Items { get; set; } = new();
        public decimal Subtotal { get; set; }
        public FacturaResultadoDto? FacturaGenerada { get; set; }
        public string? ErrorMensaje { get; set; }
    }

    public class AdminPageVm
    {
        public string Tab { get; set; } = "partidos";
        public List<PaisDto> Paises { get; set; } = new();
        public List<EstadioDto> Estadios { get; set; } = new();
        public List<LocalidadDto> Localidades { get; set; } = new();
        public List<PartidoCatalogoDto> Partidos { get; set; } = new();
        public List<ClienteDto> Clientes { get; set; } = new();
        public ReporteVentasPartidoDto? Reporte { get; set; }
        public string? PartidoReporte { get; set; }
        public string? Mensaje { get; set; }
    }

    public class ComprasPageVm
    {
        public List<BoletoCompradoDto> Boletos { get; set; } = new();
        public List<CreditoBancoDto> Creditos { get; set; } = new();
        public CuentaBancoDto? CuentaBanco { get; set; }
    }

    public class PagoQRPageVm
    {
        public PagoQRDto? QrGenerado { get; set; }
        public PagoQRDto? Comprobante { get; set; }
        public List<PagoQRDto> Historial { get; set; } = new();
        public CuentaBancoDto? CuentaBanco { get; set; }
        public string? Error { get; set; }
    }

    public static class SessionExtensions
    {
        private static readonly JsonSerializerOptions Opts = new() { PropertyNameCaseInsensitive = true };

        public static void SetObj<T>(this ISession session, string key, T value) =>
            session.SetString(key, JsonSerializer.Serialize(value, Opts));

        public static T? GetObj<T>(this ISession session, string key)
        {
            string? s = session.GetString(key);
            return string.IsNullOrEmpty(s) ? default : JsonSerializer.Deserialize<T>(s, Opts);
        }
    }
}
