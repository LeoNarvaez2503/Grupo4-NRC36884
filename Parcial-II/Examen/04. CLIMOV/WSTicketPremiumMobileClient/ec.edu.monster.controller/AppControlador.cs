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

        public Task<UsuarioSesionDto> LoginAsync(string u, string p) => Task.Run(() =>
        {
            var r = _modelo.LoginCliente(u, p);
            if (r.Autenticado) SesionActual = r;
            return r;
        });

        public Task<RespuestaOperacionDto> RegistrarClienteAsync(ClienteDto c, string password) =>
            Task.Run(() => _modelo.RegistrarCliente(c, password));

        public void Logout()
        {
            SesionActual = null;
            Carrito.Clear();
        }

        public Task<List<PartidoCatalogoDto>> ListarPartidosAsync() => Task.Run(() => _modelo.ListarPartidosDisponibles());
        public Task<List<AsientoMapaDto>> ListarAsientosAsync(string cod) => Task.Run(() => _modelo.ListarAsientosPartido(cod));
        public Task<DetalleOcupanteAsientoDto> InspeccionarAsientoAsync(string cod) => Task.Run(() => _modelo.ObtenerDetalleOcupanteAsiento(cod));
        public Task<RespuestaOperacionDto> ReservarAsientosAsync(string par, string[] asis, string ced) => Task.Run(() => _modelo.ReservarAsientos(par, asis, ced));
        public Task<RespuestaOperacionDto> LiberarAsientosAsync(string[] asis) => Task.Run(() => _modelo.LiberarAsientos(asis));
        public Task SincronizarCarritoAsync() => Task.Run(() =>
        {
            if (SesionActual == null || string.IsNullOrWhiteSpace(SesionActual.Cedula)) return;
            var remotos = _modelo.ObtenerCarritoCliente(SesionActual.Cedula);
            var mapLocal = Carrito.ToDictionary(x => x.AsientoCodigo, StringComparer.OrdinalIgnoreCase);
            Carrito.Clear();
            foreach (var r in remotos)
            {
                if (mapLocal.TryGetValue(r.AsientoCodigo, out var loc))
                {
                    if (!string.IsNullOrWhiteSpace(loc.NombreOcupante)) r.NombreOcupante = loc.NombreOcupante;
                    if (!string.IsNullOrWhiteSpace(loc.CedulaOcupante)) r.CedulaOcupante = loc.CedulaOcupante;
                }
                Carrito.Add(r);
            }
        });
        public Task<EvaluacionCreditoDto> EvaluarCreditoAsync(string ced) => Task.Run(() => _modelo.EvaluarCreditoDirecto(ced));
        public Task<List<CuotaAmortizacionDto>> SimularAmortizacionAsync(decimal m, int p) => Task.Run(() => _modelo.SimularTablaAmortizacion(m, p));
        public Task<FacturaResultadoDto> ProcesarCompraAsync(string ced, string met, int plazo, string qr = "") =>
            Task.Run(() => _modelo.ProcesarCompra(new CompraSolicitudDto
            {
                ClienteCedula = ced,
                MetodoPago = met,
                PlazoMeses = plazo,
                CodigoQR = qr,
                Items = Carrito.ToList()
            }));

        public Task<List<BoletoCompradoDto>> ListarComprasAsync(string ced) => Task.Run(() => _modelo.ListarComprasCliente(ced));
        public Task<List<CreditoBancoDto>> ConsultarCreditosAsync(string ced) => Task.Run(() => _modelo.ConsultarCreditosCliente(ced));
        public Task<CuentaBancoDto> ConsultarCuentaBancoAsync(string ced) => Task.Run(() => _modelo.ConsultarCuentaBancoCliente(ced));

        public Task<ConversionDivisaDto> ConvertirDivisaAsync(string o, string d, decimal m) => Task.Run(() => _modelo.ConvertirDivisa(o, d, m));
        public Task<List<EstadioMapaDto>> ListarEstadiosMapaAsync() => Task.Run(() => _modelo.ListarEstadiosMapa());
        public Task<PagoQRDto> GenerarQRAsync(string ced, string comercio, string concepto, decimal m) =>
            Task.Run(() => _modelo.GenerarCodigoQRPago(ced, comercio, concepto, m, null));
        public Task<PagoQRDto> ConfirmarQRAsync(string qr, string ced) => Task.Run(() => _modelo.ConfirmarPagoQRIndependiente(qr, ced));
        public Task<PagoQRDto> ConsultarEstadoQRAsync(string qr) => Task.Run(() => _modelo.ConsultarEstadoQR(qr));
        public Task<List<PagoQRDto>> ListarHistorialQRAsync(string? ced) => Task.Run(() => _modelo.ListarHistorialPagosQR(ced));

        // Admin CRUD & Reporte Ventas
        public Task<ReporteVentasPartidoDto> ObtenerReporteVentasAsync(string cod) => Task.Run(() => _modelo.ObtenerReporteVentasPartido(cod));
        public Task<List<PaisDto>> ListarPaisesAsync() => Task.Run(() => _modelo.ListarPaises());
        public Task<RespuestaOperacionDto> GuardarPaisAsync(PaisDto p) => Task.Run(() => _modelo.GuardarPais(p));
        public Task<RespuestaOperacionDto> EliminarPaisAsync(string c) => Task.Run(() => _modelo.EliminarPais(c));
        public Task<List<EstadioDto>> ListarEstadiosAsync() => Task.Run(() => _modelo.ListarEstadios());
        public Task<RespuestaOperacionDto> GuardarEstadioAsync(EstadioDto e) => Task.Run(() => _modelo.GuardarEstadio(e));
        public Task<RespuestaOperacionDto> EliminarEstadioAsync(string c) => Task.Run(() => _modelo.EliminarEstadio(c));
        public Task<List<LocalidadDto>> ListarLocalidadesAsync(string? est) => Task.Run(() => _modelo.ListarLocalidades(est));
        public Task<RespuestaOperacionDto> GuardarLocalidadAsync(LocalidadDto l) => Task.Run(() => _modelo.GuardarLocalidad(l));
        public Task<RespuestaOperacionDto> EliminarLocalidadAsync(string c) => Task.Run(() => _modelo.EliminarLocalidad(c));
        public Task<List<PartidoCatalogoDto>> ListarTodosPartidosAsync() => Task.Run(() => _modelo.ListarTodosPartidos());
        public Task<RespuestaOperacionDto> GuardarPartidoAsync(PartidoCatalogoDto p) => Task.Run(() => _modelo.GuardarPartido(p));
        public Task<RespuestaOperacionDto> EliminarPartidoAsync(string c) => Task.Run(() => _modelo.EliminarPartido(c));
        public Task<List<ClienteDto>> ListarClientesAsync() => Task.Run(() => _modelo.ListarClientes());
        public Task<RespuestaOperacionDto> GuardarClienteAdminAsync(ClienteDto c, string? pwd) => Task.Run(() => _modelo.GuardarClienteAdmin(c, pwd));
        public Task<RespuestaOperacionDto> EliminarClienteAsync(string ced) => Task.Run(() => _modelo.EliminarCliente(ced));
    }
}
