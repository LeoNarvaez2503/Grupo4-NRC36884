namespace ec.edu.monster.model
{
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

    public class RespuestaPagoQRBancoDto
    {
        public bool Exito { get; set; }
        public string NumeroOperacion { get; set; } = string.Empty;
        public string CuentaDebitada { get; set; } = string.Empty;
        public decimal SaldoAnterior { get; set; }
        public decimal SaldoActual { get; set; }
        public string Fecha { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;
    }

    public class OtorgarCreditoRestRequest
    {
        public string Cedula { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public int PlazoMeses { get; set; }
        public bool EsClienteComercializadora { get; set; } = true;
    }

    public class MovimientoRestRequest
    {
        public string Cedula { get; set; } = string.Empty;
        public string Tipo { get; set; } = "DEPOSITO";
        public decimal Monto { get; set; }
    }

    public class PagoQRBancoRestRequest
    {
        public string Cedula { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public string ReferenciaFactura { get; set; } = string.Empty;
        public string CodigoQR { get; set; } = string.Empty;
        public string Comercio { get; set; } = string.Empty;
    }
}
