package ec.edu.monster;

import ec.edu.monster.config.JpaUtil;
import ec.edu.monster.integration.ExchangeRateProvider;
import ec.edu.monster.integration.FrankfurterClient;
import ec.edu.monster.model.Cliente;
import ec.edu.monster.model.Conversion;
import ec.edu.monster.model.Cuenta;
import ec.edu.monster.model.Movimiento;
import ec.edu.monster.model.TasaCambio;
import ec.edu.monster.model.Usuario;
import ec.edu.monster.service.ClienteService;
import ec.edu.monster.service.ConversionService;
import ec.edu.monster.service.CuentaService;
import ec.edu.monster.service.MovimientoService;
import jakarta.persistence.EntityManager;
import java.math.BigDecimal;
import java.util.List;
import org.junit.jupiter.api.*;

import static org.junit.jupiter.api.Assertions.*;

/**
 * Pruebas automatizadas del Taller Mashup Web EurekaBank (Tablas 12, 13, 14 y 15).
 * Verifica: Hibernate ORM validate contra AWS RDS, autenticación BCrypt, CP01-CP08,
 * API01-API06 y flujo integrado INT01-INT04.
 */
@TestMethodOrder(MethodOrderer.OrderAnnotation.class)
class EurekaBankMashupGR04Test {

    private static ClienteService clienteService;
    private static CuentaService cuentaService;
    private static MovimientoService movimientoService;
    private static ConversionService conversionService;

    @BeforeAll
    static void setUp() {
        clienteService = new ClienteService();
        cuentaService = new CuentaService();
        movimientoService = new MovimientoService();
        conversionService = new ConversionService();
    }

    @AfterAll
    static void tearDown() {
        // Restaurar el saldo inicial de prueba (USD 2500.00) y limpiar movimientos creados por el test
        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();
            em.createQuery("DELETE FROM Movimiento m WHERE m.descripcion LIKE '[TEST]%'")
                    .executeUpdate();
            Cuenta cuentaPrincipal = em.find(Cuenta.class, 1L);
            if (cuentaPrincipal != null) {
                cuentaPrincipal.setSaldo(new BigDecimal("2500.00"));
            }
            em.getTransaction().commit();
        } finally {
            em.close();
        }
        JpaUtil.close();
    }

    // --- TABLA 12: Conexión MySQL AWS RDS + Hibernate validate + Autenticación BCrypt ---

    @Test
    @Order(1)
    void tabla12_conexionHibernateYAutenticacionBCrypt() {
        Usuario valido = clienteService.autenticar("MONSTER", "MONSTER9");
        assertNotNull(valido, "Debe autenticar al usuario MONSTER con contraseña MONSTER9 (hash BCrypt real)");
        assertEquals("MONSTER", valido.getUsername());
        assertEquals("CLIENTE", valido.getRol());
        assertEquals("James P. Sullivan (MONSTER)", valido.getCliente().getNombreCompleto());

        // Validar respeto estricto de mayúsculas en MONSTER / MONSTER9
        assertNull(clienteService.autenticar("monster", "MONSTER9"),
                "Debe rechazar usuario en minúsculas (monster)");
        assertNull(clienteService.autenticar("MONSTER", "monster9"),
                "Debe rechazar contraseña en minúsculas (monster9)");
        assertNull(clienteService.autenticar("MONSTER", "clave_incorrecta"),
                "Debe rechazar contraseña incorrecta");
        assertNull(clienteService.autenticar("no_existe", "MONSTER9"),
                "Debe rechazar usuario inexistente");

        Cliente cliente = clienteService.obtenerPorId(1L);
        assertNotNull(cliente);
        assertEquals("1712345678", cliente.getIdentificacion());

        // Aislamiento entre clientes (autorización por propiedad de cuenta)
        assertTrue(cuentaService.perteneceAlCliente(1L, 1L));
        assertFalse(cuentaService.perteneceAlCliente(3L, 1L),
                "La cuenta 3 pertenece a María García, no a MONSTER");
        assertThrows(SecurityException.class,
                () -> movimientoService.listarPorCuentaAutorizada(3L, 1L));
    }

    // --- TABLA 13: Operaciones Bancarias (CP01 - CP08) ---

    @Test
    @Order(2)
    void cp01_consultarSaldoInicial() {
        Cuenta cuenta = cuentaService.buscarPorId(1L);
        assertNotNull(cuenta);
        assertEquals("22000012345", cuenta.getNumeroCuenta());
        assertEquals(0, new BigDecimal("2500.00").compareTo(cuenta.getSaldo()));
        assertEquals("USD", cuenta.getMoneda());
        assertEquals("ACTIVA", cuenta.getEstado());
    }

    @Test
    @Order(3)
    void cp02_depositar500() {
        cuentaService.depositar(1L, new BigDecimal("500.00"), "[TEST] CP02 Depósito 500");
        Cuenta cuenta = cuentaService.buscarPorId(1L);
        assertEquals(0, new BigDecimal("3000.00").compareTo(cuenta.getSaldo()));

        List<Movimiento> movs = movimientoService.listarPorCuentaAutorizada(1L, 1L);
        assertFalse(movs.isEmpty());
        assertEquals("DEPOSITO", movs.get(0).getTipo());
        assertEquals(0, new BigDecimal("3000.00").compareTo(movs.get(0).getSaldoResultante()));
    }

    @Test
    @Order(4)
    void cp03_retirar300() {
        cuentaService.retirar(1L, new BigDecimal("300.00"), "[TEST] CP03 Retiro 300");
        Cuenta cuenta = cuentaService.buscarPorId(1L);
        assertEquals(0, new BigDecimal("2700.00").compareTo(cuenta.getSaldo()));

        List<Movimiento> movs = movimientoService.listarPorCuentaAutorizada(1L, 1L);
        assertEquals("RETIRO", movs.get(0).getTipo());
        assertEquals(0, new BigDecimal("2700.00").compareTo(movs.get(0).getSaldoResultante()));
    }

    @Test
    @Order(5)
    void cp04_retirarMasDelSaldoRechazado() {
        IllegalArgumentException ex = assertThrows(
                IllegalArgumentException.class,
                () -> cuentaService.retirar(1L, new BigDecimal("5000.00"), "[TEST] CP04")
        );
        assertTrue(ex.getMessage().toLowerCase().contains("insuficiente"));
    }

    @Test
    @Order(6)
    void cp05_depositarValorNegativoRechazado() {
        assertThrows(
                IllegalArgumentException.class,
                () -> cuentaService.depositar(1L, new BigDecimal("-100.00"), "[TEST] CP05")
        );
    }

    @Test
    @Order(7)
    void cp06_retirarValorCeroRechazado() {
        assertThrows(
                IllegalArgumentException.class,
                () -> cuentaService.retirar(1L, BigDecimal.ZERO, "[TEST] CP06")
        );
    }

    @Test
    @Order(8)
    void cp07_operarCuentaInexistenteRechazado() {
        assertThrows(
                IllegalArgumentException.class,
                () -> cuentaService.depositar(999999L, new BigDecimal("10.00"), "[TEST] CP07")
        );
    }

    @Test
    @Order(9)
    void cp08_operarCuentaInactivaRechazado() {
        IllegalArgumentException ex = assertThrows(
                IllegalArgumentException.class,
                () -> cuentaService.depositar(2L, new BigDecimal("10.00"), "[TEST] CP08")
        );
        assertTrue(ex.getMessage().toLowerCase().contains("activa"));
    }

    // --- TABLA 14: Servicio REST Externo Frankfurter (API01 - API06) ---

    @Test
    @Order(10)
    void api01_api02_api03_consultarTasasYConvertir() {
        FrankfurterClient client = new FrankfurterClient();

        // API01: USD -> EUR
        TasaCambio usdEur = client.obtenerTasaCambio("USD", "EUR");
        assertNotNull(usdEur.getTasa());
        assertTrue(usdEur.getTasa().compareTo(BigDecimal.ZERO) > 0);
        assertNotNull(usdEur.getFecha());

        // API02: EUR -> USD
        TasaCambio eurUsd = client.obtenerTasaCambio("EUR", "USD");
        assertNotNull(eurUsd.getTasa());
        assertTrue(eurUsd.getTasa().compareTo(BigDecimal.ZERO) > 0);

        // API03: Convertir USD 100 a EUR
        Conversion conv = conversionService.convertirConDetalle(new BigDecimal("100.00"), "USD", "EUR");
        assertTrue(conv.getResultado().compareTo(BigDecimal.ZERO) > 0);
        assertEquals("USD", conv.getMonedaOrigen());
        assertEquals("EUR", conv.getMonedaDestino());
    }

    @Test
    @Order(11)
    void api04_monedaNoAdmitidaErrorControlado() {
        assertThrows(
                IllegalArgumentException.class,
                () -> conversionService.convertir(new BigDecimal("100.00"), "USD", "ZZZ")
        );
        assertThrows(
                IllegalArgumentException.class,
                () -> conversionService.convertir(new BigDecimal("100.00"), "USD", "123")
        );
    }

    @Test
    @Order(12)
    void api05_indisponibilidadApiErrorControlado() {
        ExchangeRateProvider proveedorCaido = (o, d) -> {
            throw new IllegalStateException("Servicio externo Frankfurter no disponible");
        };
        ConversionService serviceCaido = new ConversionService(proveedorCaido);
        IllegalStateException ex = assertThrows(
                IllegalStateException.class,
                () -> serviceCaido.convertirConDetalle(new BigDecimal("100.00"), "USD", "EUR")
        );
        assertTrue(ex.getMessage().toLowerCase().contains("no disponible"));
    }

    @Test
    @Order(13)
    void api06_monedasIgualesDevuelveImporteOriginal() {
        Conversion conv = conversionService.convertirConDetalle(new BigDecimal("2500.00"), "USD", "USD");
        assertEquals(0, new BigDecimal("2500.00").compareTo(conv.getResultado()));
        assertEquals(0, BigDecimal.ONE.compareTo(conv.getTasa()));
    }

    // --- TABLA 15: Integración Mashup (INT01 - INT04) ---

    @Test
    @Order(14)
    void int01_a_int04_integracionMysqlYFrankfurter() {
        // Fuente 1: MySQL AWS RDS (saldo actual tras CP02 y CP03 = USD 2700.00)
        Cuenta cuenta = cuentaService.buscarPorId(1L);
        assertEquals(0, new BigDecimal("2700.00").compareTo(cuenta.getSaldo()));

        // Fuente 2: Frankfurter API REST
        Conversion conv = conversionService.convertirConDetalle(cuenta.getSaldo(), cuenta.getMoneda(), "EUR");

        // INT01 & INT02: Saldo + tasa + saldo convertido
        assertNotNull(conv.getTasa());
        assertTrue(conv.getResultado().compareTo(BigDecimal.ZERO) > 0);
        // INT04: Fecha de referencia de la cotización
        assertNotNull(conv.getFechaReferencia());
        assertFalse(conv.getFechaReferencia().isBlank());
    }
}
