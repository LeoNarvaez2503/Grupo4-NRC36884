using Microsoft.AspNetCore.Mvc;
using ec.edu.monster.model;

namespace ec.edu.monster.controller
{
    [ApiController]
    [Route("api/fifa")]
    public class FifaRestController : ControllerBase
    {
        private readonly FifaBddModel _modelo = new();

        [HttpGet("partidos")]
        public IActionResult ListarPartidosDisponibles() => Ok(_modelo.ListarPartidosDisponibles());

        [HttpGet("partidos/{codigoPartido}")]
        public IActionResult ObtenerPartido(string codigoPartido)
        {
            var p = _modelo.ObtenerPartido(codigoPartido);
            return p == null ? NotFound(new { mensaje = "Partido no encontrado." }) : Ok(p);
        }

        [HttpGet("partidos/{codigoPartido}/localidades")]
        public IActionResult ListarLocalidadesDisponibles(string codigoPartido) =>
            Ok(_modelo.ListarLocalidadesDisponibles(codigoPartido));

        [HttpGet("partidos/{codigoPartido}/asientos")]
        public IActionResult ListarAsientosPartido(string codigoPartido) =>
            Ok(_modelo.ListarAsientosPartido(codigoPartido));

        [HttpPost("asientos/reservar")]
        public IActionResult ReservarAsientos([FromBody] ReservaAsientosRestRequest req) =>
            Ok(_modelo.ReservarAsientos(req.CodigoPartido, req.CodigosAsiento));

        [HttpPost("asientos/liberar")]
        public IActionResult LiberarAsientos([FromBody] string[] codigosAsiento) =>
            Ok(_modelo.LiberarAsientos(codigosAsiento));

        [HttpPost("disponibilidad/decrementar")]
        public IActionResult DecrementarDisponibilidad([FromBody] DecrementarDisponibilidadRestRequest req) =>
            Ok(_modelo.DecrementarDisponibilidad(req.CodigoPartido, req.CodigoLocalidad, req.Cantidad, req.CodigosAsiento));

        [HttpPost("partidos/sincronizar")]
        public IActionResult SincronizarPartido([FromBody] PartidoFifaDto partido) =>
            Ok(_modelo.SincronizarPartido(partido));

        [HttpDelete("partidos/{codigoPartido}")]
        public IActionResult EliminarPartidoFifa(string codigoPartido) =>
            Ok(_modelo.EliminarPartidoFifa(codigoPartido));
    }
}
