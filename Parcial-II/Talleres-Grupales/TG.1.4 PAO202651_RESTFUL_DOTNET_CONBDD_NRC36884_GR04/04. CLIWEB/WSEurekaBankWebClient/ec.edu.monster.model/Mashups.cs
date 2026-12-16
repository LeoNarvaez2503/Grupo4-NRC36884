using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using QRCoder;

namespace ec.edu.monster.model;

public sealed record Comercio(string Nombre, string Ruc, string Cuenta, string Direccion)
{
    public string Payload => $"EUREKA-QR|{Cuenta}|{Nombre}|{Ruc}";
    public override string ToString() => Nombre;
}

public sealed record Conversion(string Origen, string Destino, decimal Monto, decimal Tasa, decimal Total, string Fecha)
{
    public override string ToString()
    {
        string fuente = Origen == Destino ? "Paridad 1:1" : "Frankfurter";
        return $"{Monto:N2} {Origen} = {Total:N2} {Destino}\nTasa: {Tasa:G29} · Fecha: {Fecha} · {fuente}";
    }
}

public sealed record Comprobante(string Operacion, Comercio Comercio, string Origen, decimal Monto, double Saldo, string Fecha)
{
    public override string ToString() =>
        $"Operación {Operacion} · {Fecha}\n{Comercio.Nombre} (RUC {Comercio.Ruc})\n" +
        $"{Origen} → {Comercio.Cuenta}\nPago: {Monto:N2} USD · Saldo: {Saldo:N2} USD";
}

public static partial class Mashups
{
    private static readonly HttpClient Http = new();
    public static IReadOnlyList<string> Monedas { get; } =
        Array.AsReadOnly(new[] { "USD", "EUR", "GBP", "JPY", "CAD", "CHF", "MXN", "BRL" });

    public static IReadOnlyList<Comercio> Comercios { get; } = Array.AsReadOnly(new Comercio[]
    {
        new("Supermercado TuMonster", "1799999999001", "001-0002", "Av. Principal del Campus MU y Calle Central"),
        new("Cafetería Campus MU", "1799999999002", "001-0003", "Plaza de los Sustos, Edificio B"),
        new("Librería Monster Norte", "1799999999003", "002-0001", "Av. Amazonas y Naciones Unidas")
    });

    public static bool EsCuenta(string? cuenta) => cuenta is not null && FormatoCuenta().IsMatch(cuenta);

    public static Comercio LeerComercio(string? payload)
    {
        string[]? partes = payload?.Split('|', StringSplitOptions.TrimEntries);
        if (partes is not [var tipo, var cuenta, var nombre, var ruc] ||
            !tipo.Equals("EUREKA-QR", StringComparison.OrdinalIgnoreCase) || !EsCuenta(cuenta) || string.IsNullOrWhiteSpace(nombre) || nombre.Length > 100 ||
            nombre.Any(char.IsControl) || !FormatoRuc().IsMatch(ruc))
            throw new ArgumentException("Ingrese un QR válido con el formato EUREKA-QR|cuenta|nombre|ruc.");

        var registrado = Comercios.FirstOrDefault(c => c.Cuenta == cuenta);
        if (registrado != null && (registrado.Ruc != ruc || registrado.Nombre != nombre))
            throw new ArgumentException("El QR no coincide con los datos del comercio registrado.");

        return registrado ?? new Comercio(nombre, ruc, cuenta, "");
    }

    public static decimal LeerMonto(string? texto, bool pago = false)
    {
        if (!decimal.TryParse(texto?.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal monto) || monto <= 0 || monto >= 10_000_000_000m)
            throw new ArgumentException("Ingrese un monto positivo válido.");

        if (pago && decimal.Round(monto, 2) != monto)
            throw new ArgumentException("Ingrese un monto con hasta dos decimales.");
        return monto;
    }

    public static void ValidarPago(string origen, Comercio comercio)
    {
        if (!EsCuenta(origen))
            throw new ArgumentException("Ingrese una cuenta de origen válida.");
        if (origen == comercio.Cuenta)
            throw new ArgumentException("Las cuentas de origen y destino deben ser distintas.");
    }

    public static async Task<Conversion> ConvertirAsync(string origen, string destino, string? texto,
        CancellationToken cancellationToken = default)
    {
        if (!Monedas.Contains(origen) || !Monedas.Contains(destino))
            throw new ArgumentException("Seleccione dos monedas disponibles.");
        decimal monto = LeerMonto(texto);
        if (origen == destino)
            return new(origen, destino, monto, 1, decimal.Round(monto, 2, MidpointRounding.AwayFromZero),
                DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        using var consulta = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        consulta.CancelAfter(TimeSpan.FromSeconds(12));
        try
        {
            await using var respuesta = await Http.GetStreamAsync(
                $"https://api.frankfurter.dev/v2/rate/{origen}/{destino}", consulta.Token);
            using var documento = await JsonDocument.ParseAsync(respuesta, cancellationToken: consulta.Token);
            var datos = documento.RootElement;
            if (datos.ValueKind != JsonValueKind.Object ||
                !datos.TryGetProperty("rate", out var valor) || valor.ValueKind != JsonValueKind.Number ||
                !valor.TryGetDecimal(out decimal tasa) || tasa <= 0 ||
                !datos.TryGetProperty("date", out var fecha) || fecha.ValueKind != JsonValueKind.String ||
                !DateOnly.TryParseExact(fecha.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out _))
                throw new InvalidOperationException("Frankfurter no devolvió una tasa válida.");

            return new(origen, destino, monto, tasa,
                decimal.Round(monto * tasa, 2, MidpointRounding.AwayFromZero), fecha.GetString()!);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException ||
                                  ex is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new InvalidOperationException("No se pudo consultar la tasa en Frankfurter. Intente nuevamente.", ex);
        }
    }

    public static byte[] GenerarQr(string? payload)
    {
        string contenido = LeerComercio(payload).Payload;
        using var datos = QRCodeGenerator.GenerateQrCode(contenido, QRCodeGenerator.ECCLevel.M, forceUtf8: true,
            eciMode: QRCodeGenerator.EciMode.Utf8);
        using var qr = new PngByteQRCode(datos);
        return qr.GetGraphic(6);
    }

    public static string Html(string archivo)
    {
        using var recurso = typeof(Mashups).Assembly.GetManifestResourceStream($"ec.edu.monster.view.{archivo}")
            ?? throw new ArgumentException("Página del mashup no encontrada.");
        using var reader = new StreamReader(recurso, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    [GeneratedRegex(@"\A[0-9]{3}-[0-9]{4}\z")]
    private static partial Regex FormatoCuenta();

    [GeneratedRegex(@"\A[0-9]{13}\z")]
    private static partial Regex FormatoRuc();

}
