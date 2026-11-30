package ec.edu.monster.service;

import ec.edu.monster.integration.ExchangeRateProvider;
import ec.edu.monster.integration.FrankfurterClient;
import ec.edu.monster.model.Conversion;
import ec.edu.monster.model.TasaCambio;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.time.LocalDate;

public class ConversionService {

    private final ExchangeRateProvider provider;

    public ConversionService() {
        this(new FrankfurterClient());
    }

    public ConversionService(ExchangeRateProvider provider) {
        this.provider = provider;
    }

    public BigDecimal convertir(BigDecimal importe, String origen, String destino) {
        return convertirConDetalle(importe, origen, destino).getResultado();
    }

    public Conversion convertirConDetalle(BigDecimal importe, String origen, String destino) {
        if (importe == null || importe.compareTo(BigDecimal.ZERO) < 0) {
            throw new IllegalArgumentException("El importe debe ser mayor o igual a cero");
        }

        String monOrigen = origen != null ? origen.trim().toUpperCase() : null;
        String monDestino = destino != null ? destino.trim().toUpperCase() : null;

        if (monOrigen == null || monDestino == null
                || !monOrigen.matches("[A-Z]{3}")
                || !monDestino.matches("[A-Z]{3}")) {
            throw new IllegalArgumentException("Código de moneda inválido (use formato ISO de 3 letras, ej. USD, EUR)");
        }

        if (monOrigen.equals(monDestino)) {
            BigDecimal resultado = importe.setScale(2, RoundingMode.HALF_UP);
            return new Conversion(
                    monOrigen,
                    monDestino,
                    BigDecimal.ONE,
                    importe.setScale(2, RoundingMode.HALF_UP),
                    resultado,
                    LocalDate.now().toString(),
                    "Sin conversión (misma moneda)"
            );
        }

        TasaCambio tasaCambio = provider.obtenerTasaCambio(monOrigen, monDestino);
        BigDecimal resultado = importe.multiply(tasaCambio.getTasa())
                .setScale(2, RoundingMode.HALF_UP);

        return new Conversion(
                tasaCambio.getMonedaBase(),
                tasaCambio.getMonedaDestino(),
                tasaCambio.getTasa(),
                importe.setScale(2, RoundingMode.HALF_UP),
                resultado,
                tasaCambio.getFecha(),
                tasaCambio.getProveedor()
        );
    }
}
