using Microsoft.AspNetCore.Mvc;
using ec.edu.monster.model;

namespace ec.edu.monster.controller
{
    public class PartidosController : BaseWebController
    {
        private static readonly object CacheLock = new();
        private static List<PartidoCatalogoDto>? _partidosCache;
        private static DateTime _partidosCacheExpira = DateTime.MinValue;

        public static void InvalidarCache()
        {
            lock (CacheLock)
            {
                _partidosCache = null;
                _partidosCacheExpira = DateTime.MinValue;
            }
        }

        private List<PartidoCatalogoDto> ObtenerPartidosCacheados(bool forzar = false)
        {
            lock (CacheLock)
            {
                if (!forzar && _partidosCache != null && DateTime.UtcNow < _partidosCacheExpira)
                    return _partidosCache;
            }
            var lista = Soap.ListarPartidosDisponibles();
            lock (CacheLock)
            {
                _partidosCache = lista;
                _partidosCacheExpira = DateTime.UtcNow.AddSeconds(30);
            }
            return lista;
        }

        public IActionResult Index(string? q, string? pais, string? grupo)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            var partidos = ObtenerPartidosCacheados();
            if (!string.IsNullOrWhiteSpace(grupo) && grupo != GruposMundial.Todos)
                partidos = partidos.Where(p => p.Grupo.Equals(grupo, StringComparison.OrdinalIgnoreCase)).ToList();
            ViewBag.Grupo = grupo;
            if (!string.IsNullOrWhiteSpace(pais))
                partidos = partidos.Where(p => p.PaisCodigo.Equals(pais, StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrWhiteSpace(q))
            {
                partidos = partidos.Where(p =>
                    p.EquipoLocal.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    p.EquipoVisitante.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    p.EstadioNombre.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    p.Codigo.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            ViewBag.Q = q;
            ViewBag.Pais = pais;
            return View(partidos);
        }

        public IActionResult Asientos(string id)
        {
            if (RequiereLogin() is IActionResult redir) return redir;
            if (string.IsNullOrWhiteSpace(id)) return RedirectToAction("Index");

            var partido = ObtenerPartidosCacheados().FirstOrDefault(p => p.Codigo.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (partido == null) return RedirectToAction("Index");

            // Una sola llamada SOAP trae los 230 asientos y derivamos localidades disponibles sin roundtrip adicional
            var asientos = Soap.ListarAsientosPartido(partido.Codigo);
            var localidades = asientos
                .GroupBy(a => new { a.LocalidadCodigo, a.DescripcionLocalidad, a.Precio })
                .Select(g => new LocalidadPartidoDto
                {
                    Codigo = g.Key.LocalidadCodigo,
                    Descripcion = g.Key.DescripcionLocalidad,
                    PartidoCodigo = partido.Codigo,
                    Capacidad = g.Count(),
                    Disponibilidad = g.Count(x => x.Estado == "LIBRE"),
                    PrecioBase = g.Key.Precio
                })
                .Where(l => l.Disponibilidad > 0)
                .OrderBy(l => l.Codigo)
                .ToList();

            var vm = new AsientosPageVm
            {
                Partido = partido,
                Localidades = localidades,
                Asientos = asientos,
                Carrito = ObtenerCarrito()
            };
            return View(vm);
        }

        [HttpPost]
        public IActionResult AgregarCarrito([FromBody] List<CarritoItemWeb> nuevos)
        {
            var u = ObtenerUsuario();
            if (u == null || !u.Autenticado) return Unauthorized();
            if (nuevos == null || nuevos.Count == 0) return BadRequest(new { ok = false, msg = "Seleccione al menos un asiento." });

            string partidoCod = nuevos[0].PartidoCodigo;
            var codigos = nuevos.Select(x => x.AsientoCodigo).ToArray();
            var res = Soap.ReservarAsientos(partidoCod, codigos, u.Cedula);
            if (!res.Exito) return Json(new { ok = false, msg = res.Mensaje });

            var carrito = ObtenerCarrito();
            foreach (var it in nuevos)
            {
                if (!carrito.Any(c => c.AsientoCodigo == it.AsientoCodigo))
                {
                    if (string.IsNullOrWhiteSpace(it.NombreOcupante)) it.NombreOcupante = u.NombreCompleto;
                    if (string.IsNullOrWhiteSpace(it.CedulaOcupante)) it.CedulaOcupante = u.Cedula;
                    carrito.Add(it);
                }
            }
            GuardarCarrito(carrito);
            return Json(new { ok = true, msg = res.Mensaje, count = carrito.Count });
        }

        [HttpGet]
        public IActionResult DetalleOcupante(string codigoAsiento)
        {
            if (ObtenerUsuario()?.Autenticado != true) return Unauthorized();
            var det = Soap.ObtenerDetalleOcupanteAsiento(codigoAsiento);
            return Json(det);
        }
    }
}
