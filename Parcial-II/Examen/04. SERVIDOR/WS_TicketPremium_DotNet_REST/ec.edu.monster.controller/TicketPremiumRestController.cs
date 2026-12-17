using Microsoft.AspNetCore.Mvc;
using ec.edu.monster.model;

namespace ec.edu.monster.controller
{
    [ApiController]
    [Route("api")]
    public class TicketPremiumRestController : ControllerBase
    {
        private readonly TicketPremiumBddModel _modelo = new();

        // Auth
        [HttpPost("auth/login")]
        public IActionResult LoginCliente([FromBody] LoginRestRequest req) =>
            Ok(_modelo.LoginCliente(req.CedulaOEmail, req.Password));

        [HttpPost("auth/registro")]
        public IActionResult RegistrarCliente([FromBody] RegistroClienteRestRequest req) =>
            Ok(_modelo.RegistrarCliente(req.Cliente, req.Password));

        // Partidos, Localidades y Asientos
        [HttpGet("partidos")]
        public IActionResult ListarPartidosDisponibles() => Ok(_modelo.ListarPartidosDisponibles());

        [HttpGet("partidos/{codigoPartido}/localidades")]
        public IActionResult ListarLocalidadesPartido(string codigoPartido) => Ok(_modelo.ListarLocalidadesPartido(codigoPartido));

        [HttpGet("partidos/{codigoPartido}/asientos")]
        public IActionResult ListarAsientosPartido(string codigoPartido) => Ok(_modelo.ListarAsientosPartido(codigoPartido));

        [HttpGet("asientos/{codigoAsiento}/ocupante")]
        public IActionResult ObtenerDetalleOcupanteAsiento(string codigoAsiento) => Ok(_modelo.ObtenerDetalleOcupanteAsiento(codigoAsiento));

        [HttpPost("asientos/reservar")]
        public IActionResult ReservarAsientos([FromBody] ReservaAsientosClienteRestRequest req) =>
            Ok(_modelo.ReservarAsientos(req.CodigoPartido, req.CodigosAsiento, req.ClienteCedula));

        [HttpPost("asientos/liberar")]
        public IActionResult LiberarAsientos([FromBody] string[] codigosAsiento) => Ok(_modelo.LiberarAsientos(codigosAsiento));

        [HttpGet("carrito/{cedula}")]
        public IActionResult ObtenerCarritoCliente(string cedula) => Ok(_modelo.ObtenerCarritoCliente(cedula));

        // Credito, Compras y Reportes
        [HttpGet("credito/evaluar/{cedula}")]
        public IActionResult EvaluarCreditoDirecto(string cedula) => Ok(_modelo.EvaluarCreditoDirecto(cedula));

        [HttpGet("credito/simular")]
        public IActionResult SimularTablaAmortizacion([FromQuery] decimal monto, [FromQuery] int plazo) =>
            Ok(_modelo.SimularTablaAmortizacion(monto, plazo));

        [HttpPost("compras")]
        public IActionResult ProcesarCompra([FromBody] CompraSolicitudDto solicitud) => Ok(_modelo.ProcesarCompra(solicitud));

        [HttpGet("compras/cliente/{cedula}")]
        public IActionResult ListarComprasCliente(string cedula) => Ok(_modelo.ListarComprasCliente(cedula));

        [HttpGet("credito/cliente/{cedula}")]
        public IActionResult ConsultarCreditosCliente(string cedula) => Ok(_modelo.ConsultarCreditosCliente(cedula));

        [HttpGet("banco/cuenta/{cedula}")]
        public IActionResult ConsultarCuentaBancoCliente(string cedula) => Ok(_modelo.ConsultarCuentaBancoCliente(cedula));

        [HttpGet("reportes/ventas/{codigoPartido}")]
        public IActionResult ObtenerReporteVentasPartido(string codigoPartido) => Ok(_modelo.ObtenerReporteVentasPartido(codigoPartido));

        // CRUD Paises, Estadios, Localidades, Partidos, Clientes
        [HttpGet("paises")]
        public IActionResult ListarPaises() => Ok(_modelo.ListarPaises());

        [HttpPost("paises")]
        public IActionResult GuardarPais([FromBody] PaisDto pais) => Ok(_modelo.GuardarPais(pais));

        [HttpDelete("paises/{codigo}")]
        public IActionResult EliminarPais(string codigo) => Ok(_modelo.EliminarPais(codigo));

        [HttpGet("estadios")]
        public IActionResult ListarEstadios() => Ok(_modelo.ListarEstadios());

        [HttpPost("estadios")]
        public IActionResult GuardarEstadio([FromBody] EstadioDto estadio) => Ok(_modelo.GuardarEstadio(estadio));

        [HttpDelete("estadios/{codigo}")]
        public IActionResult EliminarEstadio(string codigo) => Ok(_modelo.EliminarEstadio(codigo));

        [HttpGet("localidades")]
        public IActionResult ListarLocalidades([FromQuery] string? estadioCodigo = null) => Ok(_modelo.ListarLocalidades(estadioCodigo));

        [HttpPost("localidades")]
        public IActionResult GuardarLocalidad([FromBody] LocalidadDto localidad) => Ok(_modelo.GuardarLocalidad(localidad));

        [HttpDelete("localidades/{codigo}")]
        public IActionResult EliminarLocalidad(string codigo) => Ok(_modelo.EliminarLocalidad(codigo));

        [HttpGet("admin/partidos")]
        public IActionResult ListarTodosPartidos() => Ok(_modelo.ListarTodosPartidos());

        [HttpPost("admin/partidos")]
        public IActionResult GuardarPartido([FromBody] PartidoCatalogoDto partido) => Ok(_modelo.GuardarPartido(partido));

        [HttpDelete("admin/partidos/{codigo}")]
        public IActionResult EliminarPartido(string codigo) => Ok(_modelo.EliminarPartido(codigo));

        [HttpGet("clientes")]
        public IActionResult ListarClientes() => Ok(_modelo.ListarClientes());

        [HttpPost("clientes")]
        public IActionResult GuardarClienteAdmin([FromBody] GuardarClienteAdminRestRequest req) =>
            Ok(_modelo.GuardarClienteAdmin(req.Cliente, req.Password));

        [HttpDelete("clientes/{cedula}")]
        public IActionResult EliminarCliente(string cedula) => Ok(_modelo.EliminarCliente(cedula));

        // Mashups
        [HttpGet("mashups/divisas")]
        public IActionResult ConvertirDivisa([FromQuery] string origen = "USD", [FromQuery] string destino = "EUR", [FromQuery] decimal monto = 100) =>
            Ok(_modelo.ConvertirDivisa(origen, destino, monto));

        [HttpGet("mashups/estadios-mapa")]
        public IActionResult ListarEstadiosMapa() => Ok(_modelo.ListarEstadiosMapa());

        [HttpPost("mashups/qr/generar")]
        public IActionResult GenerarCodigoQRPago([FromBody] GenerarQRRestRequest req) =>
            Ok(_modelo.GenerarCodigoQRPago(req.ClienteCedula, req.Comercio, req.Concepto, req.Monto, req.FacturaNumero));

        [HttpPost("mashups/qr/confirmar")]
        public IActionResult ConfirmarPagoQRIndependiente([FromBody] ConfirmarQRRestRequest req) =>
            Ok(_modelo.ConfirmarPagoQRIndependiente(req.CodigoQR, req.ClienteCedula));

        [HttpGet("mashups/qr/estado/{codigoQR}")]
        public IActionResult ConsultarEstadoQR(string codigoQR) => Ok(_modelo.ConsultarEstadoQR(codigoQR));

        [HttpGet("mashups/qr/historial")]
        public IActionResult ListarHistorialPagosQR([FromQuery] string? cedula = null) => Ok(_modelo.ListarHistorialPagosQR(cedula));
    }
}
