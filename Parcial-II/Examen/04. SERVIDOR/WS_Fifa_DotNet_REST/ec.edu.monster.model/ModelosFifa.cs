namespace ec.edu.monster.model
{
    public class PartidoFifaDto
    {
        public string Codigo { get; set; } = string.Empty;
        public string EquipoLocal { get; set; } = string.Empty;
        public string EquipoVisitante { get; set; } = string.Empty;
        public string FechaHora { get; set; } = string.Empty;
        public string FechaHoraIso { get; set; } = string.Empty;
        public string EstadioCodigo { get; set; } = string.Empty;
        public int TotalDisponibles { get; set; }
    }

    public class LocalidadFifaDto
    {
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string PartidoCodigo { get; set; } = string.Empty;
        public int Capacidad { get; set; }
        public int Disponibilidad { get; set; }
        public decimal PrecioBase { get; set; }
    }

    public class AsientoFifaDto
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

    public class RespuestaFifaDto
    {
        public bool Exito { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public int DisponibilidadRestante { get; set; }
    }

    public class ReservaAsientosRestRequest
    {
        public string CodigoPartido { get; set; } = string.Empty;
        public string[] CodigosAsiento { get; set; } = Array.Empty<string>();
    }

    public class DecrementarDisponibilidadRestRequest
    {
        public string CodigoPartido { get; set; } = string.Empty;
        public string CodigoLocalidad { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public string[] CodigosAsiento { get; set; } = Array.Empty<string>();
    }
}
