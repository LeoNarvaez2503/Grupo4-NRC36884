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

        public UsuarioSesionDto Login(string u, string p)
        {
            var r = _modelo.LoginCliente(u, p);
            if (r.Autenticado) SesionActual = r;
            return r;
        }

        public RespuestaOperacionDto RegistrarCliente(ClienteDto c, string password) =>
            _modelo.RegistrarCliente(c, password);

        public void Logout()
        {
            SesionActual = null;
            Carrito.Clear();
        }

        public List<PartidoCatalogoDto> ListarPartidosDisponibles() => _modelo.ListarPartidosDisponibles();
        public List<LocalidadPartidoDto> ListarLocalidadesPartido(string cod) => _modelo.ListarLocalidadesPartido(cod);
        public List<AsientoMapaDto> ListarAsientosPartido(string cod) => _modelo.ListarAsientosPartido(cod);
        public DetalleOcupanteAsientoDto ObtenerDetalleOcupanteAsiento(string cod) => _modelo.ObtenerDetalleOcupanteAsiento(cod);
        public RespuestaOperacionDto ReservarAsientos(string par, string[] asis, string ced) => _modelo.ReservarAsientos(par, asis, ced);
        public RespuestaOperacionDto LiberarAsientos(string[] asis) => _modelo.LiberarAsientos(asis);
        public void SincronizarCarritoDesdeServidor()
        {
            if (SesionActual == null || string.IsNullOrWhiteSpace(SesionActual.Cedula)) return;
            var remotos = _modelo.ObtenerCarritoCliente(SesionActual.Cedula);
            var localesPorAsiento = Carrito.ToDictionary(x => x.AsientoCodigo, StringComparer.OrdinalIgnoreCase);
            Carrito.Clear();
            foreach (var r in remotos)
            {
                if (localesPorAsiento.TryGetValue(r.AsientoCodigo, out var loc))
                {
                    if (!string.IsNullOrWhiteSpace(loc.NombreOcupante)) r.NombreOcupante = loc.NombreOcupante;
                    if (!string.IsNullOrWhiteSpace(loc.CedulaOcupante)) r.CedulaOcupante = loc.CedulaOcupante;
                }
                Carrito.Add(r);
            }
        }
        public EvaluacionCreditoDto EvaluarCreditoDirecto(string ced) => _modelo.EvaluarCreditoDirecto(ced);
        public List<CuotaAmortizacionDto> SimularTablaAmortizacion(decimal m, int p) => _modelo.SimularTablaAmortizacion(m, p);
        public FacturaResultadoDto ProcesarCompra(string cedula, string metodo, int plazo, string qr = "") =>
            _modelo.ProcesarCompra(new CompraSolicitudDto
            {
                ClienteCedula = cedula,
                MetodoPago = metodo,
                PlazoMeses = plazo,
                CodigoQR = qr,
                Items = Carrito.ToList()
            });

        public List<BoletoCompradoDto> ListarComprasCliente(string ced) => _modelo.ListarComprasCliente(ced);
        public List<CreditoBancoDto> ConsultarCreditosCliente(string ced) => _modelo.ConsultarCreditosCliente(ced);
        public CuentaBancoDto ConsultarCuentaBancoCliente(string ced) => _modelo.ConsultarCuentaBancoCliente(ced);
        public ReporteVentasPartidoDto ObtenerReporteVentasPartido(string cod) => _modelo.ObtenerReporteVentasPartido(cod);
        public List<PaisDto> ListarPaises() => _modelo.ListarPaises();
        public RespuestaOperacionDto GuardarPais(PaisDto p) => _modelo.GuardarPais(p);
        public RespuestaOperacionDto EliminarPais(string c) => _modelo.EliminarPais(c);
        public List<EstadioDto> ListarEstadios() => _modelo.ListarEstadios();
        public RespuestaOperacionDto GuardarEstadio(EstadioDto e) => _modelo.GuardarEstadio(e);
        public RespuestaOperacionDto EliminarEstadio(string c) => _modelo.EliminarEstadio(c);
        public List<LocalidadDto> ListarLocalidades(string? e) => _modelo.ListarLocalidades(e);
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
        public PagoQRDto ConsultarEstadoQR(string qr) => _modelo.ConsultarEstadoQR(qr);
        public List<PagoQRDto> ListarHistorialPagosQR(string? ced) => _modelo.ListarHistorialPagosQR(ced);
    }
}
