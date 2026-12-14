using System.Net.Http.Json;
using System.Text.Json;

namespace ec.edu.monster.model
{
    public class PartidoFifaProxyDto
    {
        public string Codigo { get; set; } = string.Empty;
        public string EquipoLocal { get; set; } = string.Empty;
        public string EquipoVisitante { get; set; } = string.Empty;
        public string FechaHora { get; set; } = string.Empty;
        public string FechaHoraIso { get; set; } = string.Empty;
        public string EstadioCodigo { get; set; } = string.Empty;
        public int TotalDisponibles { get; set; }
    }

    public class LocalidadFifaProxyDto
    {
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string PartidoCodigo { get; set; } = string.Empty;
        public int Capacidad { get; set; }
        public int Disponibilidad { get; set; }
        public decimal PrecioBase { get; set; }
    }

    public class AsientoFifaProxyDto
    {
        public string CodigoAsiento { get; set; } = string.Empty;
        public string Fila { get; set; } = string.Empty;
        public int Numero { get; set; }
        public string Estado { get; set; } = "LIBRE";
        public string LocalidadPartidoCodigo { get; set; } = string.Empty;
        public string DescripcionLocalidad { get; set; } = string.Empty;
        public decimal PrecioBase { get; set; }
        public string TimestampReserva { get; set; } = string.Empty;
    }

    public class RespuestaFifaProxyDto
    {
        public bool Exito { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public int DisponibilidadRestante { get; set; }
    }

    public class FifaRestClient
    {
        public static string BaseUrl { get; set; } = "http://localhost:5210/api/fifa";
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(2) };
        private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

        private static T GetJson<T>(string relative)
        {
            string url = $"{BaseUrl.TrimEnd('/')}/{relative.TrimStart('/')}";
            using var resp = Http.GetAsync(url).GetAwaiter().GetResult();
            resp.EnsureSuccessStatusCode();
            return resp.Content.ReadFromJsonAsync<T>(JsonOpts).GetAwaiter().GetResult()!;
        }

        private static T PostJson<T>(string relative, object body)
        {
            string url = $"{BaseUrl.TrimEnd('/')}/{relative.TrimStart('/')}";
            using var resp = Http.PostAsJsonAsync(url, body).GetAwaiter().GetResult();
            resp.EnsureSuccessStatusCode();
            return resp.Content.ReadFromJsonAsync<T>(JsonOpts).GetAwaiter().GetResult()!;
        }

        private static T DeleteJson<T>(string relative)
        {
            string url = $"{BaseUrl.TrimEnd('/')}/{relative.TrimStart('/')}";
            using var resp = Http.DeleteAsync(url).GetAwaiter().GetResult();
            resp.EnsureSuccessStatusCode();
            return resp.Content.ReadFromJsonAsync<T>(JsonOpts).GetAwaiter().GetResult()!;
        }

        public bool ProbarConexion(out string detalle)
        {
            try
            {
                var lista = ListarPartidosDisponibles();
                detalle = $"FIFA REST activo ({lista.Count} partidos)";
                return true;
            }
            catch (Exception ex)
            {
                detalle = ex.Message;
                return false;
            }
        }

        public List<PartidoFifaProxyDto> ListarPartidosDisponibles() => GetJson<List<PartidoFifaProxyDto>>("partidos");
        public List<LocalidadFifaProxyDto> ListarLocalidadesDisponibles(string codigoPartido) => GetJson<List<LocalidadFifaProxyDto>>($"partidos/{Uri.EscapeDataString(codigoPartido)}/localidades");
        public List<AsientoFifaProxyDto> ListarAsientosPartido(string codigoPartido) => GetJson<List<AsientoFifaProxyDto>>($"partidos/{Uri.EscapeDataString(codigoPartido)}/asientos");
        public RespuestaFifaProxyDto ReservarAsientos(string codigoPartido, string[] codigosAsiento) =>
            PostJson<RespuestaFifaProxyDto>("asientos/reservar", new { CodigoPartido = codigoPartido, CodigosAsiento = codigosAsiento });
        public RespuestaFifaProxyDto LiberarAsientos(string[] codigosAsiento) =>
            PostJson<RespuestaFifaProxyDto>("asientos/liberar", codigosAsiento);
        public RespuestaFifaProxyDto DecrementarDisponibilidad(string codigoPartido, string codigoLocalidad, int cantidad, string[] codigosAsiento) =>
            PostJson<RespuestaFifaProxyDto>("disponibilidad/decrementar", new { CodigoPartido = codigoPartido, CodigoLocalidad = codigoLocalidad, Cantidad = cantidad, CodigosAsiento = codigosAsiento });
        public RespuestaFifaProxyDto SincronizarPartido(PartidoFifaProxyDto partido) =>
            PostJson<RespuestaFifaProxyDto>("partidos/sincronizar", partido);
        public RespuestaFifaProxyDto EliminarPartidoFifa(string codigoPartido) =>
            DeleteJson<RespuestaFifaProxyDto>($"partidos/{Uri.EscapeDataString(codigoPartido)}");
    }
}
