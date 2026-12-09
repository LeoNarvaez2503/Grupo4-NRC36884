package ec.edu.monster.climov.model;

import android.graphics.Bitmap;
import android.graphics.Color;
import com.google.zxing.BarcodeFormat;
import com.google.zxing.EncodeHintType;
import com.google.zxing.MultiFormatWriter;
import com.google.zxing.common.BitMatrix;
import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;
import org.json.JSONObject;

/**
 * Servicio Mashup móvil:
 * - Conversión de divisas en vivo (Frankfurter API v2 con caché de 5 min)
 * - Generación de códigos QR con ZXing (Bitmap)
 * - Catálogo y validación de comercios QR
 */
public final class MashupService {

    private static final String FRANKFURTER_URL = "https://api.frankfurter.dev/v2/rate";
    private static final long CACHE_TTL_MS = 5 * 60 * 1000L;
    private static final Map<String, CachedRate> CACHE = new ConcurrentHashMap<>();

    private MashupService() {
    }

    public static class TasaResultado {
        public final String origen;
        public final String destino;
        public final BigDecimal tasa;
        public final String fecha;
        public final BigDecimal montoOriginal;
        public final BigDecimal montoConvertido;

        public TasaResultado(String origen, String destino, BigDecimal tasa, String fecha,
                BigDecimal montoOriginal, BigDecimal montoConvertido) {
            this.origen = origen;
            this.destino = destino;
            this.tasa = tasa;
            this.fecha = fecha;
            this.montoOriginal = montoOriginal;
            this.montoConvertido = montoConvertido;
        }
    }

    public static class ComercioQR {
        public final String nombre;
        public final String ruc;
        public final String numeroCuenta;

        public ComercioQR(String nombre, String ruc, String numeroCuenta) {
            this.nombre = nombre;
            this.ruc = ruc;
            this.numeroCuenta = numeroCuenta;
        }

        public String getPayload() {
            return "EUREKA-QR|" + numeroCuenta + "|" + nombre + "|" + ruc;
        }

        @Override
        public String toString() {
            return nombre + " (" + numeroCuenta + ")";
        }
    }

    public static List<ComercioQR> catalogoComercios() {
        return List.of(
                new ComercioQR("Supermercado TuMonster", "1799999999001", "001-0002"),
                new ComercioQR("Cafetería Campus MU", "1799999999002", "001-0003"),
                new ComercioQR("Librería Monster Norte", "1799999999003", "002-0001")
        );
    }

    public static ComercioQR parsearPayloadQR(String payload) {
        if (payload == null || payload.trim().isEmpty()) {
            return null;
        }
        String[] p = payload.trim().split("\\|");
        if (p.length >= 2 && "EUREKA-QR".equalsIgnoreCase(p[0].trim())) {
            String cta = p[1].trim();
            for (ComercioQR c : catalogoComercios()) {
                if (c.numeroCuenta.equals(cta)) {
                    return c;
                }
            }
            String nom = p.length >= 3 ? p[2].trim() : "Comercio Afiliado";
            String ruc = p.length >= 4 ? p[3].trim() : "N/D";
            return new ComercioQR(nom, ruc, cta);
        }
        return null;
    }

    public static TasaResultado obtenerTasaCambio(String origen, String destino, BigDecimal monto) throws Exception {
        String base = origen.trim().toUpperCase();
        String quote = destino.trim().toUpperCase();
        if (base.equals(quote)) {
            BigDecimal m = monto.setScale(2, RoundingMode.HALF_UP);
            return new TasaResultado(base, quote, BigDecimal.ONE, "Hoy", m, m);
        }
        String key = base + "_" + quote;
        CachedRate cached = CACHE.get(key);
        BigDecimal tasa;
        String fecha;
        if (cached != null && System.currentTimeMillis() < cached.expiresAt) {
            tasa = cached.tasa;
            fecha = cached.fecha;
        } else {
            URL url = new URL(FRANKFURTER_URL + "/" + base + "/" + quote);
            HttpURLConnection conn = (HttpURLConnection) url.openConnection();
            conn.setRequestMethod("GET");
            conn.setConnectTimeout(10000);
            conn.setReadTimeout(12000);
            conn.setRequestProperty("Accept", "application/json");
            int status = conn.getResponseCode();
            if (status != 200) {
                throw new IllegalStateException("Frankfurter HTTP " + status);
            }
            StringBuilder sb = new StringBuilder();
            try (BufferedReader br = new BufferedReader(new InputStreamReader(conn.getInputStream(), StandardCharsets.UTF_8))) {
                String line;
                while ((line = br.readLine()) != null) {
                    sb.append(line);
                }
            }
            JSONObject json = new JSONObject(sb.toString());
            tasa = new BigDecimal(json.get("rate").toString());
            fecha = json.optString("date", "N/D");
            CACHE.put(key, new CachedRate(tasa, fecha, System.currentTimeMillis() + CACHE_TTL_MS));
        }

        BigDecimal orig = monto.setScale(2, RoundingMode.HALF_UP);
        BigDecimal conv = monto.multiply(tasa).setScale(2, RoundingMode.HALF_UP);
        return new TasaResultado(base, quote, tasa, fecha, orig, conv);
    }

    public static Bitmap generarQRBitmap(String contenido, int sizePx) throws Exception {
        Map<EncodeHintType, Object> hints = new HashMap<>();
        hints.put(EncodeHintType.CHARACTER_SET, "UTF-8");
        hints.put(EncodeHintType.MARGIN, 2);
        BitMatrix matrix = new MultiFormatWriter().encode(contenido, BarcodeFormat.QR_CODE, sizePx, sizePx, hints);
        int w = matrix.getWidth();
        int h = matrix.getHeight();
        Bitmap bmp = Bitmap.createBitmap(w, h, Bitmap.Config.RGB_565);
        for (int x = 0; x < w; x++) {
            for (int y = 0; y < h; y++) {
                bmp.setPixel(x, y, matrix.get(x, y) ? Color.BLACK : Color.WHITE);
            }
        }
        return bmp;
    }

    private static class CachedRate {
        final BigDecimal tasa;
        final String fecha;
        final long expiresAt;

        CachedRate(BigDecimal tasa, String fecha, long expiresAt) {
            this.tasa = tasa;
            this.fecha = fecha;
            this.expiresAt = expiresAt;
        }
    }
}
