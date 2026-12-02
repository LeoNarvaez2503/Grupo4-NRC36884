-- ============================================================================
-- TALLER MASHUP WEB EUREKABANK MONSTER (PARTES 1, 2 Y 3) - GRUPO 04 (GR04)
-- DOMINIO: ec.edu.monster | MOTOR: MySQL en AWS RDS
-- Base de datos independiente: eurekabank_mashup_db
-- No modifica ni elimina la base de datos previa eurekabank_db
-- ============================================================================

CREATE DATABASE IF NOT EXISTS eurekabank_mashup_db
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE eurekabank_mashup_db;

-- ============================================================================
-- PARTE 1: CORE BANCARIO + CONVERSIÓN MONETARIA (FRANKFURTER API)
-- ============================================================================

CREATE TABLE IF NOT EXISTS clientes (
    id_cliente BIGINT AUTO_INCREMENT PRIMARY KEY,
    identificacion VARCHAR(20) NOT NULL UNIQUE,
    nombre VARCHAR(80) NOT NULL,
    apellido VARCHAR(80) NOT NULL,
    correo VARCHAR(120) NOT NULL UNIQUE,
    telefono VARCHAR(20),
    fecha_registro TIMESTAMP DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS usuarios (
    id_usuario BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_cliente BIGINT NOT NULL UNIQUE,
    username VARCHAR(50) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    rol VARCHAR(20) NOT NULL DEFAULT 'CLIENTE',
    activo BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT fk_usuario_cliente
        FOREIGN KEY (id_cliente) REFERENCES clientes(id_cliente)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS cuentas (
    id_cuenta BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_cliente BIGINT NOT NULL,
    numero_cuenta VARCHAR(30) NOT NULL UNIQUE,
    tipo VARCHAR(30) NOT NULL,
    saldo DECIMAL(15,2) NOT NULL DEFAULT 0.00,
    moneda CHAR(3) NOT NULL DEFAULT 'USD',
    estado VARCHAR(20) NOT NULL DEFAULT 'ACTIVA',
    CONSTRAINT fk_cuenta_cliente
        FOREIGN KEY (id_cliente) REFERENCES clientes(id_cliente)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS movimientos (
    id_movimiento BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_cuenta BIGINT NOT NULL,
    tipo VARCHAR(30) NOT NULL,
    valor DECIMAL(15,2) NOT NULL,
    fecha TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    descripcion VARCHAR(255),
    saldo_resultante DECIMAL(15,2) NOT NULL,
    CONSTRAINT fk_movimiento_cuenta
        FOREIGN KEY (id_cuenta) REFERENCES cuentas(id_cuenta)
) ENGINE=InnoDB;

-- ============================================================================
-- PARTE 2: MÓDULO DE PAGOS MEDIANTE CÓDIGOS QR (ZXING + ACID)
-- ============================================================================

CREATE TABLE IF NOT EXISTS establecimientos (
    id_establecimiento BIGINT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(120) NOT NULL,
    ruc VARCHAR(20) NOT NULL UNIQUE,
    direccion VARCHAR(200),
    telefono VARCHAR(20),
    correo VARCHAR(120),
    id_cuenta_receptora BIGINT NOT NULL,
    estado VARCHAR(20) NOT NULL DEFAULT 'ACTIVO',
    fecha_registro TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_establecimiento_cuenta
        FOREIGN KEY (id_cuenta_receptora) REFERENCES cuentas(id_cuenta),
    CONSTRAINT uq_cuenta_comercio UNIQUE (id_cuenta_receptora)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS codigos_qr (
    id_qr BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_establecimiento BIGINT NOT NULL,
    token CHAR(36) NOT NULL UNIQUE,
    estado VARCHAR(20) NOT NULL DEFAULT 'ACTIVO',
    fecha_creacion TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    fecha_expiracion DATETIME NULL,
    CONSTRAINT fk_qr_establecimiento
        FOREIGN KEY (id_establecimiento) REFERENCES establecimientos(id_establecimiento)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS pagos (
    id_pago BIGINT AUTO_INCREMENT PRIMARY KEY,
    referencia VARCHAR(50) NOT NULL UNIQUE,
    id_cliente BIGINT NOT NULL,
    id_cuenta_origen BIGINT NOT NULL,
    id_establecimiento BIGINT NOT NULL,
    id_qr BIGINT NOT NULL,
    importe DECIMAL(15,2) NOT NULL,
    moneda CHAR(3) NOT NULL DEFAULT 'USD',
    estado VARCHAR(20) NOT NULL DEFAULT 'PENDIENTE',
    clave_idempotencia VARCHAR(64) NOT NULL UNIQUE,
    fecha_pago TIMESTAMP NULL,
    fecha_creacion TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_pago_cliente
        FOREIGN KEY (id_cliente) REFERENCES clientes(id_cliente),
    CONSTRAINT fk_pago_cuenta
        FOREIGN KEY (id_cuenta_origen) REFERENCES cuentas(id_cuenta),
    CONSTRAINT fk_pago_establecimiento
        FOREIGN KEY (id_establecimiento) REFERENCES establecimientos(id_establecimiento),
    CONSTRAINT fk_pago_qr
        FOREIGN KEY (id_qr) REFERENCES codigos_qr(id_qr),
    CONSTRAINT chk_pago_importe CHECK (importe > 0)
) ENGINE=InnoDB;

-- ============================================================================
-- PARTE 3: MASHUP LOCALIZADOR DE AGENCIAS Y MEJOR RUTA (LEAFLET + OSM + OSRM)
-- ============================================================================

CREATE TABLE IF NOT EXISTS agencias (
    id_agencia BIGINT AUTO_INCREMENT PRIMARY KEY,
    codigo VARCHAR(15) NOT NULL UNIQUE,
    nombre VARCHAR(100) NOT NULL,
    direccion VARCHAR(200) NOT NULL,
    ciudad VARCHAR(80) NOT NULL,
    provincia VARCHAR(80) NOT NULL,
    telefono VARCHAR(20),
    correo VARCHAR(120),
    latitud DECIMAL(10,7) NOT NULL,
    longitud DECIMAL(10,7) NOT NULL,
    horario VARCHAR(150),
    servicios VARCHAR(500),
    estado VARCHAR(20) NOT NULL DEFAULT 'ACTIVA',
    fecha_registro TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_agencia_estado (estado),
    CONSTRAINT chk_agencia_estado CHECK (estado IN ('ACTIVA', 'INACTIVA'))
) ENGINE=InnoDB;

-- ============================================================================
-- DATOS DE PRUEBA (Contraseñas hasheadas con BCrypt cost=12)
--   MONSTER -> MONSTER9 (credencial principal obligatoria en mayúsculas)
--   mgarcia -> maria123 (cuenta secundaria para pruebas de aislamiento IDOR)
-- ============================================================================

INSERT INTO clientes (identificacion, nombre, apellido, correo, telefono)
VALUES
    ('1712345678', 'James P.', 'Sullivan (MONSTER)', 'monster@monster.edu.ec', '0991234567'),
    ('1798765432', 'María', 'García', 'maria@gmail.com', '0987654321'),
    ('1799999999001', 'Supermercado', 'TuMonster', 'pagos@tumonster.edu.ec', '022345678'),
    ('1799999999002', 'Cafetería', 'Campus MU', 'cafeteria@monster.edu.ec', '022345679'),
    ('1799999999003', 'Librería', 'Sustos Inactiva', 'libreria@monster.edu.ec', '022345680');

INSERT INTO usuarios (id_cliente, username, password_hash, rol, activo)
VALUES
    (1, 'MONSTER', '$2a$12$5Buec8VZFcv5yZYBnlvOm.RmvfCLx6/FJ5edTSFnhWxd5M8S1H5cO', 'CLIENTE', TRUE),
    (2, 'mgarcia', '$2a$12$.skF.1t7hHv0pMW/0YQOK.MAeHWj9FFaBmp7lHouWwiFZnl2F2hTy', 'CLIENTE', TRUE);

INSERT INTO cuentas (id_cliente, numero_cuenta, tipo, saldo, moneda, estado)
VALUES
    (1, '22000012345', 'AHORROS', 2500.00, 'USD', 'ACTIVA'),
    (1, '22000054321', 'CORRIENTE', 500.00, 'USD', 'INACTIVA'),
    (2, '22000099999', 'AHORROS', 1200.00, 'USD', 'ACTIVA'),
    (3, '99000012345', 'COMERCIAL', 1000.00, 'USD', 'ACTIVA'),
    (4, '99000054321', 'COMERCIAL', 350.00, 'USD', 'ACTIVA'),
    (5, '99000077777', 'COMERCIAL', 100.00, 'USD', 'ACTIVA');

INSERT INTO movimientos (id_cuenta, tipo, valor, descripcion, saldo_resultante)
VALUES
    (1, 'DEPOSITO', 2500.00, 'Depósito inicial de prueba', 2500.00),
    (3, 'DEPOSITO', 1200.00, 'Depósito inicial de prueba', 1200.00),
    (4, 'DEPOSITO', 1000.00, 'Fondo inicial comercial', 1000.00),
    (5, 'DEPOSITO', 350.00, 'Fondo inicial comercial', 350.00);

-- Establecimientos comerciales y códigos QR (Parte 2)
INSERT INTO establecimientos (nombre, ruc, direccion, telefono, correo, id_cuenta_receptora, estado)
VALUES
    ('Supermercado TuMonster', '1799999999001', 'Av. Principal del Campus MU y Calle Central', '022345678', 'pagos@tumonster.edu.ec', 4, 'ACTIVO'),
    ('Cafetería Campus MU', '1799999999002', 'Plaza de los Sustos, Edificio B', '022345679', 'cafeteria@monster.edu.ec', 5, 'ACTIVO'),
    ('Librería Sustos Inactiva', '1799999999003', 'Pabellón Antiguo 101', '022345680', 'libreria@monster.edu.ec', 6, 'INACTIVO');

INSERT INTO codigos_qr (id_establecimiento, token, estado, fecha_expiracion)
VALUES
    (1, 'a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0', 'ACTIVO', NULL),
    (2, 'b4e26c9f-1b32-4d83-9e62-4d8a7c3b02e1', 'ACTIVO', NULL),
    (2, 'c5d37b0a-2c43-4c94-af73-5e9b8d4c13f2', 'ACTIVO', '2025-01-01 00:00:00'),
    (2, 'd6c48a1b-3d54-4ba5-b084-6fac9e5d2403', 'INACTIVO', NULL),
    (3, 'e7b5992c-4e65-4cb6-c195-70bdaf6e3514', 'ACTIVO', NULL);

-- Agencias EurekaBank con coordenadas geográficas válidas en Ecuador (Parte 3)
INSERT INTO agencias (codigo, nombre, direccion, ciudad, provincia, telefono, correo, latitud, longitud, horario, servicios, estado)
VALUES
    ('AGE001', 'Agencia EurekaBank Centro', 'Centro Histórico de Quito, García Moreno y Sucre', 'Quito', 'Pichincha', '022345678', 'centro@monster.edu.ec', -0.2201640, -78.5123270, 'Lunes a viernes 09:00-17:00', 'Cajeros, depósitos, retiros, créditos', 'ACTIVA'),
    ('AGE002', 'Agencia EurekaBank Norte', 'Av. Amazonas y Naciones Unidas', 'Quito', 'Pichincha', '022345679', 'norte@monster.edu.ec', -0.1756500, -78.4852800, 'Lunes a viernes 09:00-17:00', 'Cajeros, depósitos, retiros, atención al cliente', 'ACTIVA'),
    ('AGE003', 'Agencia EurekaBank Valle', 'Av. General Rumiñahui, Valle de Los Chillos', 'Sangolquí', 'Pichincha', '022345680', 'valle@monster.edu.ec', -0.3132500, -78.4451800, 'Lunes a viernes 09:00-17:00', 'Cajeros, depósitos, retiros, créditos, pagos QR', 'ACTIVA'),
    ('AGE004', 'Agencia EurekaBank Sur', 'Av. Pedro Vicente Maldonado y Morán Valverde', 'Quito', 'Pichincha', '022345681', 'sur@monster.edu.ec', -0.2874100, -78.5453200, 'Lunes a viernes 08:30-16:30', 'Cajeros, depósitos, retiros, asesoría estudiantil', 'ACTIVA'),
    ('AGE005', 'Agencia EurekaBank Cumbayá', 'Parque Central de Cumbayá, Av. Interoceánica', 'Quito', 'Pichincha', '022345682', 'cumbaya@monster.edu.ec', -0.2039600, -78.4317200, 'Lunes a viernes 09:00-17:00', 'Cajeros, depósitos, retiros, banca preferencial', 'ACTIVA'),
    ('AGE006', 'Agencia EurekaBank Antigua', 'Sector La Mariscal (Cerrada por remodelación)', 'Quito', 'Pichincha', '022345683', 'antigua@monster.edu.ec', -0.2050000, -78.4920000, 'Cerrada temporalmente', 'Sin atención al público', 'INACTIVA');
