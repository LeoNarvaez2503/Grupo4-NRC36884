using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace ec.edu.monster.model
{
    public class UsuarioSesionDto
    {
        public bool Autenticado { get; set; }
        public string Cedula { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Rol { get; set; } = "CLIENTE";
        public string Genero { get; set; } = string.Empty;
        public string FechaNacimiento { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;
    }

    public class RespuestaOperacionDto
    {
        public bool Exito { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;
    }

    public class PaisDto
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Continente { get; set; } = string.Empty;
    }

    public class EstadioDto
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Ciudad { get; set; } = string.Empty;
        public int CapacidadTotal { get; set; }
        public string PaisCodigo { get; set; } = string.Empty;
        public string PaisNombre { get; set; } = string.Empty;
        public double Latitud { get; set; }
        public double Longitud { get; set; }
    }

    public class LocalidadDto
    {
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public int Capacidad { get; set; }
        public decimal PrecioBase { get; set; }
        public string EstadioCodigo { get; set; } = string.Empty;
        public string EstadioNombre { get; set; } = string.Empty;
    }

    public class PartidoCatalogoDto
    {
        public string Grupo => GruposMundial.Obtener(Codigo);
        public string Codigo { get; set; } = string.Empty;
        public string EquipoLocal { get; set; } = string.Empty;
        public string EquipoVisitante { get; set; } = string.Empty;
        public string FechaHora { get; set; } = string.Empty;
        public string FechaHoraIso { get; set; } = string.Empty;
        public string EstadioCodigo { get; set; } = string.Empty;
        public string EstadioNombre { get; set; } = string.Empty;
        public string Ciudad { get; set; } = string.Empty;
        public string PaisCodigo { get; set; } = string.Empty;
        public string PaisNombre { get; set; } = string.Empty;
        public int TotalDisponibles { get; set; }
        public string TituloPartido => $"{EquipoLocal} vs {EquipoVisitante}";
        public string DetallePartido => $"{Codigo} • {FechaHora} • {EstadioNombre} ({TotalDisponibles} disp.)";
        public string ImagenEstadioMaui => FifaVisualHelper.ObtenerImagenEstadioMaui(EstadioCodigo);
        public string BanderaSedeUrl => FifaVisualHelper.ObtenerBanderaSedeUrl(PaisCodigo, 40);
        public string? BanderaLocalUrl => FifaVisualHelper.ObtenerBanderaUrl(EquipoLocal, 80);
        public string? BanderaVisitanteUrl => FifaVisualHelper.ObtenerBanderaUrl(EquipoVisitante, 80);
        public bool TieneBanderaLocal => BanderaLocalUrl != null;
        public bool TieneBanderaVisitante => BanderaVisitanteUrl != null;
        public bool MostrarTrofeoLocal => !TieneBanderaLocal;
        public bool MostrarTrofeoVisitante => !TieneBanderaVisitante;
        public Color ColorSede => FifaVisualHelper.ObtenerColorSede(PaisCodigo);
        public string DisponiblesTexto => $"{TotalDisponibles} disp.";
        public string SedeLinea => $"🏟 {EstadioNombre} — {Ciudad} ({PaisCodigo})";
    }

    public class LocalidadPartidoDto
    {
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string PartidoCodigo { get; set; } = string.Empty;
        public int Capacidad { get; set; }
        public int Disponibilidad { get; set; }
        public decimal PrecioBase { get; set; }
    }

    public class AsientoMapaDto
    {
        public string Codigo { get; set; } = string.Empty;
        public string Fila { get; set; } = string.Empty;
        public int Numero { get; set; }
        public string Estado { get; set; } = "LIBRE";
        public string LocalidadCodigo { get; set; } = string.Empty;
        public string DescripcionLocalidad { get; set; } = string.Empty;
        public decimal Precio { get; set; }
        public string PartidoCodigo { get; set; } = string.Empty;
        public string FacturaNumero { get; set; } = string.Empty;
        public string ClienteComprador { get; set; } = string.Empty;
        public string NombreOcupante { get; set; } = string.Empty;
        public string CedulaOcupante { get; set; } = string.Empty;
        public string ResumenAsiento => $"{Fila}{Numero} — {DescripcionLocalidad} (${Precio:F2}) [{Estado}]";
    }

    public class DetalleOcupanteAsientoDto
    {
        public bool Encontrado { get; set; }
        public string AsientoCodigo { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string Partido { get; set; } = string.Empty;
        public string Localidad { get; set; } = string.Empty;
        public string FacturaNumero { get; set; } = string.Empty;
        public string FechaCompra { get; set; } = string.Empty;
        public string MetodoPago { get; set; } = string.Empty;
        public string CedulaComprador { get; set; } = string.Empty;
        public string ClienteComprador { get; set; } = string.Empty;
        public string NombreOcupante { get; set; } = string.Empty;
        public string CedulaOcupante { get; set; } = string.Empty;
        public decimal PrecioUnitario { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }

    public class ClienteDto
    {
        public string Cedula { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string FechaNacimiento { get; set; } = string.Empty;
        public string Genero { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Rol { get; set; } = "CLIENTE";
    }

    public class ItemCompraDto
    {
        public string PartidoCodigo { get; set; } = string.Empty;
        public string LocalidadCodigo { get; set; } = string.Empty;
        public string AsientoCodigo { get; set; } = string.Empty;
        public decimal PrecioUnitario { get; set; }
        public string NombreOcupante { get; set; } = string.Empty;
        public string CedulaOcupante { get; set; } = string.Empty;
        public string ResumenItem => $"{PartidoCodigo} • {AsientoCodigo} (${PrecioUnitario:F2}) — {NombreOcupante}";
    }

    public class CompraSolicitudDto
    {
        public string ClienteCedula { get; set; } = string.Empty;
        public string MetodoPago { get; set; } = "EFECTIVO";
        public int PlazoMeses { get; set; } = 6;
        public string CodigoQR { get; set; } = string.Empty;
        public List<ItemCompraDto> Items { get; set; } = new();
    }

    public class EvaluacionCreditoDto
    {
        public bool EsSujetoCredito { get; set; }
        public string Cedula { get; set; } = string.Empty;
        public string NombreCliente { get; set; } = string.Empty;
        public bool Regla1ClienteActivo { get; set; }
        public bool Regla2DepositoUltimoMes { get; set; }
        public bool Regla3EdadGenero { get; set; }
        public bool Regla4SinCreditoActivo { get; set; }
        public decimal PromedioDepositos3M { get; set; }
        public decimal PromedioRetiros3M { get; set; }
        public decimal MontoMaximoAprobado { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public string DetalleReglas { get; set; } = string.Empty;
    }

    public class CuotaAmortizacionDto
    {
        public int NumeroCuota { get; set; }
        public decimal ValorCuota { get; set; }
        public decimal InteresPagado { get; set; }
        public decimal CapitalPagado { get; set; }
        public decimal Saldo { get; set; }
        public string FechaPago { get; set; } = string.Empty;
        public string ResumenCuota => $"#{NumeroCuota} | Cuota: ${ValorCuota:F2} | Int: ${InteresPagado:F2} | Cap: ${CapitalPagado:F2} | Saldo: ${Saldo:F2}";
    }

    public class CreditoBancoDto
    {
        public bool Aprobado { get; set; }
        public int CreditoCodigo { get; set; }
        public string Cedula { get; set; } = string.Empty;
        public string NombreCliente { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public int PlazoMeses { get; set; }
        public decimal TasaAnual { get; set; }
        public decimal CuotaMensual { get; set; }
        public string FechaAprobacion { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;
        public List<CuotaAmortizacionDto> TablaAmortizacion { get; set; } = new();
    }

    public class MovimientoBancoDto
    {
        public int Codigo { get; set; }
        public string CuentaNumero { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public string Fecha { get; set; } = string.Empty;
    }

    public class CuentaBancoDto
    {
        public bool Encontrada { get; set; }
        public string Cedula { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string EstadoCliente { get; set; } = string.Empty;
        public string NumeroCuenta { get; set; } = string.Empty;
        public string TipoCuenta { get; set; } = string.Empty;
        public decimal Saldo { get; set; }
        public List<MovimientoBancoDto> Movimientos { get; set; } = new();
    }

    public class FacturaResultadoDto
    {
        public bool Exito { get; set; }
        public string NumeroFactura { get; set; } = string.Empty;
        public string Fecha { get; set; } = string.Empty;
        public string ClienteCedula { get; set; } = string.Empty;
        public string ClienteNombre { get; set; } = string.Empty;
        public string MetodoPago { get; set; } = string.Empty;
        public decimal Subtotal { get; set; }
        public decimal Descuento { get; set; }
        public decimal Iva { get; set; }
        public decimal Total { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public int CreditoCodigo { get; set; }
        public List<CuotaAmortizacionDto> TablaAmortizacion { get; set; } = new();
        public string CodigoQR { get; set; } = string.Empty;
        public string ImagenQRBase64 { get; set; } = string.Empty;
        public string NumeroOperacionBanco { get; set; } = string.Empty;
    }

    public class BoletoCompradoDto
    {
        public string FacturaNumero { get; set; } = string.Empty;
        public string FechaCompra { get; set; } = string.Empty;
        public string MetodoPago { get; set; } = string.Empty;
        public string Partido { get; set; } = string.Empty;
        public string FechaPartido { get; set; } = string.Empty;
        public string Estadio { get; set; } = string.Empty;
        public string Localidad { get; set; } = string.Empty;
        public string AsientoCodigo { get; set; } = string.Empty;
        public string NombreOcupante { get; set; } = string.Empty;
        public string CedulaOcupante { get; set; } = string.Empty;
        public decimal PrecioUnitario { get; set; }
        public decimal TotalFactura { get; set; }
        public string Resumen => $"{FacturaNumero} • {Partido} • {AsientoCodigo} (${PrecioUnitario:F2}) • Ocupante: {NombreOcupante}";
        public string SubtituloCompra => $"{Estadio} ({FechaPartido}) • {Localidad} • {MetodoPago}";
        public string PrecioTexto => $"${PrecioUnitario:F2}";
    }

    public class VentaLocalidadResumenDto
    {
        public string Localidad { get; set; } = string.Empty;
        public int Vendidos { get; set; }
        public decimal TotalRecaudado { get; set; }
    }

    public class ReporteVentasPartidoDto
    {
        public string PartidoCodigo { get; set; } = string.Empty;
        public string Partido { get; set; } = string.Empty;
        public string Fecha { get; set; } = string.Empty;
        public string Estadio { get; set; } = string.Empty;
        public int TotalVendidos { get; set; }
        public decimal TotalRecaudado { get; set; }
        public List<VentaLocalidadResumenDto> Detalles { get; set; } = new();
    }

    public class ConversionDivisaDto
    {
        public bool Exito { get; set; }
        public string Origen { get; set; } = "USD";
        public string Destino { get; set; } = "EUR";
        public decimal Tasa { get; set; }
        public decimal MontoOriginal { get; set; }
        public decimal MontoConvertido { get; set; }
        public string Fecha { get; set; } = string.Empty;
        public string Fuente { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;
    }

    public class EstadioMapaDto
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Ciudad { get; set; } = string.Empty;
        public string PaisCodigo { get; set; } = string.Empty;
        public string PaisNombre { get; set; } = string.Empty;
        public int CapacidadTotal { get; set; }
        public double Latitud { get; set; }
        public double Longitud { get; set; }
        public string ProximoPartido { get; set; } = string.Empty;
    }

    public class PagoQRDto
    {
        public bool Exito { get; set; }
        public int Codigo { get; set; }
        public string CodigoQR { get; set; } = string.Empty;
        public string FacturaNumero { get; set; } = string.Empty;
        public string ClienteCedula { get; set; } = string.Empty;
        public string Comercio { get; set; } = string.Empty;
        public string Concepto { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string Fecha { get; set; } = string.Empty;
        public string ImagenQRBase64 { get; set; } = string.Empty;
        public string NumeroOperacionBanco { get; set; } = string.Empty;
        public decimal SaldoRestanteBanco { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public string ResumenHistorial => $"{Fecha} • ${Monto:F2} [{Estado}] — {Comercio} ({CodigoQR})";
    }

    /// <summary>
    /// Capa Modelo (MVC Tradicional) de comunicación RESTful JSON con el Servidor API.
    /// </summary>
    public class TicketPremiumRestModel
    {
        public string EndpointUrl { get; set; } = ConfiguracionServidor.EndpointUrl;
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(2) };
        private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

        private T GetJson<T>(string relative)
        {
            string url = $"{EndpointUrl.TrimEnd('/')}/{relative.TrimStart('/')}";
            using var resp = Http.GetAsync(url).GetAwaiter().GetResult();
            resp.EnsureSuccessStatusCode();
            return resp.Content.ReadFromJsonAsync<T>(JsonOpts).GetAwaiter().GetResult()!;
        }

        private T PostJson<T>(string relative, object body)
        {
            string url = $"{EndpointUrl.TrimEnd('/')}/{relative.TrimStart('/')}";
            using var resp = Http.PostAsJsonAsync(url, body).GetAwaiter().GetResult();
            resp.EnsureSuccessStatusCode();
            return resp.Content.ReadFromJsonAsync<T>(JsonOpts).GetAwaiter().GetResult()!;
        }

        private T DeleteJson<T>(string relative)
        {
            string url = $"{EndpointUrl.TrimEnd('/')}/{relative.TrimStart('/')}";
            using var resp = Http.DeleteAsync(url).GetAwaiter().GetResult();
            resp.EnsureSuccessStatusCode();
            return resp.Content.ReadFromJsonAsync<T>(JsonOpts).GetAwaiter().GetResult()!;
        }

        public UsuarioSesionDto LoginCliente(string cedulaOEmail, string password) =>
            PostJson<UsuarioSesionDto>("auth/login", new { CedulaOEmail = cedulaOEmail, Password = password });

        public RespuestaOperacionDto RegistrarCliente(ClienteDto cliente, string password) =>
            PostJson<RespuestaOperacionDto>("auth/registro", new { Cliente = cliente, Password = password });

        public List<PartidoCatalogoDto> ListarPartidosDisponibles() => GetJson<List<PartidoCatalogoDto>>("partidos");
        public List<LocalidadPartidoDto> ListarLocalidadesPartido(string codigoPartido) => GetJson<List<LocalidadPartidoDto>>($"partidos/{Uri.EscapeDataString(codigoPartido)}/localidades");
        public List<AsientoMapaDto> ListarAsientosPartido(string codigoPartido) => GetJson<List<AsientoMapaDto>>($"partidos/{Uri.EscapeDataString(codigoPartido)}/asientos");
        public DetalleOcupanteAsientoDto ObtenerDetalleOcupanteAsiento(string codigoAsiento) => GetJson<DetalleOcupanteAsientoDto>($"asientos/{Uri.EscapeDataString(codigoAsiento)}/ocupante");
        public RespuestaOperacionDto ReservarAsientos(string codigoPartido, string[] codigosAsiento, string clienteCedula) =>
            PostJson<RespuestaOperacionDto>("asientos/reservar", new { CodigoPartido = codigoPartido, CodigosAsiento = codigosAsiento, ClienteCedula = clienteCedula });
        public RespuestaOperacionDto LiberarAsientos(string[] codigosAsiento) =>
            PostJson<RespuestaOperacionDto>("asientos/liberar", codigosAsiento);
        public List<ItemCompraDto> ObtenerCarritoCliente(string cedula) =>
            GetJson<List<ItemCompraDto>>($"carrito/{Uri.EscapeDataString(cedula)}");

        public EvaluacionCreditoDto EvaluarCreditoDirecto(string cedula) => GetJson<EvaluacionCreditoDto>($"credito/evaluar/{Uri.EscapeDataString(cedula)}");
        public List<CuotaAmortizacionDto> SimularTablaAmortizacion(decimal monto, int plazoMeses) =>
            GetJson<List<CuotaAmortizacionDto>>($"credito/simular?monto={monto.ToString(CultureInfo.InvariantCulture)}&plazo={plazoMeses}");
        public FacturaResultadoDto ProcesarCompra(CompraSolicitudDto solicitud) => PostJson<FacturaResultadoDto>("compras", solicitud);

        public List<BoletoCompradoDto> ListarComprasCliente(string cedula) => GetJson<List<BoletoCompradoDto>>($"compras/cliente/{Uri.EscapeDataString(cedula)}");
        public List<CreditoBancoDto> ConsultarCreditosCliente(string cedula) => GetJson<List<CreditoBancoDto>>($"credito/cliente/{Uri.EscapeDataString(cedula)}");
        public CuentaBancoDto ConsultarCuentaBancoCliente(string cedula) => GetJson<CuentaBancoDto>($"banco/cuenta/{Uri.EscapeDataString(cedula)}");
        public ReporteVentasPartidoDto ObtenerReporteVentasPartido(string codigoPartido) => GetJson<ReporteVentasPartidoDto>($"reportes/ventas/{Uri.EscapeDataString(codigoPartido)}");

        public List<PaisDto> ListarPaises() => GetJson<List<PaisDto>>("paises");
        public RespuestaOperacionDto GuardarPais(PaisDto pais) => PostJson<RespuestaOperacionDto>("paises", pais);
        public RespuestaOperacionDto EliminarPais(string codigo) => DeleteJson<RespuestaOperacionDto>($"paises/{Uri.EscapeDataString(codigo)}");

        public List<EstadioDto> ListarEstadios() => GetJson<List<EstadioDto>>("estadios");
        public RespuestaOperacionDto GuardarEstadio(EstadioDto estadio) => PostJson<RespuestaOperacionDto>("estadios", estadio);
        public RespuestaOperacionDto EliminarEstadio(string codigo) => DeleteJson<RespuestaOperacionDto>($"estadios/{Uri.EscapeDataString(codigo)}");

        public List<LocalidadDto> ListarLocalidades(string? estadioCodigo) =>
            GetJson<List<LocalidadDto>>(string.IsNullOrWhiteSpace(estadioCodigo) ? "localidades" : $"localidades?estadioCodigo={Uri.EscapeDataString(estadioCodigo)}");
        public RespuestaOperacionDto GuardarLocalidad(LocalidadDto localidad) => PostJson<RespuestaOperacionDto>("localidades", localidad);
        public RespuestaOperacionDto EliminarLocalidad(string codigo) => DeleteJson<RespuestaOperacionDto>($"localidades/{Uri.EscapeDataString(codigo)}");

        public List<PartidoCatalogoDto> ListarTodosPartidos() => GetJson<List<PartidoCatalogoDto>>("admin/partidos");
        public RespuestaOperacionDto GuardarPartido(PartidoCatalogoDto partido) => PostJson<RespuestaOperacionDto>("admin/partidos", partido);
        public RespuestaOperacionDto EliminarPartido(string codigo) => DeleteJson<RespuestaOperacionDto>($"admin/partidos/{Uri.EscapeDataString(codigo)}");

        public List<ClienteDto> ListarClientes() => GetJson<List<ClienteDto>>("clientes");
        public RespuestaOperacionDto GuardarClienteAdmin(ClienteDto cliente, string? password) =>
            PostJson<RespuestaOperacionDto>("clientes", new { Cliente = cliente, Password = password });
        public RespuestaOperacionDto EliminarCliente(string cedula) => DeleteJson<RespuestaOperacionDto>($"clientes/{Uri.EscapeDataString(cedula)}");

        public ConversionDivisaDto ConvertirDivisa(string origen, string destino, decimal monto) =>
            GetJson<ConversionDivisaDto>($"mashups/divisas?origen={Uri.EscapeDataString(origen)}&destino={Uri.EscapeDataString(destino)}&monto={monto.ToString(CultureInfo.InvariantCulture)}");
        public List<EstadioMapaDto> ListarEstadiosMapa() => GetJson<List<EstadioMapaDto>>("mashups/estadios-mapa");
        public PagoQRDto GenerarCodigoQRPago(string clienteCedula, string comercio, string concepto, decimal monto, string? facturaNumero) =>
            PostJson<PagoQRDto>("mashups/qr/generar", new { ClienteCedula = clienteCedula, Comercio = comercio, Concepto = concepto, Monto = monto, FacturaNumero = facturaNumero });
        public PagoQRDto ConfirmarPagoQRIndependiente(string codigoQR, string clienteCedula) =>
            PostJson<PagoQRDto>("mashups/qr/confirmar", new { CodigoQR = codigoQR, ClienteCedula = clienteCedula });
        public PagoQRDto ConsultarEstadoQR(string codigoQR) =>
            GetJson<PagoQRDto>($"mashups/qr/estado/{Uri.EscapeDataString(codigoQR)}");
        public List<PagoQRDto> ListarHistorialPagosQR(string? clienteCedula) =>
            GetJson<List<PagoQRDto>>(string.IsNullOrWhiteSpace(clienteCedula) ? "mashups/qr/historial" : $"mashups/qr/historial?cedula={Uri.EscapeDataString(clienteCedula)}");
    }
}
