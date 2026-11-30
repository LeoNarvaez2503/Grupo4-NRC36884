package ec.edu.monster.model;

import java.math.BigDecimal;

/**
 * Representa una tasa de cambio obtenida de un proveedor REST externo (Tabla 5).
 */
public class TasaCambio {

    private final String monedaBase;
    private final String monedaDestino;
    private final BigDecimal tasa;
    private final String fecha;
    private final String proveedor;

    public TasaCambio(String monedaBase, String monedaDestino, BigDecimal tasa, String fecha, String proveedor) {
        this.monedaBase = monedaBase;
        this.monedaDestino = monedaDestino;
        this.tasa = tasa;
        this.fecha = fecha;
        this.proveedor = proveedor;
    }

    public String getMonedaBase() {
        return monedaBase;
    }

    public String getMonedaDestino() {
        return monedaDestino;
    }

    public BigDecimal getTasa() {
        return tasa;
    }

    public String getFecha() {
        return fecha;
    }

    public String getProveedor() {
        return proveedor;
    }
}
