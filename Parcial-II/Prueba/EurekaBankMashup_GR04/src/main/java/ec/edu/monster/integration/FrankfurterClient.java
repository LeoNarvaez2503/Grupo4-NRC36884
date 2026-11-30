package ec.edu.monster.integration;

import ec.edu.monster.model.TasaCambio;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import java.math.BigDecimal;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.time.Duration;
import java.time.Instant;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;

/**
 * Cliente HTTP REST para consumir la API externa Frankfurter v2.
 * Ejemplo: https://api.frankfurter.dev/v2/rate/USD/EUR
 */
public class FrankfurterClient implements ExchangeRateProvider {

    public static final String DEFAULT_BASE_URL = "https://api.frankfurter.dev/v2/rate";
    private static final Duration CACHE_TTL = Duration.ofMinutes(5);

    private final HttpClient client;
    private final ObjectMapper mapper;
    private final String baseUrl;
    private final Map<String, CachedRate> cache = new ConcurrentHashMap<>();

    public FrankfurterClient() {
        this(DEFAULT_BASE_URL);
    }

    public FrankfurterClient(String baseUrl) {
        this.baseUrl = baseUrl.endsWith("/") ? baseUrl.substring(0, baseUrl.length() - 1) : baseUrl;
        this.client = HttpClient.newBuilder()
                .connectTimeout(Duration.ofSeconds(10))
                .build();
        this.mapper = new ObjectMapper();
    }

    @Override
    public TasaCambio obtenerTasaCambio(String origen, String destino) {
        String base = origen.toUpperCase();
        String quote = destino.toUpperCase();
        String cacheKey = base + "_" + quote;

        CachedRate cached = cache.get(cacheKey);
        if (cached != null && Instant.now().isBefore(cached.expiresAt)) {
            return cached.tasaCambio;
        }

        String url = baseUrl + "/" + base + "/" + quote;

        try {
            HttpRequest request = HttpRequest.newBuilder()
                    .uri(URI.create(url))
                    .header("Accept", "application/json")
                    .timeout(Duration.ofSeconds(15))
                    .GET()
                    .build();

            HttpResponse<String> response = client.send(
                    request,
                    HttpResponse.BodyHandlers.ofString()
            );

            if (response.statusCode() == 404 || response.statusCode() == 422 || response.statusCode() == 400) {
                throw new IllegalArgumentException(
                        "Moneda no admitida por el servicio Frankfurter (" + base + " -> " + quote + ")"
                );
            }

            if (response.statusCode() != 200) {
                throw new IllegalStateException(
                        "El servicio externo Frankfurter respondió con código HTTP " + response.statusCode()
                );
            }

            JsonNode json = mapper.readTree(response.body());
            JsonNode rateNode = json.get("rate");
            if (rateNode == null || rateNode.isNull()) {
                throw new IllegalStateException("Respuesta JSON inesperada del servicio Frankfurter");
            }

            BigDecimal rate = rateNode.decimalValue();
            String fecha = json.hasNonNull("date") ? json.get("date").asText() : "N/D";
            String baseResp = json.hasNonNull("base") ? json.get("base").asText() : base;
            String quoteResp = json.hasNonNull("quote") ? json.get("quote").asText() : quote;

            TasaCambio tasaCambio = new TasaCambio(baseResp, quoteResp, rate, fecha, "Frankfurter API");
            cache.put(cacheKey, new CachedRate(tasaCambio, Instant.now().plus(CACHE_TTL)));
            return tasaCambio;

        } catch (IllegalArgumentException e) {
            throw e;
        } catch (InterruptedException e) {
            Thread.currentThread().interrupt();
            throw new IllegalStateException("Consulta al servicio externo interrumpida", e);
        } catch (IllegalStateException e) {
            throw e;
        } catch (Exception e) {
            throw new IllegalStateException(
                    "El servicio externo de tasas de cambio (Frankfurter) no está disponible en este momento",
                    e
            );
        }
    }

    @Override
    public BigDecimal obtenerTasa(String origen, String destino) {
        return obtenerTasaCambio(origen, destino).getTasa();
    }

    private record CachedRate(TasaCambio tasaCambio, Instant expiresAt) {
    }
}
