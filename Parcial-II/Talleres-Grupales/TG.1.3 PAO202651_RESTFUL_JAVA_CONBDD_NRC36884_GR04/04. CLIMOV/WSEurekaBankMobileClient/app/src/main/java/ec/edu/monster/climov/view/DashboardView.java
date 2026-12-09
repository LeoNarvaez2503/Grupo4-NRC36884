package ec.edu.monster.climov.view;

import android.Manifest;
import android.annotation.SuppressLint;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.content.res.ColorStateList;
import android.graphics.Bitmap;
import android.graphics.Color;
import android.graphics.Typeface;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.view.MotionEvent;
import android.view.View;
import android.webkit.GeolocationPermissions;
import android.webkit.WebChromeClient;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.AdapterView;
import android.widget.ArrayAdapter;
import android.widget.Button;
import android.widget.EditText;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.Spinner;
import android.widget.TextView;
import android.widget.Toast;
import androidx.activity.result.ActivityResultLauncher;
import androidx.appcompat.app.AlertDialog;
import androidx.appcompat.app.AppCompatActivity;
import androidx.core.app.ActivityCompat;
import androidx.core.content.ContextCompat;
import com.journeyapps.barcodescanner.ScanContract;
import com.journeyapps.barcodescanner.ScanOptions;
import ec.edu.monster.climov.R;
import ec.edu.monster.climov.controller.AppControlador;
import ec.edu.monster.climov.model.CuentaModel;
import ec.edu.monster.climov.model.MashupService;
import ec.edu.monster.climov.model.MovimientoModel;
import ec.edu.monster.climov.model.ResultadoOperacion;
import ec.edu.monster.climov.model.UsuarioSesion;
import java.math.BigDecimal;
import java.text.SimpleDateFormat;
import java.util.Date;
import java.util.List;
import java.util.Locale;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/**
 * Capa Vista (Patrón MVC Tradicional): Actividad Android de Monitoreo MashUp, Operaciones,
 * Conversión de Divisas, Pagos QR y Localizador de Agencias.
 */
public class DashboardView extends AppCompatActivity {

    private static final int REQ_LOCATION = 1001;

    private final AppControlador controlador = AppControlador.getInstancia();
    private final ExecutorService executor = Executors.newCachedThreadPool();
    private final Handler mashupHandler = new Handler(Looper.getMainLooper());

    private TextView tvUsuarioHeader;
    private TextView tvRolHeader;
    private TextView tvKpiVerde;
    private TextView tvKpiRojo;
    private TextView tvResultadoOp;
    private EditText etCuentaOrigen;
    private EditText etCuentaDestino;
    private EditText etMonto;
    private LinearLayout contenedorCuentas;

    // Secciones de pestañas
    private LinearLayout seccionBanca;
    private LinearLayout seccionDivisas;
    private LinearLayout seccionPagoQR;
    private LinearLayout seccionAgencias;
    private Button btnTabBanca;
    private Button btnTabDivisas;
    private Button btnTabQR;
    private Button btnTabAgencias;

    // Divisas
    private Spinner spMonedaOrigen;
    private Spinner spMonedaDestino;
    private EditText etMontoDivisa;
    private TextView tvResultadoDivisa;

    // Pagos QR
    private Spinner spComercioQR;
    private ImageView ivCodigoQR;
    private EditText etPayloadQR;
    private EditText etCuentaOrigenQR;
    private EditText etMontoQR;
    private TextView tvComprobanteQR;

    // Agencias
    private WebView webViewAgencias;
    private boolean mapaCargado = false;

    private boolean activo = false;

    private final ActivityResultLauncher<ScanOptions> qrLauncher =
            registerForActivityResult(new ScanContract(), result -> {
                if (result.getContents() != null) {
                    String payload = result.getContents().trim();
                    etPayloadQR.setText(payload);
                    generarImagenQR(payload);
                    MashupService.ComercioQR c = MashupService.parsearPayloadQR(payload);
                    if (c != null) {
                        Toast.makeText(this, "QR escaneado: " + c.nombre + " (" + c.numeroCuenta + ")", Toast.LENGTH_LONG).show();
                    } else {
                        Toast.makeText(this, "QR leído: " + payload, Toast.LENGTH_LONG).show();
                    }
                }
            });

    private final Runnable tareaPolling = new Runnable() {
        @Override
        public void run() {
            if (!activo) return;
            sincronizarCuentasMashup();
            mashupHandler.postDelayed(this, 2500);
        }
    };

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_dashboard);

        UsuarioSesion sesion = controlador.getSesionActual();
        if (sesion == null || !sesion.isAutenticado()) {
            startActivity(new Intent(this, LoginView.class));
            finish();
            return;
        }

        tvUsuarioHeader = findViewById(R.id.tvUsuarioHeader);
        tvRolHeader = findViewById(R.id.tvRolHeader);
        tvKpiVerde = findViewById(R.id.tvKpiVerde);
        tvKpiRojo = findViewById(R.id.tvKpiRojo);
        tvResultadoOp = findViewById(R.id.tvResultadoOp);
        etCuentaOrigen = findViewById(R.id.etCuentaOrigen);
        etCuentaDestino = findViewById(R.id.etCuentaDestino);
        etMonto = findViewById(R.id.etMonto);
        contenedorCuentas = findViewById(R.id.contenedorCuentas);

        tvUsuarioHeader.setText(sesion.getNombreCompleto());
        tvRolHeader.setText(sesion.getRol() + " | Ventanilla " + controlador.getVentanillaActiva() + " | MashUp en Vivo");

        Button btnLogout = findViewById(R.id.btnLogout);
        Button btnDeposito = findViewById(R.id.btnDeposito);
        Button btnRetiro = findViewById(R.id.btnRetiro);
        Button btnTransferir = findViewById(R.id.btnTransferir);
        Button btnExtracto = findViewById(R.id.btnExtracto);
        Button btnDesbloquear = findViewById(R.id.btnDesbloquear);

        btnLogout.setOnClickListener(v -> {
            animarClick(v);
            controlador.cerrarSesion();
            startActivity(new Intent(this, LoginView.class));
            finish();
        });

        btnDeposito.setOnClickListener(v -> { animarClick(v); ejecutarOperacion("DEPOSITO"); });
        btnRetiro.setOnClickListener(v -> { animarClick(v); ejecutarOperacion("RETIRO"); });
        btnTransferir.setOnClickListener(v -> { animarClick(v); ejecutarOperacion("TRANSFERENCIA"); });
        btnExtracto.setOnClickListener(v -> { animarClick(v); mostrarDialogoExtracto(etCuentaOrigen.getText().toString().trim()); });
        btnDesbloquear.setOnClickListener(v -> { animarClick(v); ejecutarDesbloqueo(); });

        inicializarTabsYMashups();
    }

    private void inicializarTabsYMashups() {
        seccionBanca = findViewById(R.id.seccionBanca);
        seccionDivisas = findViewById(R.id.seccionDivisas);
        seccionPagoQR = findViewById(R.id.seccionPagoQR);
        seccionAgencias = findViewById(R.id.seccionAgencias);

        btnTabBanca = findViewById(R.id.btnTabBanca);
        btnTabDivisas = findViewById(R.id.btnTabDivisas);
        btnTabQR = findViewById(R.id.btnTabQR);
        btnTabAgencias = findViewById(R.id.btnTabAgencias);

        btnTabBanca.setOnClickListener(v -> { animarClick(v); mostrarSeccion(0); });
        btnTabDivisas.setOnClickListener(v -> { animarClick(v); mostrarSeccion(1); });
        btnTabQR.setOnClickListener(v -> { animarClick(v); mostrarSeccion(2); });
        btnTabAgencias.setOnClickListener(v -> { animarClick(v); mostrarSeccion(3); });

        // 1. Divisas
        spMonedaOrigen = findViewById(R.id.spMonedaOrigen);
        spMonedaDestino = findViewById(R.id.spMonedaDestino);
        etMontoDivisa = findViewById(R.id.etMontoDivisa);
        tvResultadoDivisa = findViewById(R.id.tvResultadoDivisa);
        Button btnConvertirDivisa = findViewById(R.id.btnConvertirDivisa);

        String[] monedas = {"USD", "EUR", "GBP", "JPY", "CAD", "CHF", "MXN", "BRL"};
        ArrayAdapter<String> monAdapter = new ArrayAdapter<>(this, android.R.layout.simple_spinner_dropdown_item, monedas);
        spMonedaOrigen.setAdapter(monAdapter);
        spMonedaDestino.setAdapter(monAdapter);
        spMonedaOrigen.setSelection(0);
        spMonedaDestino.setSelection(1);
        btnConvertirDivisa.setOnClickListener(v -> { animarClick(v); convertirDivisa(); });

        // 2. Pagos QR
        spComercioQR = findViewById(R.id.spComercioQR);
        ivCodigoQR = findViewById(R.id.ivCodigoQR);
        etPayloadQR = findViewById(R.id.etPayloadQR);
        etCuentaOrigenQR = findViewById(R.id.etCuentaOrigenQR);
        etMontoQR = findViewById(R.id.etMontoQR);
        tvComprobanteQR = findViewById(R.id.tvComprobanteQR);
        Button btnEscanearCamaraQR = findViewById(R.id.btnEscanearCamaraQR);
        Button btnValidarQR = findViewById(R.id.btnValidarQR);
        Button btnPagarQR = findViewById(R.id.btnPagarQR);

        btnEscanearCamaraQR.setOnClickListener(v -> {
            animarClick(v);
            ScanOptions options = new ScanOptions();
            options.setDesiredBarcodeFormats(ScanOptions.QR_CODE);
            options.setPrompt("Apunte al código QR del comercio EurekaBank");
            options.setBeepEnabled(true);
            options.setOrientationLocked(false);
            qrLauncher.launch(options);
        });

        List<MashupService.ComercioQR> comercios = MashupService.catalogoComercios();
        ArrayAdapter<MashupService.ComercioQR> comAdapter = new ArrayAdapter<>(this,
                android.R.layout.simple_spinner_dropdown_item, comercios);
        spComercioQR.setAdapter(comAdapter);
        spComercioQR.setOnItemSelectedListener(new AdapterView.OnItemSelectedListener() {
            @Override
            public void onItemSelected(AdapterView<?> parent, View view, int position, long id) {
                MashupService.ComercioQR c = comercios.get(position);
                etPayloadQR.setText(c.getPayload());
                generarImagenQR(c.getPayload());
            }

            @Override
            public void onNothingSelected(AdapterView<?> parent) {
            }
        });

        btnValidarQR.setOnClickListener(v -> {
            animarClick(v);
            String payload = etPayloadQR.getText().toString().trim();
            MashupService.ComercioQR c = MashupService.parsearPayloadQR(payload);
            if (c == null) {
                Toast.makeText(this, "Payload QR inválido. Use EUREKA-QR|cuenta|nombre|ruc", Toast.LENGTH_LONG).show();
            } else {
                generarImagenQR(payload);
                Toast.makeText(this, "QR válido: " + c.nombre + " (" + c.numeroCuenta + ")", Toast.LENGTH_SHORT).show();
            }
        });

        btnPagarQR.setOnClickListener(v -> { animarClick(v); confirmarYPagarQR(); });

        // 3. Agencias WebView
        webViewAgencias = findViewById(R.id.webViewAgencias);
        configurarWebViewAgencias();
    }

    private void mostrarSeccion(int idx) {
        seccionBanca.setVisibility(idx == 0 ? View.VISIBLE : View.GONE);
        seccionDivisas.setVisibility(idx == 1 ? View.VISIBLE : View.GONE);
        seccionPagoQR.setVisibility(idx == 2 ? View.VISIBLE : View.GONE);
        seccionAgencias.setVisibility(idx == 3 ? View.VISIBLE : View.GONE);

        int active = Color.parseColor("#2563EB");
        int inactive = Color.parseColor("#475569");
        btnTabBanca.setBackgroundTintList(ColorStateList.valueOf(idx == 0 ? active : inactive));
        btnTabDivisas.setBackgroundTintList(ColorStateList.valueOf(idx == 1 ? active : inactive));
        btnTabQR.setBackgroundTintList(ColorStateList.valueOf(idx == 2 ? active : inactive));
        btnTabAgencias.setBackgroundTintList(ColorStateList.valueOf(idx == 3 ? active : inactive));

        if (idx == 3 && !mapaCargado) {
            solicitarPermisoUbicacion();
            webViewAgencias.loadUrl("file:///android_asset/mapa_agencias.html");
            mapaCargado = true;
        }
    }

    @SuppressLint({"SetJavaScriptEnabled", "ClickableViewAccessibility"})
    private void configurarWebViewAgencias() {
        WebSettings ws = webViewAgencias.getSettings();
        ws.setJavaScriptEnabled(true);
        ws.setDomStorageEnabled(true);
        ws.setGeolocationEnabled(true);
        webViewAgencias.setWebViewClient(new WebViewClient());
        webViewAgencias.setWebChromeClient(new WebChromeClient() {
            @Override
            public void onGeolocationPermissionsShowPrompt(String origin, GeolocationPermissions.Callback callback) {
                callback.invoke(origin, true, false);
            }
        });
        webViewAgencias.setOnTouchListener((v, event) -> {
            if (event.getAction() == MotionEvent.ACTION_DOWN || event.getAction() == MotionEvent.ACTION_MOVE) {
                v.getParent().requestDisallowInterceptTouchEvent(true);
            }
            return false;
        });
    }

    private void solicitarPermisoUbicacion() {
        if (ContextCompat.checkSelfPermission(this, Manifest.permission.ACCESS_FINE_LOCATION)
                != PackageManager.PERMISSION_GRANTED) {
            ActivityCompat.requestPermissions(this,
                    new String[]{Manifest.permission.ACCESS_FINE_LOCATION, Manifest.permission.ACCESS_COARSE_LOCATION},
                    REQ_LOCATION);
        }
    }

    private void convertirDivisa() {
        BigDecimal monto;
        try {
            monto = new BigDecimal(etMontoDivisa.getText().toString().trim().replace(",", "."));
            if (monto.compareTo(BigDecimal.ZERO) <= 0) throw new NumberFormatException();
        } catch (Exception e) {
            Toast.makeText(this, "Ingrese un monto válido.", Toast.LENGTH_SHORT).show();
            return;
        }
        String orig = String.valueOf(spMonedaOrigen.getSelectedItem());
        String dest = String.valueOf(spMonedaDestino.getSelectedItem());
        tvResultadoDivisa.setText("Consultando Frankfurter API...");

        executor.execute(() -> {
            try {
                MashupService.TasaResultado r = MashupService.obtenerTasaCambio(orig, dest, monto);
                runOnUiThread(() -> tvResultadoDivisa.setText(String.format(Locale.US,
                        "Par: %s -> %s\nMonto: %s %s\nTasa: 1 %s = %s %s\nConvertido: %s %s\nFecha: %s (Frankfurter API)",
                        r.origen, r.destino, r.montoOriginal, r.origen, r.origen, r.tasa, r.destino,
                        r.montoConvertido, r.destino, r.fecha)));
            } catch (Exception e) {
                runOnUiThread(() -> tvResultadoDivisa.setText("Error Frankfurter: " + e.getMessage()));
            }
        });
    }

    private void generarImagenQR(String payload) {
        executor.execute(() -> {
            try {
                Bitmap bmp = MashupService.generarQRBitmap(payload, 420);
                runOnUiThread(() -> ivCodigoQR.setImageBitmap(bmp));
            } catch (Exception ignored) {
            }
        });
    }

    private void confirmarYPagarQR() {
        MashupService.ComercioQR comercio = MashupService.parsearPayloadQR(etPayloadQR.getText().toString());
        if (comercio == null) {
            Toast.makeText(this, "Código QR inválido.", Toast.LENGTH_SHORT).show();
            return;
        }
        String origen = etCuentaOrigenQR.getText().toString().trim();
        if (origen.isEmpty() || origen.equals(comercio.numeroCuenta)) {
            Toast.makeText(this, "Cuenta origen inválida o igual a la del comercio.", Toast.LENGTH_SHORT).show();
            return;
        }
        double monto;
        try {
            monto = Double.parseDouble(etMontoQR.getText().toString().trim().replace(",", "."));
            if (monto <= 0) throw new NumberFormatException();
        } catch (Exception e) {
            Toast.makeText(this, "Monto inválido.", Toast.LENGTH_SHORT).show();
            return;
        }

        new AlertDialog.Builder(this)
                .setTitle("Confirmar Pago QR")
                .setMessage(String.format(Locale.US, "¿Pagar $%.2f USD a %s (Cuenta %s) desde %s?",
                        monto, comercio.nombre, comercio.numeroCuenta, origen))
                .setPositiveButton("Pagar", (d, w) -> ejecutarPagoQR(comercio, origen, monto))
                .setNegativeButton("Cancelar", null)
                .show();
    }

    private void ejecutarPagoQR(MashupService.ComercioQR comercio, String origen, double monto) {
        tvComprobanteQR.setText("Procesando pago QR ACID en servidor...");
        executor.execute(() -> {
            try {
                ResultadoOperacion res = controlador.transferir(origen, comercio.numeroCuenta, monto);
                runOnUiThread(() -> {
                    if (res.isExito()) {
                        String fecha = new SimpleDateFormat("yyyy-MM-dd HH:mm:ss", Locale.US).format(new Date());
                        String op = res.getNumeroOperacion() != null ? res.getNumeroOperacion() : "QR-OK";
                        String comp = String.format(Locale.US,
                                "COMPROBANTE PAGO QR\nOperación: %s\nComercio: %s (RUC %s)\nOrigen: %s -> Destino: %s\nMonto: $%.2f USD\nSaldo post: $%.2f USD\nFecha: %s",
                                op, comercio.nombre, comercio.ruc, origen, comercio.numeroCuenta, monto, res.getSaldoActual(), fecha);
                        tvComprobanteQR.setText(comp);
                        sincronizarCuentasMashup();
                        new AlertDialog.Builder(this)
                                .setTitle("Pago QR Exitoso")
                                .setMessage(comp)
                                .setPositiveButton("Aceptar", null)
                                .show();
                    } else {
                        tvComprobanteQR.setText("Pago QR rechazado: " + res.getMensaje());
                    }
                });
            } catch (Exception e) {
                runOnUiThread(() -> tvComprobanteQR.setText("Error pago QR: " + e.getMessage()));
            }
        });
    }

    @Override
    protected void onResume() {
        super.onResume();
        activo = true;
        mashupHandler.post(tareaPolling);
    }

    @Override
    protected void onPause() {
        super.onPause();
        activo = false;
        mashupHandler.removeCallbacks(tareaPolling);
    }

    private void sincronizarCuentasMashup() {
        executor.execute(() -> {
            try {
                List<CuentaModel> cuentas = controlador.obtenerTodasLasCuentas();
                runOnUiThread(() -> renderizarTarjetasCuentas(cuentas));
            } catch (Exception ignored) {
            }
        });
    }

    private void renderizarTarjetasCuentas(List<CuentaModel> cuentas) {
        contenedorCuentas.removeAllViews();
        int verdes = 0;
        int rojas = 0;

        for (CuentaModel c : cuentas) {
            boolean esRojo = "ROJO".equalsIgnoreCase(c.getDisponibilidadMashup());
            if (esRojo) rojas++; else verdes++;

            LinearLayout card = new LinearLayout(this);
            card.setOrientation(LinearLayout.VERTICAL);
            card.setPadding(28, 22, 28, 22);
            card.setBackgroundColor(esRojo ? Color.parseColor("#FEE2E2") : Color.parseColor("#FFFFFF"));

            LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT);
            params.setMargins(0, 0, 0, 18);
            card.setLayoutParams(params);

            TextView tvTitulo = new TextView(this);
            tvTitulo.setText(String.format(Locale.US, "%s  —  $ %.2f %s",
                    c.getNumeroCuenta(), c.getSaldo(), c.getMoneda()));
            tvTitulo.setTextSize(16f);
            tvTitulo.setTypeface(null, Typeface.BOLD);
            tvTitulo.setTextColor(Color.parseColor("#0F172A"));
            card.addView(tvTitulo);

            TextView tvSub = new TextView(this);
            tvSub.setText("Titular: " + c.getTitularCompleto() + " | " + c.getNombreSucursal());
            tvSub.setTextSize(13f);
            tvSub.setTextColor(Color.parseColor("#475569"));
            card.addView(tvSub);

            TextView tvSemaforo = new TextView(this);
            if (esRojo) {
                tvSemaforo.setText("● ROJO (EN PROCESO - Ventanilla " + c.getVentanillaBloqueo() + ")");
                tvSemaforo.setTextColor(Color.parseColor("#DC2626"));
            } else {
                tvSemaforo.setText("● VERDE (CUENTA LIBRE DISPONIBLE)");
                tvSemaforo.setTextColor(Color.parseColor("#16A34A"));
            }
            tvSemaforo.setTextSize(13f);
            tvSemaforo.setTypeface(null, Typeface.BOLD);
            card.addView(tvSemaforo);

            card.setOnClickListener(v -> {
                etCuentaOrigen.setText(c.getNumeroCuenta());
                if (etCuentaOrigenQR != null) etCuentaOrigenQR.setText(c.getNumeroCuenta());
                Toast.makeText(this, "Cuenta seleccionada: " + c.getNumeroCuenta(), Toast.LENGTH_SHORT).show();
            });

            contenedorCuentas.addView(card);
        }

        tvKpiVerde.setText("● VERDE Libres: " + verdes);
        tvKpiRojo.setText("● ROJO Ocupadas: " + rojas);
    }

    private void ejecutarOperacion(String tipo) {
        String origen = etCuentaOrigen.getText().toString().trim();
        String destino = etCuentaDestino.getText().toString().trim();
        double monto;
        try {
            monto = Double.parseDouble(etMonto.getText().toString().trim());
        } catch (NumberFormatException e) {
            Toast.makeText(this, "Monto inválido.", Toast.LENGTH_SHORT).show();
            return;
        }

        tvResultadoOp.setText("Procesando en servidor (Semáforo MashUp ROJO)...");
        mashupHandler.postDelayed(this::sincronizarCuentasMashup, 400);

        executor.execute(() -> {
            try {
                ResultadoOperacion res;
                if ("DEPOSITO".equals(tipo)) {
                    res = controlador.depositar(origen, monto);
                } else if ("RETIRO".equals(tipo)) {
                    res = controlador.retirar(origen, monto);
                } else {
                    res = controlador.transferir(origen, destino, monto);
                }
                runOnUiThread(() -> {
                    tvResultadoOp.setText((res.isExito() ? "✔ " : "✖ ") + res.getMensaje());
                    tvResultadoOp.setTextColor(res.isExito() ? Color.parseColor("#166534") : Color.parseColor("#991B1B"));
                    sincronizarCuentasMashup();
                });
            } catch (Exception e) {
                runOnUiThread(() -> tvResultadoOp.setText("Error: " + e.getMessage()));
            }
        });
    }

    private void ejecutarDesbloqueo() {
        String cuenta = etCuentaOrigen.getText().toString().trim();
        executor.execute(() -> {
            try {
                ResultadoOperacion res = controlador.desbloquearCuenta(cuenta);
                runOnUiThread(() -> {
                    tvResultadoOp.setText(res.getMensaje());
                    sincronizarCuentasMashup();
                });
            } catch (Exception e) {
                runOnUiThread(() -> tvResultadoOp.setText("Error desbloqueo: " + e.getMessage()));
            }
        });
    }

    private void mostrarDialogoExtracto(String cuenta) {
        executor.execute(() -> {
            try {
                List<MovimientoModel> movs = controlador.obtenerExtracto(cuenta);
                StringBuilder sb = new StringBuilder();
                if (movs.isEmpty()) {
                    sb.append("Sin movimientos registrados.");
                } else {
                    for (int i = 0; i < Math.min(movs.size(), 15); i++) {
                        MovimientoModel m = movs.get(i);
                        sb.append(String.format(Locale.US, "• %s | %s\n  Monto: $%.2f | Saldo: $%.2f\n  V%d (%s) - %s\n\n",
                                m.getNumeroOperacion(), m.getTipo(), m.getMonto(), m.getSaldoResultante(),
                                m.getVentanilla(), m.getNombreEmpleado(), m.getFechaHora()));
                    }
                }
                runOnUiThread(() -> new AlertDialog.Builder(this)
                        .setTitle("Extracto Cuenta " + cuenta)
                        .setMessage(sb.toString())
                        .setPositiveButton("Cerrar", null)
                        .show());
            } catch (Exception e) {
                runOnUiThread(() -> Toast.makeText(this, "Error extracto: " + e.getMessage(), Toast.LENGTH_LONG).show());
            }
        });
    }

    private void animarClick(View v) {
        if (v == null) return;
        v.animate().scaleX(0.94f).scaleY(0.94f).setDuration(75)
                .withEndAction(() -> v.animate().scaleX(1f).scaleY(1f).setDuration(95).start())
                .start();
    }

    @Override
    protected void onDestroy() {
        super.onDestroy();
        executor.shutdownNow();
    }
}
