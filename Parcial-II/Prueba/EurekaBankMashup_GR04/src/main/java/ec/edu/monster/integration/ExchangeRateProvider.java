package ec.edu.monster.integration;

import ec.edu.monster.model.TasaCambio;
import java.math.BigDecimal;

/**
 * Contrato para proveedores externos de tasas de cambio (polimorfismo POO).
 */
public interface ExchangeRateProvider {

    TasaCambio obtenerTasaCambio(String origen, String destino);

    default BigDecimal obtenerTasa(String origen, String destino) {
        return obtenerTasaCambio(origen, destino).getTasa();
    }
}
