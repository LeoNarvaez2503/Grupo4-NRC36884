package ec.edu.monster.cliweb.mashup;

import com.google.gson.JsonObject;
import com.google.gson.JsonParser;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.time.Duration;
import java.time.Instant;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;

/**
 * Cliente HTTP REST para consumir la API externa Frankfurter v2 con caché de 5 minutos.
 */
public class FrankfurterClient {

    private static final String BASE_URL = "https://api.frankfurter.dev/v2/rate";
    private static final Duration CACHE_TTL = Duration.ofMinutes(5);

    private final HttpClient client = HttpClient.newBuilder()
            .version(HttpClient.Version.HTTP_1_1)
            .connectTimeout(Duration.ofSeconds(5))
            .build();
    private final Map<String, CachedRate> cache = new ConcurrentHashMap<>();

    public TasaCambioModel convertir(String origen, String destino, BigDecimal monto) {
        if (origen == null || destino == null || origen.isBlank() || destino.isBlank()) {
            throw new IllegalArgumentException("Debe seleccionar moneda de origen y destino.");
        }
        if (monto == null || monto.compareTo(BigDecimal.ZERO) <= 0) {
            throw new IllegalArgumentException("El monto a convertir debe ser mayor que cero.");
        }

        String base = origen.trim().toUpperCase();
        String quote = destino.trim().toUpperCase();

        if (base.equals(quote)) {
            TasaCambioModel res = new TasaCambioModel();
            res.setOrigen(base);
            res.setDestino(quote);
            res.setTasa(BigDecimal.ONE);
            res.setFecha(java.time.LocalDate.now().toString());
            res.setFuente("Paridad 1:1");
            res.setMontoOriginal(monto.setScale(2, RoundingMode.HALF_UP));
            res.setMontoConvertido(monto.setScale(2, RoundingMode.HALF_UP));
            return res;
        }

        TasaCambioModel tasaModel = obtenerTasa(base, quote);
        TasaCambioModel resultado = new TasaCambioModel();
        resultado.setOrigen(tasaModel.getOrigen());
        resultado.setDestino(tasaModel.getDestino());
        resultado.setTasa(tasaModel.getTasa());
        resultado.setFecha(tasaModel.getFecha());
        resultado.setFuente(tasaModel.getFuente());
        resultado.setMontoOriginal(monto.setScale(2, RoundingMode.HALF_UP));
        resultado.setMontoConvertido(monto.multiply(tasaModel.getTasa()).setScale(2, RoundingMode.HALF_UP));
        return resultado;
    }

    public TasaCambioModel obtenerTasa(String base, String quote) {
        String key = base + "_" + quote;
        CachedRate cached = cache.get(key);
        if (cached != null && Instant.now().isBefore(cached.expiresAt)) {
            return cached.model;
        }

        try {
            System.setProperty("java.net.preferIPv4Stack", "true");
            HttpRequest request = HttpRequest.newBuilder()
                    .uri(URI.create(BASE_URL + "/" + base + "/" + quote))
                    .header("Accept", "application/json")
                    .timeout(Duration.ofSeconds(8))
                    .GET()
                    .build();

            HttpResponse<String> response = client.send(request, HttpResponse.BodyHandlers.ofString());
            if (response.statusCode() != 200) {
                throw new IllegalStateException("Frankfurter API respondió HTTP " + response.statusCode());
            }

            JsonObject json = JsonParser.parseString(response.body()).getAsJsonObject();
            if (!json.has("rate") || json.get("rate").isJsonNull()) {
                throw new IllegalStateException("Respuesta JSON inesperada de Frankfurter API.");
            }

            TasaCambioModel model = new TasaCambioModel();
            model.setOrigen(json.has("base") ? json.get("base").getAsString() : base);
            model.setDestino(json.has("quote") ? json.get("quote").getAsString() : quote);
            model.setTasa(json.get("rate").getAsBigDecimal());
            model.setFecha(json.has("date") ? json.get("date").getAsString() : "N/D");
            model.setFuente("Frankfurter API v2");

            cache.put(key, new CachedRate(model, Instant.now().plus(CACHE_TTL)));
            return model;
        } catch (InterruptedException e) {
            Thread.currentThread().interrupt();
            throw new IllegalStateException("Consulta a Frankfurter interrumpida.", e);
        } catch (Exception e) {
            throw new IllegalStateException("No se pudo consultar Frankfurter API: " + e.getMessage(), e);
        }
    }

    private record CachedRate(TasaCambioModel model, Instant expiresAt) {
    }
}
