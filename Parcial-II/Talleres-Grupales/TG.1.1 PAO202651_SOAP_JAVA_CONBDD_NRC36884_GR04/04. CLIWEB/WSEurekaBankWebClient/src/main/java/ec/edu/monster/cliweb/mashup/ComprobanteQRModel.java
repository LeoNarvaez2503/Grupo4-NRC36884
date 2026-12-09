package ec.edu.monster.cliweb.mashup;

import java.io.Serializable;

/**
 * Comprobante electrónico de pago mediante código QR.
 */
public class ComprobanteQRModel implements Serializable {

    private static final long serialVersionUID = 1L;

    private String numeroOperacion;
    private String comercio;
    private String rucComercio;
    private String cuentaOrigen;
    private String cuentaDestino;
    private double monto;
    private double saldoResultante;
    private String fechaHora;
    private String estado;

    public String getNumeroOperacion() {
        return numeroOperacion;
    }

    public void setNumeroOperacion(String numeroOperacion) {
        this.numeroOperacion = numeroOperacion;
    }

    public String getComercio() {
        return comercio;
    }

    public void setComercio(String comercio) {
        this.comercio = comercio;
    }

    public String getRucComercio() {
        return rucComercio;
    }

    public void setRucComercio(String rucComercio) {
        this.rucComercio = rucComercio;
    }

    public String getCuentaOrigen() {
        return cuentaOrigen;
    }

    public void setCuentaOrigen(String cuentaOrigen) {
        this.cuentaOrigen = cuentaOrigen;
    }

    public String getCuentaDestino() {
        return cuentaDestino;
    }

    public void setCuentaDestino(String cuentaDestino) {
        this.cuentaDestino = cuentaDestino;
    }

    public double getMonto() {
        return monto;
    }

    public void setMonto(double monto) {
        this.monto = monto;
    }

    public double getSaldoResultante() {
        return saldoResultante;
    }

    public void setSaldoResultante(double saldoResultante) {
        this.saldoResultante = saldoResultante;
    }

    public String getFechaHora() {
        return fechaHora;
    }

    public void setFechaHora(String fechaHora) {
        this.fechaHora = fechaHora;
    }

    public String getEstado() {
        return estado;
    }

    public void setEstado(String estado) {
        this.estado = estado;
    }
}
