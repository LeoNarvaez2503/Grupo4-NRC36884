using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using QRCoder;

namespace ec.edu.monster.model
{
    public static class MashupExternosModel
    {
        private sealed record CachedRate(decimal Tasa, string Fecha, DateTime Expira);
        private static readonly ConcurrentDictionary<string, CachedRate> Cache = new();
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(6) };

        private static readonly Dictionary<string, decimal> TasasUsdFallback = new(StringComparer.OrdinalIgnoreCase)
        {
            ["USD"] = 1.00m,
            ["EUR"] = 0.92m,
            ["MXN"] = 20.15m,
            ["CAD"] = 1.41m,
            ["GBP"] = 0.79m,
            ["JPY"] = 153.50m,
            ["BRL"] = 5.85m,
            ["CHF"] = 0.88m,
            ["COP"] = 4350.00m
        };

        public static ConversionDivisaDto ConvertirDivisa(string origen, string destino, decimal monto)
        {
            if (string.IsNullOrWhiteSpace(origen) || string.IsNullOrWhiteSpace(destino))
                return new ConversionDivisaDto { Exito = false, Mensaje = "Debe indicar moneda origen y destino." };
            if (monto <= 0)
                return new ConversionDivisaDto { Exito = false, Mensaje = "El monto a convertir debe ser mayor que cero." };

            string baseCur = origen.Trim().ToUpperInvariant();
            string quoteCur = destino.Trim().ToUpperInvariant();

            if (baseCur == quoteCur)
            {
                return new ConversionDivisaDto
                {
                    Exito = true,
                    Origen = baseCur,
                    Destino = quoteCur,
                    Tasa = 1.0000m,
                    MontoOriginal = Math.Round(monto, 2),
                    MontoConvertido = Math.Round(monto, 2),
                    Fecha = DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                    Fuente = "Paridad 1:1",
                    Mensaje = "Conversión directa."
                };
            }

            string key = $"{baseCur}->{quoteCur}";
            if (Cache.TryGetValue(key, out var cached) && cached.Expira > DateTime.UtcNow)
            {
                return new ConversionDivisaDto
                {
                    Exito = true,
                    Origen = baseCur,
                    Destino = quoteCur,
                    Tasa = cached.Tasa,
                    MontoOriginal = Math.Round(monto, 2),
                    MontoConvertido = Math.Round(monto * cached.Tasa, 2, MidpointRounding.AwayFromZero),
                    Fecha = cached.Fecha,
                    Fuente = "Frankfurter API v2 (Caché 5 min)",
                    Mensaje = "Tasa obtenida desde caché."
                };
            }

            try
            {
                string url = $"https://api.frankfurter.dev/v2/rate/{baseCur}/{quoteCur}";
                using var req = new HttpRequestMessage(HttpMethod.Get, url);
                req.Headers.Add("Accept", "application/json");
                using var resp = Http.Send(req);
                if (resp.IsSuccessStatusCode)
                {
                    string json = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("rate", out var rateEl))
                    {
                        decimal tasa = rateEl.GetDecimal();
                        string fechaStr = DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                        if (doc.RootElement.TryGetProperty("date", out var dateEl))
                        {
                            string rawDate = dateEl.GetString() ?? "";
                            if (DateTime.TryParseExact(rawDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                                fechaStr = dt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                        }
                        Cache[key] = new CachedRate(tasa, fechaStr, DateTime.UtcNow.AddMinutes(5));
                        return new ConversionDivisaDto
                        {
                            Exito = true,
                            Origen = baseCur,
                            Destino = quoteCur,
                            Tasa = tasa,
                            MontoOriginal = Math.Round(monto, 2),
                            MontoConvertido = Math.Round(monto * tasa, 2, MidpointRounding.AwayFromZero),
                            Fecha = fechaStr,
                            Fuente = "Frankfurter API v2 (En vivo)",
                            Mensaje = "Conversión exitosa en tiempo real."
                        };
                    }
                }
            }
            catch
            {
                // Continua a fallback si no hay conectividad o moneda no soportada en Frankfurter v2
            }

            if (TasasUsdFallback.TryGetValue(baseCur, out decimal usdToBase) &&
                TasasUsdFallback.TryGetValue(quoteCur, out decimal usdToQuote))
            {
                decimal tasaFallback = Math.Round(usdToQuote / usdToBase, 6);
                return new ConversionDivisaDto
                {
                    Exito = true,
                    Origen = baseCur,
                    Destino = quoteCur,
                    Tasa = tasaFallback,
                    MontoOriginal = Math.Round(monto, 2),
                    MontoConvertido = Math.Round(monto * tasaFallback, 2, MidpointRounding.AwayFromZero),
                    Fecha = DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                    Fuente = "Referencia Offline (Fallback)",
                    Mensaje = "Conversión con tasa de respaldo."
                };
            }

            return new ConversionDivisaDto
            {
                Exito = false,
                Origen = baseCur,
                Destino = quoteCur,
                Mensaje = $"No se pudo obtener tasa de cambio para {baseCur}/{quoteCur}."
            };
        }

        public static string GenerarImagenQRBase64(string payload)
        {
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
            using var png = new PngByteQRCode(data);
            byte[] bytes = png.GetGraphic(8);
            return Convert.ToBase64String(bytes);
        }
    }
}
