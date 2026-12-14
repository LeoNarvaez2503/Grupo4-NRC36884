using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace ec.edu.monster.model
{
    public class RespuestaPagoQRBancoProxyDto
    {
        public bool Exito { get; set; }
        public string NumeroOperacion { get; set; } = string.Empty;
        public string CuentaDebitada { get; set; } = string.Empty;
        public decimal SaldoAnterior { get; set; }
        public decimal SaldoActual { get; set; }
        public string Fecha { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;
    }

    public class BancoRestClient
    {
        public static string BaseUrl { get; set; } = "http://localhost:5220/api/banco";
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

        public bool ProbarConexion(out string detalle)
        {
            try
            {
                var c = ConsultarCuentaCliente("1712345675");
                detalle = c.Encontrada ? $"Banco REST activo ({c.NumeroCuenta})" : "Banco REST activo";
                return true;
            }
            catch (Exception ex)
            {
                detalle = ex.Message;
                return false;
            }
        }

        public EvaluacionCreditoDto EvaluarSujetoCredito(string cedula, bool esCliente) =>
            GetJson<EvaluacionCreditoDto>($"credito/evaluar/{Uri.EscapeDataString(cedula)}?esCliente={(esCliente ? "true" : "false")}");

        public List<CuotaAmortizacionDto> SimularAmortizacion(decimal monto, int plazoMeses) =>
            GetJson<List<CuotaAmortizacionDto>>($"credito/simular?monto={monto.ToString(CultureInfo.InvariantCulture)}&plazo={plazoMeses}");

        public CreditoBancoDto OtorgarCreditoYAmortizar(string cedula, decimal monto, int plazoMeses, bool esCliente) =>
            PostJson<CreditoBancoDto>("credito/otorgar", new { Cedula = cedula, Monto = monto, PlazoMeses = plazoMeses, EsClienteComercializadora = esCliente });

        public List<CreditoBancoDto> ConsultarCreditosCliente(string cedula) =>
            GetJson<List<CreditoBancoDto>>($"credito/cliente/{Uri.EscapeDataString(cedula)}");

        public CuentaBancoDto ConsultarCuentaCliente(string cedula) =>
            GetJson<CuentaBancoDto>($"cuentas/{Uri.EscapeDataString(cedula)}");

        public RespuestaPagoQRBancoProxyDto ProcesarPagoQR(string cedula, decimal monto, string referenciaFactura, string codigoQR, string comercio) =>
            PostJson<RespuestaPagoQRBancoProxyDto>("pagos-qr", new { Cedula = cedula, Monto = monto, ReferenciaFactura = referenciaFactura, CodigoQR = codigoQR, Comercio = comercio });
    }
}
