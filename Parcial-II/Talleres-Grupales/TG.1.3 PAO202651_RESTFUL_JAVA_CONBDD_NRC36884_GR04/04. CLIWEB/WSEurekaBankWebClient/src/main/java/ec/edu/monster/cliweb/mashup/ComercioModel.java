package ec.edu.monster.cliweb.mashup;

import java.io.Serializable;
import java.util.List;

/**
 * Catálogo de comercios afiliados a Pagos QR EurekaBank.
 */
public class ComercioModel implements Serializable {

    private static final long serialVersionUID = 1L;

    private final String nombre;
    private final String ruc;
    private final String numeroCuenta;
    private final String direccion;

    public ComercioModel(String nombre, String ruc, String numeroCuenta, String direccion) {
        this.nombre = nombre;
        this.ruc = ruc;
        this.numeroCuenta = numeroCuenta;
        this.direccion = direccion;
    }

    public String getNombre() {
        return nombre;
    }

    public String getRuc() {
        return ruc;
    }

    public String getNumeroCuenta() {
        return numeroCuenta;
    }

    public String getDireccion() {
        return direccion;
    }

    public String getPayloadQR() {
        return "EUREKA-QR|" + numeroCuenta + "|" + nombre + "|" + ruc;
    }

    public static List<ComercioModel> catalogo() {
        return List.of(
                new ComercioModel("Supermercado TuMonster", "1799999999001", "001-0002", "Av. Principal del Campus MU y Calle Central"),
                new ComercioModel("Cafetería Campus MU", "1799999999002", "001-0003", "Plaza de los Sustos, Edificio B"),
                new ComercioModel("Librería Monster Norte", "1799999999003", "002-0001", "Av. Amazonas y Naciones Unidas")
        );
    }

    public static ComercioModel buscarPorCuenta(String cuenta) {
        for (ComercioModel c : catalogo()) {
            if (c.getNumeroCuenta().equals(cuenta)) {
                return c;
            }
        }
        return null;
    }

    public static ComercioModel parsearPayload(String payload) {
        if (payload == null || payload.isBlank()) {
            return null;
        }
        String[] partes = payload.trim().split("\\|");
        if (partes.length >= 2 && "EUREKA-QR".equalsIgnoreCase(partes[0].trim())) {
            String cta = partes[1].trim();
            ComercioModel conocido = buscarPorCuenta(cta);
            if (conocido != null) {
                return conocido;
            }
            String nom = partes.length >= 3 ? partes[2].trim() : "Comercio Afiliado";
            String ruc = partes.length >= 4 ? partes[3].trim() : "N/D";
            return new ComercioModel(nom, ruc, cta, "Comercio validado por QR");
        }
        return null;
    }
}
