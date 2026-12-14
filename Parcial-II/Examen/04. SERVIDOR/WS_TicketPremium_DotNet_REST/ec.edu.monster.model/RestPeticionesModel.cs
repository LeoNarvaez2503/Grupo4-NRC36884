namespace ec.edu.monster.model
{
    public class LoginRestRequest
    {
        public string CedulaOEmail { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class RegistroClienteRestRequest
    {
        public ClienteDto Cliente { get; set; } = new();
        public string Password { get; set; } = string.Empty;
    }

    public class ReservaAsientosClienteRestRequest
    {
        public string CodigoPartido { get; set; } = string.Empty;
        public string[] CodigosAsiento { get; set; } = Array.Empty<string>();
        public string ClienteCedula { get; set; } = string.Empty;
    }

    public class GuardarClienteAdminRestRequest
    {
        public ClienteDto Cliente { get; set; } = new();
        public string? Password { get; set; }
    }

    public class GenerarQRRestRequest
    {
        public string ClienteCedula { get; set; } = string.Empty;
        public string Comercio { get; set; } = string.Empty;
        public string Concepto { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public string? FacturaNumero { get; set; }
    }

    public class ConfirmarQRRestRequest
    {
        public string CodigoQR { get; set; } = string.Empty;
        public string ClienteCedula { get; set; } = string.Empty;
    }
}
