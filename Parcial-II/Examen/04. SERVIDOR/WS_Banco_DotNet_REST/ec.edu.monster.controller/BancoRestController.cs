using Microsoft.AspNetCore.Mvc;
using ec.edu.monster.model;

namespace ec.edu.monster.controller
{
    [ApiController]
    [Route("api/banco")]
    public class BancoRestController : ControllerBase
    {
        private readonly BancoBddModel _modelo = new();

        [HttpGet("credito/evaluar/{cedula}")]
        public IActionResult EvaluarSujetoCredito(string cedula, [FromQuery] bool esCliente = true) =>
            Ok(_modelo.EvaluarSujetoCredito(cedula, esCliente));

        [HttpGet("credito/simular")]
        public IActionResult SimularAmortizacion([FromQuery] decimal monto, [FromQuery] int plazo) =>
            Ok(_modelo.SimularAmortizacion(monto, plazo));

        [HttpPost("credito/otorgar")]
        public IActionResult OtorgarCreditoYAmortizar([FromBody] OtorgarCreditoRestRequest req) =>
            Ok(_modelo.OtorgarCreditoYAmortizar(req.Cedula, req.Monto, req.PlazoMeses, req.EsClienteComercializadora));

        [HttpGet("credito/cliente/{cedula}")]
        public IActionResult ConsultarCreditosCliente(string cedula) =>
            Ok(_modelo.ConsultarCreditosCliente(cedula));

        [HttpGet("cuentas/{cedula}")]
        public IActionResult ConsultarCuentaCliente(string cedula) =>
            Ok(_modelo.ConsultarCuentaCliente(cedula));

        [HttpPost("movimientos")]
        public IActionResult RegistrarMovimientoBancario([FromBody] MovimientoRestRequest req) =>
            Ok(_modelo.RegistrarMovimientoBancario(req.Cedula, req.Tipo, req.Monto));

        [HttpPost("pagos-qr")]
        public IActionResult ProcesarPagoQR([FromBody] PagoQRBancoRestRequest req) =>
            Ok(_modelo.ProcesarPagoQR(req.Cedula, req.Monto, req.ReferenciaFactura, req.CodigoQR, req.Comercio));
    }
}
