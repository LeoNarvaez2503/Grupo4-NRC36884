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
    }
    public class CarritoReservaDto
    {
        public string PartidoCodigo { get; set; } = string.Empty;
        public string PartidoNombre { get; set; } = string.Empty;
        public string EstadioNombre { get; set; } = string.Empty;
        public string FechaPartido { get; set; } = string.Empty;
        public string LocalidadCodigo { get; set; } = string.Empty;
        public string LocalidadNombre { get; set; } = string.Empty;
        public string AsientoCodigo { get; set; } = string.Empty;
        public decimal PrecioUnitario { get; set; }
        public string NombreOcupante { get; set; } = string.Empty;
        public string CedulaOcupante { get; set; } = string.Empty;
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
    }
}
