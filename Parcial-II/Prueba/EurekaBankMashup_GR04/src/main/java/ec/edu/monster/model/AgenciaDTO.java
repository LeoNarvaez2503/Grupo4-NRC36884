package ec.edu.monster.model;

import java.math.BigDecimal;

/**
 * DTO público para serializar agencias en /api/agencias sin exponer metadatos internos de JPA.
 */
public class AgenciaDTO {

    private final Long idAgencia;
    private final String codigo;
    private final String nombre;
    private final String direccion;
    private final String ciudad;
    private final String provincia;
    private final String telefono;
    private final String correo;
    private final BigDecimal latitud;
    private final BigDecimal longitud;
    private final String horario;
    private final String servicios;
    private final String estado;

    public AgenciaDTO(Agencia a) {
        this.idAgencia = a.getIdAgencia();
        this.codigo = a.getCodigo();
        this.nombre = a.getNombre();
        this.direccion = a.getDireccion();
        this.ciudad = a.getCiudad();
        this.provincia = a.getProvincia();
        this.telefono = a.getTelefono();
        this.correo = a.getCorreo();
        this.latitud = a.getLatitud();
        this.longitud = a.getLongitud();
        this.horario = a.getHorario();
        this.servicios = a.getServicios();
        this.estado = a.getEstado();
    }

    public Long getIdAgencia() { return idAgencia; }
    public String getCodigo() { return codigo; }
    public String getNombre() { return nombre; }
    public String getDireccion() { return direccion; }
    public String getCiudad() { return ciudad; }
    public String getProvincia() { return provincia; }
    public String getTelefono() { return telefono; }
    public String getCorreo() { return correo; }
    public BigDecimal getLatitud() { return latitud; }
    public BigDecimal getLongitud() { return longitud; }
    public String getHorario() { return horario; }
    public String getServicios() { return servicios; }
    public String getEstado() { return estado; }
}
