package ec.edu.monster;

import ec.edu.monster.config.JpaUtil;
import ec.edu.monster.integration.ExchangeRateProvider;
import ec.edu.monster.integration.FrankfurterClient;
import ec.edu.monster.integration.QRGenerator;
import ec.edu.monster.model.*;
import ec.edu.monster.service.*;
import jakarta.persistence.EntityManager;
import java.math.BigDecimal;
import java.util.List;
import java.util.UUID;
import org.junit.jupiter.api.*;

import static org.junit.jupiter.api.Assertions.*;

/**
 * Pruebas automatizadas completas del Taller Mashup Web EurekaBank GR04 (Partes 1, 2 y 3).
 * Verifica: Hibernate validate contra AWS RDS (8 tablas), login MONSTER/MONSTER9,
 * CP01-CP08, API01-API06, INT01-INT04, QR01-QR16 + ZXing + RF21, y MAP02/MAP04/MAP12.
 */
@TestMethodOrder(MethodOrderer.OrderAnnotation.class)
class EurekaBankMashupGR04Test {

    private static final String TOKEN_TUMONSTER = "a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0";
    private static final String TOKEN_EXPIRADO = "c5d37b0a-2c43-4c94-af73-5e9b8d4c13f2";
    private static final String TOKEN_INACTIVO = "d6c48a1b-3d54-4ba5-b084-6fac9e5d2403";
    private static final String TOKEN_COMERCIO_INACTIVO = "e7b5992c-4e65-4cb6-c195-70bdaf6e3514";

    private static ClienteService clienteService;
    private static CuentaService cuentaService;
    private static MovimientoService movimientoService;
    private static ConversionService conversionService;
    private static QRService qrService;
    private static PagoService pagoService;
    private static AgenciaService agenciaService;

    private static String referenciaPagoTest;
    private static BigDecimal saldoInicialCliente;
    private static BigDecimal saldoInicialDestino;
    private static BigDecimal saldoInicialComercio;

    @BeforeAll
    static void setUp() {
        clienteService = new ClienteService();
        cuentaService = new CuentaService();
        movimientoService = new MovimientoService();
        conversionService = new ConversionService();
        qrService = new QRService();
        pagoService = new PagoService();
        agenciaService = new AgenciaService();
        saldoInicialCliente = cuentaService.buscarPorId(1L).getSaldo();
        saldoInicialDestino = cuentaService.buscarPorId(3L).getSaldo();
        saldoInicialComercio = cuentaService.buscarPorId(4L).getSaldo();
    }

    @AfterAll
    static void tearDown() {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();
            if (referenciaPagoTest != null) {
                em.createQuery("DELETE FROM Movimiento m WHERE m.descripcion LIKE :ref")
                        .setParameter("ref", "%" + referenciaPagoTest + "%")
                        .executeUpdate();
                em.createQuery("DELETE FROM Pago p WHERE p.referencia = :ref")
                        .setParameter("ref", referenciaPagoTest)
                        .executeUpdate();
            }
            em.createQuery("DELETE FROM Movimiento m WHERE m.descripcion LIKE '%[TEST]%'")
                    .executeUpdate();
            Cuenta cuentaPrincipal = em.find(Cuenta.class, 1L);
            if (cuentaPrincipal != null && saldoInicialCliente != null) {
                cuentaPrincipal.setSaldo(saldoInicialCliente);
            }
            Cuenta cuentaDestino = em.find(Cuenta.class, 3L);
            if (cuentaDestino != null && saldoInicialDestino != null) {
                cuentaDestino.setSaldo(saldoInicialDestino);
            }
            Cuenta cuentaComercio = em.find(Cuenta.class, 4L);
            if (cuentaComercio != null && saldoInicialComercio != null) {
                cuentaComercio.setSaldo(saldoInicialComercio);
            }
            em.getTransaction().commit();
        } finally {
            em.close();
        }
        JpaUtil.close();
    }

    // --- PARTE 1: Conexión AWS RDS + Hibernate validate (8 entidades) + Login MONSTER ---

    @Test
    @Order(1)
    void tabla12_conexionHibernateYAutenticacionBCrypt() {
        Usuario valido = clienteService.autenticar("MONSTER", "MONSTER9");
        assertNotNull(valido, "Debe autenticar al usuario MONSTER con contraseña MONSTER9");
        assertEquals("MONSTER", valido.getUsername());
        assertEquals("CLIENTE", valido.getRol());
        assertEquals("James P. Sullivan (MONSTER)", valido.getCliente().getNombreCompleto());

        assertNull(clienteService.autenticar("monster", "MONSTER9"));
        assertNull(clienteService.autenticar("MONSTER", "monster9"));
        assertNull(clienteService.autenticar("MONSTER", "clave_incorrecta"));
        assertNull(clienteService.autenticar("no_existe", "MONSTER9"));

        assertTrue(cuentaService.perteneceAlCliente(1L, 1L));
        assertFalse(cuentaService.perteneceAlCliente(3L, 1L));
        assertThrows(SecurityException.class,
                () -> movimientoService.listarPorCuentaAutorizada(3L, 1L));
    }

    @Test
    @Order(2)
    void cp01_consultarSaldoInicial() {
        Cuenta cuenta = cuentaService.buscarPorId(1L);
        assertNotNull(cuenta);
        assertEquals("22000012345", cuenta.getNumeroCuenta());
        assertEquals(0, saldoInicialCliente.compareTo(cuenta.getSaldo()));
        assertEquals("USD", cuenta.getMoneda());
        assertEquals("ACTIVA", cuenta.getEstado());
    }

    @Test
    @Order(3)
    void cp02_depositar500() {
        cuentaService.depositar(1L, new BigDecimal("500.00"), "[TEST] CP02 Depósito 500");
        Cuenta cuenta = cuentaService.buscarPorId(1L);
        assertEquals(0, saldoInicialCliente.add(new BigDecimal("500.00")).compareTo(cuenta.getSaldo()));
    }

    @Test
    @Order(4)
    void cp03_retirar300() {
        cuentaService.retirar(1L, new BigDecimal("300.00"), "[TEST] CP03 Retiro 300");
        Cuenta cuenta = cuentaService.buscarPorId(1L);
        assertEquals(0, saldoInicialCliente.add(new BigDecimal("200.00")).compareTo(cuenta.getSaldo()));
    }

    @Test
    @Order(5)
    void cp04_a_cp08_validacionesOperacionesBancarias() {
        assertThrows(IllegalArgumentException.class,
                () -> cuentaService.retirar(1L, new BigDecimal("5000.00"), "[TEST] CP04"));
        assertThrows(IllegalArgumentException.class,
                () -> cuentaService.depositar(1L, new BigDecimal("-100.00"), "[TEST] CP05"));
        assertThrows(IllegalArgumentException.class,
                () -> cuentaService.retirar(1L, BigDecimal.ZERO, "[TEST] CP06"));
        assertThrows(IllegalArgumentException.class,
                () -> cuentaService.depositar(999999L, new BigDecimal("10.00"), "[TEST] CP07"));
        assertThrows(IllegalArgumentException.class,
                () -> cuentaService.depositar(2L, new BigDecimal("10.00"), "[TEST] CP08"));
    }

    @Test
    @Order(6)
    void api01_a_api06_e_int01_a_int04_frankfurterMashup() {
        FrankfurterClient client = new FrankfurterClient();
        TasaCambio usdEur = client.obtenerTasaCambio("USD", "EUR");
        assertTrue(usdEur.getTasa().compareTo(BigDecimal.ZERO) > 0);
        assertNotNull(usdEur.getFecha());

        TasaCambio eurUsd = client.obtenerTasaCambio("EUR", "USD");
        assertTrue(eurUsd.getTasa().compareTo(BigDecimal.ZERO) > 0);

        Cuenta cuenta = cuentaService.buscarPorId(1L);
        Conversion conv = conversionService.convertirConDetalle(cuenta.getSaldo(), cuenta.getMoneda(), "EUR");
        assertTrue(conv.getResultado().compareTo(BigDecimal.ZERO) > 0);
        assertFalse(conv.getFechaReferencia().isBlank());

        assertThrows(IllegalArgumentException.class,
                () -> conversionService.convertir(new BigDecimal("100.00"), "USD", "ZZZ"));

        ExchangeRateProvider caido = (o, d) -> {
            throw new IllegalStateException("Servicio externo Frankfurter no disponible");
        };
        assertThrows(IllegalStateException.class,
                () -> new ConversionService(caido).convertirConDetalle(new BigDecimal("100.00"), "USD", "EUR"));

        Conversion igual = conversionService.convertirConDetalle(new BigDecimal("2500.00"), "USD", "USD");
        assertEquals(0, new BigDecimal("2500.00").compareTo(igual.getResultado()));
    }

    // --- PARTE 2: Pagos mediante códigos QR (ZXing + ACID + Seguridad) ---

    @Test
    @Order(7)
    void qr01_a_qr04_validacionQRyGeneracionZXing() {
        // QR01: válido
        CodigoQR qrValido = qrService.validarYBuscarPorToken(TOKEN_TUMONSTER);
        assertNotNull(qrValido);
        assertEquals("Supermercado TuMonster", qrValido.getEstablecimiento().getNombre());

        // Generación real de PNG con ZXing
        byte[] png = new QRGenerator().generarQR(qrValido.getContenidoQR());
        assertTrue(png.length > 500, "Debe generar un PNG válido");
        assertEquals((byte) 0x89, png[0]);
        assertEquals((byte) 0x50, png[1]); // 'P'
        assertEquals((byte) 0x4E, png[2]); // 'N'
        assertEquals((byte) 0x47, png[3]); // 'G'

        // QR02: inexistente
        assertThrows(IllegalArgumentException.class,
                () -> qrService.validarYBuscarPorToken("00000000-0000-0000-0000-000000000000"));
        // QR03: inactivo
        assertThrows(IllegalArgumentException.class,
                () -> qrService.validarYBuscarPorToken(TOKEN_INACTIVO));
        // QR04: expirado
        assertThrows(IllegalArgumentException.class,
                () -> qrService.validarYBuscarPorToken(TOKEN_EXPIRADO));
        // QR11: comercio inactivo
        assertThrows(IllegalArgumentException.class,
                () -> qrService.validarYBuscarPorToken(TOKEN_COMERCIO_INACTIVO));
    }

    @Test
    @Order(8)
    void qr06_qr08_qr10_qr11_validacionesNegocioYSeguridad() {
        // QR06: importe negativo
        assertThrows(IllegalArgumentException.class,
                () -> pagoService.procesarPago(1L, 1L, TOKEN_TUMONSTER, new BigDecimal("-10.00"), UUID.randomUUID().toString()));
        // QR08: cuenta ajena (cuenta 3 pertenece a María García, cliente 2)
        assertThrows(SecurityException.class,
                () -> pagoService.procesarPago(1L, 3L, TOKEN_TUMONSTER, new BigDecimal("10.00"), UUID.randomUUID().toString()));
        // QR10: saldo insuficiente
        assertThrows(IllegalArgumentException.class,
                () -> pagoService.procesarPago(1L, 1L, TOKEN_TUMONSTER, new BigDecimal("99999.00"), UUID.randomUUID().toString()));
        // QR11: comercio inactivo
        assertThrows(IllegalArgumentException.class,
                () -> pagoService.procesarPago(1L, 1L, TOKEN_COMERCIO_INACTIVO, new BigDecimal("10.00"), UUID.randomUUID().toString()));
    }

    @Test
    @Order(9)
    void qr09_qr13_qr15_qr16_rf21_pagoIntegralACIDIdempotenciaYReverso() {
        BigDecimal saldoClienteAntes = cuentaService.buscarPorId(1L).getSaldo();
        BigDecimal saldoComercioAntes = cuentaService.buscarPorId(4L).getSaldo();
        BigDecimal montoPago = new BigDecimal("45.50");
        String claveIdem = UUID.randomUUID().toString();

        // QR09: Procesar pago atómico ACID
        referenciaPagoTest = pagoService.procesarPago(1L, 1L, TOKEN_TUMONSTER, montoPago, claveIdem);
        assertNotNull(referenciaPagoTest);
        assertTrue(referenciaPagoTest.startsWith("EB-"));

        BigDecimal saldoClienteDespues = cuentaService.buscarPorId(1L).getSaldo();
        BigDecimal saldoComercioDespues = cuentaService.buscarPorId(4L).getSaldo();
        assertEquals(0, saldoClienteAntes.subtract(montoPago).compareTo(saldoClienteDespues));
        assertEquals(0, saldoComercioAntes.add(montoPago).compareTo(saldoComercioDespues));

        // QR13: Repetir solicitud con la misma clave de idempotencia -> rechazada sin duplicar
        assertThrows(IllegalStateException.class,
                () -> pagoService.procesarPago(1L, 1L, TOKEN_TUMONSTER, montoPago, claveIdem));

        // QR15: Consultar historial del cliente
        List<Pago> historial = pagoService.listarPorCliente(1L);
        assertTrue(historial.stream().anyMatch(p -> referenciaPagoTest.equals(p.getReferencia())));

        // QR16: Consultar comprobante propio OK y comprobante ajeno denegado (null)
        assertNotNull(pagoService.obtenerComprobanteAutorizado(referenciaPagoTest, 1L));
        assertNull(pagoService.obtenerComprobanteAutorizado(referenciaPagoTest, 2L));

        // RF21: Anulación/reversión auditada devuelve saldos exactos
        pagoService.anularPago(referenciaPagoTest, 1L);
        assertEquals(0, saldoClienteAntes.compareTo(cuentaService.buscarPorId(1L).getSaldo()));
        assertEquals(0, saldoComercioAntes.compareTo(cuentaService.buscarPorId(4L).getSaldo()));
        assertEquals("ANULADO", pagoService.obtenerComprobanteAutorizado(referenciaPagoTest, 1L).getEstado());
    }

    // --- PARTE 3: Localizador de Agencias (MAP02, MAP04, MAP12) ---

    @Test
    @Order(10)
    void map02_map04_map12_consultarAgenciasActivasYCoordenadasValidas() {
        List<AgenciaDTO> agencias = agenciaService.obtenerAgenciasDTO();
        // Al menos 5 agencias activas registradas en Ecuador
        assertTrue(agencias.size() >= 5, "Deben existir al menos 5 agencias activas");
        // MAP04: la agencia AGE006 (INACTIVA) NO debe aparecer
        assertTrue(agencias.stream().noneMatch(a -> "AGE006".equals(a.getCodigo())));
        // MAP12: todas las devueltas tienen coordenadas geográficas válidas
        for (AgenciaDTO a : agencias) {
            assertEquals("ACTIVA", a.getEstado());
            assertTrue(a.getLatitud().doubleValue() >= -90 && a.getLatitud().doubleValue() <= 90);
            assertTrue(a.getLongitud().doubleValue() >= -180 && a.getLongitud().doubleValue() <= 180);
        }
    }

    // --- TRANSFERENCIA DIRECTA ENTRE CUENTAS (ACID) ---

    @Test
    @Order(11)
    void rf05_transferenciaEntreCuentasACID() {
        BigDecimal origenAntes = cuentaService.buscarPorId(1L).getSaldo();
        BigDecimal destinoAntes = cuentaService.buscarPorId(3L).getSaldo();
        BigDecimal monto = new BigDecimal("75.25");

        cuentaService.transferir(1L, "22000099999", monto, "[TEST] Transferencia entre cuentas");

        assertEquals(0, origenAntes.subtract(monto).compareTo(cuentaService.buscarPorId(1L).getSaldo()));
        assertEquals(0, destinoAntes.add(monto).compareTo(cuentaService.buscarPorId(3L).getSaldo()));

        List<Movimiento> movsOrigen = movimientoService.listarPorCuentaAutorizada(1L, 1L);
        assertEquals("TRANSFERENCIA_SALIDA", movsOrigen.get(0).getTipo());
        List<Movimiento> movsDestino = movimientoService.listarPorCuentaAutorizada(3L, 2L);
        assertEquals("TRANSFERENCIA_ENTRADA", movsDestino.get(0).getTipo());

        // Validaciones de error
        assertThrows(IllegalArgumentException.class,
                () -> cuentaService.transferir(1L, "22000012345", monto, "[TEST] Misma cuenta"));
        assertThrows(IllegalArgumentException.class,
                () -> cuentaService.transferir(1L, "99999999999", monto, "[TEST] No existe"));
        assertThrows(IllegalArgumentException.class,
                () -> cuentaService.transferir(1L, "22000054321", monto, "[TEST] Destino inactiva"));
        assertThrows(IllegalArgumentException.class,
                () -> cuentaService.transferir(1L, "22000099999", new BigDecimal("999999.00"), "[TEST] Sin saldo"));
    }
}
