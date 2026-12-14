using ec.edu.monster.model;

namespace ec.edu.monster.controller
{
    public class AppControlador
    {
        private readonly TicketPremiumRestModel _modelo = new();
        public UsuarioSesionDto? SesionActual { get; private set; }
        public List<ItemCompraDto> Carrito { get; } = new();

        public string EndpointActual => _modelo.EndpointUrl;

        public void ConfigurarEndpoint(string url) => _modelo.EndpointUrl = url;

        public UsuarioSesionDto Login(string cedulaOEmail, string password)
        {
            var res = _modelo.LoginCliente(cedulaOEmail, password);
            if (res.Autenticado) SesionActual = res;
            return res;
        }

        public void Logout()
        {
            SesionActual = null;
            Carrito.Clear();
        }

        public RespuestaOperacionDto RegistrarCliente(ClienteDto c, string password) => _modelo.RegistrarCliente(c, password);
        public List<PartidoCatalogoDto> ListarPartidosDisponibles() => _modelo.ListarPartidosDisponibles();
        public List<LocalidadPartidoDto> ListarLocalidadesPartido(string cod) => _modelo.ListarLocalidadesPartido(cod);
        public List<AsientoMapaDto> ListarAsientosPartido(string cod) => _modelo.ListarAsientosPartido(cod);
        public DetalleOcupanteAsientoDto ObtenerDetalleOcupanteAsiento(string cod) => _modelo.ObtenerDetalleOcupanteAsiento(cod);
        public RespuestaOperacionDto ReservarAsientos(string partido, string[] asientos, string cedula) => _modelo.ReservarAsientos(partido, asientos, cedula);
        public RespuestaOperacionDto LiberarAsientos(string[] asientos) => _modelo.LiberarAsientos(asientos);
        public EvaluacionCreditoDto EvaluarCreditoDirecto(string cedula) => _modelo.EvaluarCreditoDirecto(cedula);
        public List<CuotaAmortizacionDto> SimularTablaAmortizacion(decimal monto, int plazo) => _modelo.SimularTablaAmortizacion(monto, plazo);
        public FacturaResultadoDto ProcesarCompra(string cedulaComprador, string metodoPago, int plazoMeses, string codigoQr = "") =>
            _modelo.ProcesarCompra(new CompraSolicitudDto
            {
                ClienteCedula = cedulaComprador,
                MetodoPago = metodoPago,
                PlazoMeses = plazoMeses,
                CodigoQR = codigoQr,
                Items = Carrito.ToList()
            });

        public List<BoletoCompradoDto> ListarComprasCliente(string cedula) => _modelo.ListarComprasCliente(cedula);
        public List<CreditoBancoDto> ConsultarCreditosCliente(string cedula) => _modelo.ConsultarCreditosCliente(cedula);
        public CuentaBancoDto ConsultarCuentaBancoCliente(string cedula) => _modelo.ConsultarCuentaBancoCliente(cedula);
        public ReporteVentasPartidoDto ObtenerReporteVentasPartido(string cod) => _modelo.ObtenerReporteVentasPartido(cod);

        public List<PaisDto> ListarPaises() => _modelo.ListarPaises();
        public RespuestaOperacionDto GuardarPais(PaisDto p) => _modelo.GuardarPais(p);
        public RespuestaOperacionDto EliminarPais(string c) => _modelo.EliminarPais(c);
        public List<EstadioDto> ListarEstadios() => _modelo.ListarEstadios();
        public RespuestaOperacionDto GuardarEstadio(EstadioDto e) => _modelo.GuardarEstadio(e);
        public RespuestaOperacionDto EliminarEstadio(string c) => _modelo.EliminarEstadio(c);
        public List<LocalidadDto> ListarLocalidades(string? est) => _modelo.ListarLocalidades(est);
        public RespuestaOperacionDto GuardarLocalidad(LocalidadDto l) => _modelo.GuardarLocalidad(l);
        public RespuestaOperacionDto EliminarLocalidad(string c) => _modelo.EliminarLocalidad(c);
        public List<PartidoCatalogoDto> ListarTodosPartidos() => _modelo.ListarTodosPartidos();
        public RespuestaOperacionDto GuardarPartido(PartidoCatalogoDto p) => _modelo.GuardarPartido(p);
        public RespuestaOperacionDto EliminarPartido(string c) => _modelo.EliminarPartido(c);
        public List<ClienteDto> ListarClientes() => _modelo.ListarClientes();
        public RespuestaOperacionDto GuardarClienteAdmin(ClienteDto c, string? p) => _modelo.GuardarClienteAdmin(c, p);
        public RespuestaOperacionDto EliminarCliente(string c) => _modelo.EliminarCliente(c);

        public ConversionDivisaDto ConvertirDivisa(string o, string d, decimal m) => _modelo.ConvertirDivisa(o, d, m);
        public List<EstadioMapaDto> ListarEstadiosMapa() => _modelo.ListarEstadiosMapa();
        public PagoQRDto GenerarCodigoQRPago(string ced, string com, string conc, decimal m, string? fac) => _modelo.GenerarCodigoQRPago(ced, com, conc, m, fac);
        public PagoQRDto ConfirmarPagoQRIndependiente(string qr, string ced) => _modelo.ConfirmarPagoQRIndependiente(qr, ced);
        public List<PagoQRDto> ListarHistorialPagosQR(string? ced) => _modelo.ListarHistorialPagosQR(ced);
    }
}
