package ec.edu.monster.model;

import java.math.BigDecimal;

/**
 * Representa el resultado completo de una conversión monetaria informativa (Tabla 5).
 */
public class Conversion {

    private final String monedaOrigen;
    private final String monedaDestino;
    private final BigDecimal tasa;
    private final BigDecimal importe;
    private final BigDecimal resultado;
    private final String fechaReferencia;
    private final String proveedor;

    public Conversion(
            String monedaOrigen,
            String monedaDestino,
            BigDecimal tasa,
            BigDecimal importe,
            BigDecimal resultado,
            String fechaReferencia,
            String proveedor
    ) {
        this.monedaOrigen = monedaOrigen;
        this.monedaDestino = monedaDestino;
        this.tasa = tasa;
        this.importe = importe;
        this.resultado = resultado;
        this.fechaReferencia = fechaReferencia;
        this.proveedor = proveedor;
    }

    public String getMonedaOrigen() {
        return monedaOrigen;
    }

    public String getMonedaDestino() {
        return monedaDestino;
    }

    public BigDecimal getTasa() {
        return tasa;
    }

    public BigDecimal getImporte() {
        return importe;
    }

    public BigDecimal getResultado() {
        return resultado;
    }

    public String getFechaReferencia() {
        return fechaReferencia;
    }

    public String getProveedor() {
        return proveedor;
    }
}
