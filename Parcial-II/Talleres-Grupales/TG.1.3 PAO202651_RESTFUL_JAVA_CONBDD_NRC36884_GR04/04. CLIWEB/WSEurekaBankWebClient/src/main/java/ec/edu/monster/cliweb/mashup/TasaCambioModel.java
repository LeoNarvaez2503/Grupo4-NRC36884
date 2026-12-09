package ec.edu.monster.cliweb.mashup;

import java.io.Serializable;
import java.math.BigDecimal;

/**
 * Modelo de resultado de conversión monetaria (Frankfurter API v2).
 */
public class TasaCambioModel implements Serializable {

    private static final long serialVersionUID = 1L;

    private String origen;
    private String destino;
    private BigDecimal tasa;
    private String fecha;
    private String fuente;
    private BigDecimal montoOriginal;
    private BigDecimal montoConvertido;

    public String getOrigen() {
        return origen;
    }

    public void setOrigen(String origen) {
        this.origen = origen;
    }

    public String getDestino() {
        return destino;
    }

    public void setDestino(String destino) {
        this.destino = destino;
    }

    public BigDecimal getTasa() {
        return tasa;
    }

    public void setTasa(BigDecimal tasa) {
        this.tasa = tasa;
    }

    public String getFecha() {
        return fecha;
    }

    public void setFecha(String fecha) {
        this.fecha = fecha;
    }

    public String getFuente() {
        return fuente;
    }

    public void setFuente(String fuente) {
        this.fuente = fuente;
    }

    public BigDecimal getMontoOriginal() {
        return montoOriginal;
    }

    public void setMontoOriginal(BigDecimal montoOriginal) {
        this.montoOriginal = montoOriginal;
    }

    public BigDecimal getMontoConvertido() {
        return montoConvertido;
    }

    public void setMontoConvertido(BigDecimal montoConvertido) {
        this.montoConvertido = montoConvertido;
    }
}
