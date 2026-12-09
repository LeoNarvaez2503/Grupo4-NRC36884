package ec.edu.monster.cliweb.mashup;

import java.io.Serializable;
import java.util.List;

/**
 * Modelo de agencia bancaria para el localizador geográfico (Leaflet + OSM + OSRM).
 */
public class AgenciaModel implements Serializable {

    private static final long serialVersionUID = 1L;

    private final long idAgencia;
    private final String codigo;
    private final String nombre;
    private final String direccion;
    private final String ciudad;
    private final String telefono;
    private final double latitud;
    private final double longitud;
    private final String horario;
    private final String servicios;

    public AgenciaModel(long idAgencia, String codigo, String nombre, String direccion, String ciudad,
            String telefono, double latitud, double longitud, String horario, String servicios) {
        this.idAgencia = idAgencia;
        this.codigo = codigo;
        this.nombre = nombre;
        this.direccion = direccion;
        this.ciudad = ciudad;
        this.telefono = telefono;
        this.latitud = latitud;
        this.longitud = longitud;
        this.horario = horario;
        this.servicios = servicios;
    }

    public long getIdAgencia() {
        return idAgencia;
    }

    public String getCodigo() {
        return codigo;
    }

    public String getNombre() {
        return nombre;
    }

    public String getDireccion() {
        return direccion;
    }

    public String getCiudad() {
        return ciudad;
    }

    public String getTelefono() {
        return telefono;
    }

    public double getLatitud() {
        return latitud;
    }

    public double getLongitud() {
        return longitud;
    }

    public String getHorario() {
        return horario;
    }

    public String getServicios() {
        return servicios;
    }

    public static List<AgenciaModel> agenciasActivas() {
        return List.of(
                new AgenciaModel(1L, "AGE001", "Agencia EurekaBank Centro", "Centro Histórico de Quito, García Moreno y Sucre", "Quito", "022345678", -0.2201640, -78.5123270, "Lunes a viernes 09:00-17:00", "Cajeros, depósitos, retiros, créditos"),
                new AgenciaModel(2L, "AGE002", "Agencia EurekaBank Norte", "Av. Amazonas y Naciones Unidas", "Quito", "022345679", -0.1756500, -78.4852800, "Lunes a viernes 09:00-17:00", "Cajeros, depósitos, retiros, atención al cliente"),
                new AgenciaModel(3L, "AGE003", "Agencia EurekaBank Valle", "Av. General Rumiñahui, Valle de Los Chillos", "Sangolquí", "022345680", -0.3132500, -78.4451800, "Lunes a viernes 09:00-17:00", "Cajeros, depósitos, retiros, créditos, pagos QR"),
                new AgenciaModel(4L, "AGE004", "Agencia EurekaBank Sur", "Av. Pedro Vicente Maldonado y Morán Valverde", "Quito", "022345681", -0.2874100, -78.5453200, "Lunes a viernes 08:30-16:30", "Cajeros, depósitos, retiros, asesoría estudiantil"),
                new AgenciaModel(5L, "AGE005", "Agencia EurekaBank Cumbayá", "Parque Central de Cumbayá, Av. Interoceánica", "Quito", "022345682", -0.2039600, -78.4317200, "Lunes a viernes 09:00-17:00", "Cajeros, depósitos, retiros, banca preferencial")
        );
    }
}
