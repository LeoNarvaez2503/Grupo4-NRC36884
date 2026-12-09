package ec.edu.monster.cliesc.mashup;

import com.google.gson.JsonArray;
import com.google.gson.JsonElement;
import com.google.gson.JsonObject;
import com.google.gson.JsonParser;
import com.google.zxing.BarcodeFormat;
import com.google.zxing.BinaryBitmap;
import com.google.zxing.EncodeHintType;
import com.google.zxing.MultiFormatReader;
import com.google.zxing.MultiFormatWriter;
import com.google.zxing.Result;
import com.google.zxing.client.j2se.BufferedImageLuminanceSource;
import com.google.zxing.client.j2se.MatrixToImageWriter;
import com.google.zxing.common.BitMatrix;
import com.google.zxing.common.HybridBinarizer;
import java.awt.image.BufferedImage;
import java.io.File;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.time.Duration;
import java.time.Instant;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;
import javax.imageio.ImageIO;

/**
 * Servicio compartido de Mashup para el cliente de escritorio:
 * 1) Frankfurter API v2 (conversión de divisas con caché de 5 min)
 * 2) ZXing (generación y decodificación de códigos QR)
 * 3) OSRM (cálculo de rutas alternativas hacia agencias)
 */
public final class MashupService {

    private static final String FRANKFURTER_URL = "https://api.frankfurter.dev/v2/rate";
    private static final Duration CACHE_TTL = Duration.ofMinutes(5);
    private static final HttpClient HTTP = HttpClient.newBuilder()
            .version(HttpClient.Version.HTTP_1_1)
            .connectTimeout(Duration.ofSeconds(6))
            .build();
    private static final Map<String, CachedRate> CACHE_TASAS = new ConcurrentHashMap<>();

    private MashupService() {
    }

    public static class TasaResultado {
        public final String origen;
        public final String destino;
        public final BigDecimal tasa;
        public final String fecha;
        public final String fuente;
        public final BigDecimal montoOriginal;
        public final BigDecimal montoConvertido;

        public TasaResultado(String origen, String destino, BigDecimal tasa, String fecha,
                String fuente, BigDecimal montoOriginal, BigDecimal montoConvertido) {
            this.origen = origen;
            this.destino = destino;
            this.tasa = tasa;
            this.fecha = fecha;
            this.fuente = fuente;
            this.montoOriginal = montoOriginal;
            this.montoConvertido = montoConvertido;
        }
    }

    public static class ComercioQR {
        public final String nombre;
        public final String ruc;
        public final String numeroCuenta;
        public final String direccion;

        public ComercioQR(String nombre, String ruc, String numeroCuenta, String direccion) {
            this.nombre = nombre;
            this.ruc = ruc;
            this.numeroCuenta = numeroCuenta;
            this.direccion = direccion;
        }

        public String getPayload() {
            return "EUREKA-QR|" + numeroCuenta + "|" + nombre + "|" + ruc;
        }

        @Override
        public String toString() {
            return nombre + " (" + numeroCuenta + ")";
        }
    }

    public static class Agencia {
        public final String codigo;
        public final String nombre;
        public final String direccion;
        public final String ciudad;
        public final String telefono;
        public final double lat;
        public final double lng;
        public final String horario;
        public final String servicios;

        public Agencia(String codigo, String nombre, String direccion, String ciudad, String telefono,
                double lat, double lng, String horario, String servicios) {
            this.codigo = codigo;
            this.nombre = nombre;
            this.direccion = direccion;
            this.ciudad = ciudad;
            this.telefono = telefono;
            this.lat = lat;
            this.lng = lng;
            this.horario = horario;
            this.servicios = servicios;
        }

        @Override
        public String toString() {
            return nombre + " - " + ciudad;
        }
    }

    public static class RutaOSRM {
        public final int indice;
        public final double distanciaKm;
        public final int duracionMin;
        public final double distanciaMetros;
        public final double duracionSegundos;
        public final List<double[]> puntos;
        public final List<String> instrucciones;

        public RutaOSRM(int indice, double distanciaMetros, double duracionSegundos,
                List<double[]> puntos, List<String> instrucciones) {
            this.indice = indice;
            this.distanciaMetros = distanciaMetros;
            this.duracionSegundos = duracionSegundos;
            this.distanciaKm = distanciaMetros / 1000.0;
            this.duracionMin = Math.max(1, (int) Math.round(duracionSegundos / 60.0));
            this.puntos = puntos;
            this.instrucciones = instrucciones;
        }

        @Override
        public String toString() {
            return String.format(Locale.US, "Ruta %d — %.2f km | %d min", indice + 1, distanciaKm, duracionMin);
        }
    }

    public static List<ComercioQR> catalogoComercios() {
        return List.of(
                new ComercioQR("Supermercado TuMonster", "1799999999001", "001-0002", "Av. Principal del Campus MU"),
                new ComercioQR("Cafetería Campus MU", "1799999999002", "001-0003", "Plaza de los Sustos, Edificio B"),
                new ComercioQR("Librería Monster Norte", "1799999999003", "002-0001", "Av. Amazonas y Naciones Unidas")
        );
    }

    public static ComercioQR parsearPayloadQR(String payload) {
        if (payload == null || payload.isBlank()) return null;
        String[] p = payload.trim().split("\\|");
        if (p.length >= 2 && "EUREKA-QR".equalsIgnoreCase(p[0].trim())) {
            String cta = p[1].trim();
            for (ComercioQR c : catalogoComercios()) {
                if (c.numeroCuenta.equals(cta)) return c;
            }
            String nom = p.length >= 3 ? p[2].trim() : "Comercio Afiliado";
            String ruc = p.length >= 4 ? p[3].trim() : "N/D";
            return new ComercioQR(nom, ruc, cta, "Comercio validado por QR");
        }
        return null;
    }

    public static List<Agencia> agenciasActivas() {
        return List.of(
                new Agencia("AGE001", "Agencia EurekaBank Centro", "García Moreno y Sucre", "Quito", "022345678", -0.2201640, -78.5123270, "Lun-Vie 09:00-17:00", "Cajeros, depósitos, retiros, créditos"),
                new Agencia("AGE002", "Agencia EurekaBank Norte", "Av. Amazonas y Naciones Unidas", "Quito", "022345679", -0.1756500, -78.4852800, "Lun-Vie 09:00-17:00", "Cajeros, depósitos, retiros, atención"),
                new Agencia("AGE003", "Agencia EurekaBank Valle", "Av. General Rumiñahui, Valle de Los Chillos", "Sangolquí", "022345680", -0.3132500, -78.4451800, "Lun-Vie 09:00-17:00", "Cajeros, depósitos, retiros, pagos QR"),
                new Agencia("AGE004", "Agencia EurekaBank Sur", "Av. Maldonado y Morán Valverde", "Quito", "022345681", -0.2874100, -78.5453200, "Lun-Vie 08:30-16:30", "Cajeros, depósitos, retiros, asesoría"),
                new Agencia("AGE005", "Agencia EurekaBank Cumbayá", "Parque Central de Cumbayá", "Quito", "022345682", -0.2039600, -78.4317200, "Lun-Vie 09:00-17:00", "Cajeros, depósitos, retiros, preferencial")
        );
    }

    public static TasaResultado convertirDivisa(String origen, String destino, BigDecimal monto) throws Exception {
        String base = origen.trim().toUpperCase();
        String quote = destino.trim().toUpperCase();
        if (base.equals(quote)) {
            BigDecimal m = monto.setScale(2, RoundingMode.HALF_UP);
            return new TasaResultado(base, quote, BigDecimal.ONE, java.time.LocalDate.now().toString(), "Paridad 1:1", m, m);
        }
        String key = base + "_" + quote;
        CachedRate cached = CACHE_TASAS.get(key);
        TasaResultado baseRate;
        if (cached != null && Instant.now().isBefore(cached.expiresAt)) {
            baseRate = cached.res;
        } else {
            HttpRequest req = HttpRequest.newBuilder()
                    .uri(URI.create(FRANKFURTER_URL + "/" + base + "/" + quote))
                    .header("Accept", "application/json")
                    .timeout(Duration.ofSeconds(15))
                    .GET()
                    .build();
            HttpResponse<String> resp = HTTP.send(req, HttpResponse.BodyHandlers.ofString());
            if (resp.statusCode() != 200) {
                throw new IllegalStateException("Frankfurter HTTP " + resp.statusCode());
            }
            JsonObject json = JsonParser.parseString(resp.body()).getAsJsonObject();
            BigDecimal tasa = json.get("rate").getAsBigDecimal();
            String fecha = json.has("date") ? json.get("date").getAsString() : "N/D";
            baseRate = new TasaResultado(base, quote, tasa, fecha, "Frankfurter API v2", monto, monto);
            CACHE_TASAS.put(key, new CachedRate(baseRate, Instant.now().plus(CACHE_TTL)));
        }
        BigDecimal orig = monto.setScale(2, RoundingMode.HALF_UP);
        BigDecimal conv = monto.multiply(baseRate.tasa).setScale(2, RoundingMode.HALF_UP);
        return new TasaResultado(base, quote, baseRate.tasa, baseRate.fecha, baseRate.fuente, orig, conv);
    }

    public static BufferedImage generarQR(String contenido, int size) throws Exception {
        Map<EncodeHintType, Object> hints = new HashMap<>();
        hints.put(EncodeHintType.CHARACTER_SET, "UTF-8");
        hints.put(EncodeHintType.MARGIN, 2);
        BitMatrix matrix = new MultiFormatWriter().encode(contenido, BarcodeFormat.QR_CODE, size, size, hints);
        return MatrixToImageWriter.toBufferedImage(matrix);
    }

    public static String decodificarQR(File archivo) throws Exception {
        BufferedImage img = ImageIO.read(archivo);
        if (img == null) throw new IllegalArgumentException("El archivo no es una imagen válida.");
        BinaryBitmap bitmap = new BinaryBitmap(new HybridBinarizer(new BufferedImageLuminanceSource(img)));
        Result res = new MultiFormatReader().decode(bitmap);
        return res.getText();
    }

    public static List<RutaOSRM> calcularRutasOSRM(double lat1, double lng1, double lat2, double lng2) throws Exception {
        String url = String.format(Locale.US,
                "https://router.project-osrm.org/route/v1/driving/%.6f,%.6f;%.6f,%.6f?alternatives=true&overview=full&geometries=geojson&steps=true",
                lng1, lat1, lng2, lat2);
        HttpRequest req = HttpRequest.newBuilder()
                .uri(URI.create(url))
                .header("Accept", "application/json")
                .timeout(Duration.ofSeconds(15))
                .GET()
                .build();
        HttpResponse<String> resp = HTTP.send(req, HttpResponse.BodyHandlers.ofString());
        if (resp.statusCode() != 200) {
            throw new IllegalStateException("OSRM HTTP " + resp.statusCode());
        }
        JsonObject root = JsonParser.parseString(resp.body()).getAsJsonObject();
        if (!"Ok".equals(root.get("code").getAsString())) {
            throw new IllegalStateException("OSRM sin rutas disponibles.");
        }
        JsonArray routes = root.getAsJsonArray("routes");
        List<RutaOSRM> resultado = new ArrayList<>();
        for (int i = 0; i < routes.size(); i++) {
            JsonObject r = routes.get(i).getAsJsonObject();
            double dist = r.get("distance").getAsDouble();
            double dur = r.get("duration").getAsDouble();

            List<double[]> puntos = new ArrayList<>();
            JsonArray coords = r.getAsJsonObject("geometry").getAsJsonArray("coordinates");
            for (JsonElement el : coords) {
                JsonArray pt = el.getAsJsonArray();
                puntos.add(new double[]{pt.get(1).getAsDouble(), pt.get(0).getAsDouble()});
            }

            List<String> pasos = new ArrayList<>();
            if (r.has("legs")) {
                for (JsonElement legEl : r.getAsJsonArray("legs")) {
                    JsonObject leg = legEl.getAsJsonObject();
                    if (leg.has("steps")) {
                        for (JsonElement stEl : leg.getAsJsonArray("steps")) {
                            JsonObject st = stEl.getAsJsonObject();
                            String tipo = st.has("maneuver") && st.getAsJsonObject("maneuver").has("type")
                                    ? st.getAsJsonObject("maneuver").get("type").getAsString() : "avanzar";
                            String via = st.has("name") && !st.get("name").getAsString().isBlank()
                                    ? st.get("name").getAsString() : "Continuar por la vía";
                            double dKm = st.get("distance").getAsDouble() / 1000.0;
                            pasos.add(String.format(Locale.US, "%s — %s (%.2f km)", tipo, via, dKm));
                        }
                    }
                }
            }
            resultado.add(new RutaOSRM(i, dist, dur, puntos, pasos));
        }
        return resultado;
    }

    private record CachedRate(TasaResultado res, Instant expiresAt) {
    }
}
