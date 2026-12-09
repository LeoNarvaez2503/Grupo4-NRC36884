package ec.edu.monster.cliweb.view;

import com.google.gson.Gson;
import ec.edu.monster.cliweb.controller.AppControlador;
import ec.edu.monster.cliweb.mashup.AgenciaModel;
import ec.edu.monster.cliweb.mashup.ComercioModel;
import ec.edu.monster.cliweb.mashup.ComprobanteQRModel;
import ec.edu.monster.cliweb.mashup.FrankfurterClient;
import ec.edu.monster.cliweb.mashup.QRGenerator;
import ec.edu.monster.cliweb.mashup.TasaCambioModel;
import ec.edu.monster.cliweb.model.CuentaModel;
import ec.edu.monster.cliweb.model.ResultadoOperacion;
import jakarta.annotation.PostConstruct;
import jakarta.enterprise.context.SessionScoped;
import jakarta.inject.Inject;
import jakarta.inject.Named;
import java.io.Serializable;
import java.math.BigDecimal;
import java.time.LocalDateTime;
import java.time.format.DateTimeFormatter;
import java.util.ArrayList;
import java.util.List;

/**
 * Backing Bean JSF para los 3 módulos Mashup:
 * 1) Conversión Monetaria (Frankfurter API v2)
 * 2) Pagos con Códigos QR (ZXing + Transferencia ACID)
 * 3) Localizador de Agencias (Leaflet + OSM + OSRM)
 */
@Named("mashupView")
@SessionScoped
public class MashupView implements Serializable {

    private static final long serialVersionUID = 1L;
    private static final Gson GSON = new Gson();
    private static final DateTimeFormatter FMT = DateTimeFormatter.ofPattern("yyyy-MM-dd HH:mm:ss");

    @Inject
    private LoginView loginView;

    @Inject
    private DashboardView dashboardView;

    private final transient FrankfurterClient frankfurterClient = new FrankfurterClient();

    // Parte 1: Conversión monetaria
    private String monedaOrigen = "USD";
    private String monedaDestino = "EUR";
    private double montoConversion = 100.00;
    private TasaCambioModel resultadoConversion;
    private String mensajeDivisa = "";
    private boolean exitoDivisa = true;

    // Parte 2: Pagos QR
    private String comercioCuentaSeleccionada = "001-0002";
    private String payloadQR = "EUREKA-QR|001-0002|Supermercado TuMonster|1799999999001";
    private String cuentaOrigenQR = "001-0001";
    private double montoPagoQR = 25.00;
    private String mensajeQR = "";
    private boolean exitoQR = true;
    private ComprobanteQRModel ultimoComprobante;
    private final List<ComprobanteQRModel> historialPagosQR = new ArrayList<>();

    @PostConstruct
    public void init() {
        seleccionarComercio("001-0002");
    }

    public List<String> getMonedasDisponibles() {
        return List.of("USD", "EUR", "GBP", "JPY", "CAD", "CHF", "MXN", "BRL");
    }

    public void usarSaldoCuentaActual() {
        try {
            String cta = dashboardView.getCuentaSeleccionada();
            if (cta != null && !cta.isBlank()) {
                CuentaModel modelo = loginView.getControlador().buscarCuentaPorNumero(cta);
                if (modelo != null) {
                    this.montoConversion = modelo.getSaldo();
                    this.monedaOrigen = modelo.getMoneda() != null ? modelo.getMoneda() : "USD";
                    convertirDivisa();
                    return;
                }
            }
            this.mensajeDivisa = "Seleccione una cuenta válida para usar su saldo.";
            this.exitoDivisa = false;
        } catch (Exception e) {
            this.mensajeDivisa = "No se pudo obtener el saldo de la cuenta: " + e.getMessage();
            this.exitoDivisa = false;
        }
    }

    public void convertirDivisa() {
        try {
            this.resultadoConversion = frankfurterClient.convertir(
                    monedaOrigen, monedaDestino, BigDecimal.valueOf(montoConversion));
            this.mensajeDivisa = "Conversión calculada correctamente desde " + resultadoConversion.getFuente() + ".";
            this.exitoDivisa = true;
        } catch (Exception e) {
            this.resultadoConversion = null;
            this.mensajeDivisa = e.getMessage();
            this.exitoDivisa = false;
        }
    }

    public List<ComercioModel> getComercios() {
        return ComercioModel.catalogo();
    }

    public void seleccionarComercio(String numeroCuenta) {
        ComercioModel c = ComercioModel.buscarPorCuenta(numeroCuenta);
        if (c != null) {
            this.comercioCuentaSeleccionada = c.getNumeroCuenta();
            this.payloadQR = c.getPayloadQR();
            this.mensajeQR = "Comercio seleccionado: " + c.getNombre() + " (Cuenta " + c.getNumeroCuenta() + ").";
            this.exitoQR = true;
        }
    }

    public void decodificarPayloadQR() {
        ComercioModel c = ComercioModel.parsearPayload(payloadQR);
        if (c == null) {
            this.mensajeQR = "Código QR inválido. Formato esperado: EUREKA-QR|<CUENTA>|<NOMBRE>|<RUC>";
            this.exitoQR = false;
            return;
        }
        this.comercioCuentaSeleccionada = c.getNumeroCuenta();
        this.mensajeQR = "QR validado: " + c.getNombre() + " | RUC: " + c.getRuc() + " | Cuenta: " + c.getNumeroCuenta();
        this.exitoQR = true;
    }

    public void ejecutarPagoQR() {
        ComercioModel comercio = ComercioModel.parsearPayload(payloadQR);
        if (comercio == null) {
            this.mensajeQR = "El código QR no es válido para realizar el pago.";
            this.exitoQR = false;
            return;
        }
        if (cuentaOrigenQR == null || cuentaOrigenQR.isBlank()) {
            this.mensajeQR = "Ingrese la cuenta de origen para el pago QR.";
            this.exitoQR = false;
            return;
        }
        if (cuentaOrigenQR.trim().equals(comercio.getNumeroCuenta())) {
            this.mensajeQR = "La cuenta origen no puede ser la misma cuenta receptora del comercio (" + comercio.getNumeroCuenta() + ").";
            this.exitoQR = false;
            return;
        }
        if (montoPagoQR <= 0) {
            this.mensajeQR = "El monto del pago QR debe ser mayor que cero.";
            this.exitoQR = false;
            return;
        }

        try {
            AppControlador ctrl = loginView.getControlador();
            ResultadoOperacion res = ctrl.transferir(cuentaOrigenQR.trim(), comercio.getNumeroCuenta(), montoPagoQR);
            if (res.isExito()) {
                ComprobanteQRModel comp = new ComprobanteQRModel();
                comp.setNumeroOperacion(res.getNumeroOperacion() != null ? res.getNumeroOperacion() : "QR-" + System.currentTimeMillis());
                comp.setComercio(comercio.getNombre());
                comp.setRucComercio(comercio.getRuc());
                comp.setCuentaOrigen(cuentaOrigenQR.trim());
                comp.setCuentaDestino(comercio.getNumeroCuenta());
                comp.setMonto(montoPagoQR);
                comp.setSaldoResultante(res.getSaldoActual());
                comp.setFechaHora(LocalDateTime.now().format(FMT));
                comp.setEstado("PAGADO");

                this.ultimoComprobante = comp;
                this.historialPagosQR.add(0, comp);
                this.mensajeQR = "Pago QR completado con éxito. Operación: " + comp.getNumeroOperacion();
                this.exitoQR = true;

                dashboardView.sincronizarMashup();
                dashboardView.seleccionarCuenta(cuentaOrigenQR.trim());
            } else {
                this.mensajeQR = "Pago QR rechazado: " + res.getMensaje();
                this.exitoQR = false;
            }
        } catch (Exception e) {
            this.mensajeQR = "Error al procesar pago QR: " + e.getMessage();
            this.exitoQR = false;
        }
    }

    public String getQrDataUri() {
        return QRGenerator.generarDataUri(payloadQR, 240);
    }

    public String getAgenciasJson() {
        return GSON.toJson(AgenciaModel.agenciasActivas());
    }

    public String getMonedaOrigen() {
        return monedaOrigen;
    }

    public void setMonedaOrigen(String monedaOrigen) {
        this.monedaOrigen = monedaOrigen;
    }

    public String getMonedaDestino() {
        return monedaDestino;
    }

    public void setMonedaDestino(String monedaDestino) {
        this.monedaDestino = monedaDestino;
    }

    public double getMontoConversion() {
        return montoConversion;
    }

    public void setMontoConversion(double montoConversion) {
        this.montoConversion = montoConversion;
    }

    public TasaCambioModel getResultadoConversion() {
        return resultadoConversion;
    }

    public String getMensajeDivisa() {
        return mensajeDivisa;
    }

    public boolean isExitoDivisa() {
        return exitoDivisa;
    }

    public String getComercioCuentaSeleccionada() {
        return comercioCuentaSeleccionada;
    }

    public void setComercioCuentaSeleccionada(String comercioCuentaSeleccionada) {
        this.comercioCuentaSeleccionada = comercioCuentaSeleccionada;
    }

    public String getPayloadQR() {
        return payloadQR;
    }

    public void setPayloadQR(String payloadQR) {
        this.payloadQR = payloadQR;
    }

    public String getCuentaOrigenQR() {
        return cuentaOrigenQR;
    }

    public void setCuentaOrigenQR(String cuentaOrigenQR) {
        this.cuentaOrigenQR = cuentaOrigenQR;
    }

    public double getMontoPagoQR() {
        return montoPagoQR;
    }

    public void setMontoPagoQR(double montoPagoQR) {
        this.montoPagoQR = montoPagoQR;
    }

    public String getMensajeQR() {
        return mensajeQR;
    }

    public boolean isExitoQR() {
        return exitoQR;
    }

    public ComprobanteQRModel getUltimoComprobante() {
        return ultimoComprobante;
    }

    public List<ComprobanteQRModel> getHistorialPagosQR() {
        return historialPagosQR;
    }
}
