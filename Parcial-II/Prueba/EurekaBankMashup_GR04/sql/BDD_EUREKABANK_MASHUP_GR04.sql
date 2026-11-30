-- ============================================================================
-- TALLER MASHUP WEB EUREKABANK MONSTER (PARTE 1) - GRUPO 04 (GR04)
-- DOMINIO: ec.edu.monster | MOTOR: MySQL en AWS RDS
-- Base de datos independiente: eurekabank_mashup_db
-- No modifica ni elimina la base de datos previa eurekabank_db
-- ============================================================================

CREATE DATABASE IF NOT EXISTS eurekabank_mashup_db
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE eurekabank_mashup_db;

-- 1. Tabla clientes
CREATE TABLE IF NOT EXISTS clientes (
    id_cliente BIGINT AUTO_INCREMENT PRIMARY KEY,
    identificacion VARCHAR(20) NOT NULL UNIQUE,
    nombre VARCHAR(80) NOT NULL,
    apellido VARCHAR(80) NOT NULL,
    correo VARCHAR(120) NOT NULL UNIQUE,
    telefono VARCHAR(20),
    fecha_registro TIMESTAMP DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB;

-- 2. Tabla usuarios (contraseñas protegidas con BCrypt)
CREATE TABLE IF NOT EXISTS usuarios (
    id_usuario BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_cliente BIGINT NOT NULL UNIQUE,
    username VARCHAR(50) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    rol VARCHAR(20) NOT NULL DEFAULT 'CLIENTE',
    activo BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT fk_usuario_cliente
        FOREIGN KEY (id_cliente)
        REFERENCES clientes(id_cliente)
) ENGINE=InnoDB;

-- 3. Tabla cuentas
CREATE TABLE IF NOT EXISTS cuentas (
    id_cuenta BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_cliente BIGINT NOT NULL,
    numero_cuenta VARCHAR(30) NOT NULL UNIQUE,
    tipo VARCHAR(30) NOT NULL,
    saldo DECIMAL(15,2) NOT NULL DEFAULT 0.00,
    moneda CHAR(3) NOT NULL DEFAULT 'USD',
    estado VARCHAR(20) NOT NULL DEFAULT 'ACTIVA',
    CONSTRAINT fk_cuenta_cliente
        FOREIGN KEY (id_cliente)
        REFERENCES clientes(id_cliente)
) ENGINE=InnoDB;

-- 4. Tabla movimientos
CREATE TABLE IF NOT EXISTS movimientos (
    id_movimiento BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_cuenta BIGINT NOT NULL,
    tipo VARCHAR(20) NOT NULL,
    valor DECIMAL(15,2) NOT NULL,
    fecha TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    descripcion VARCHAR(255),
    saldo_resultante DECIMAL(15,2) NOT NULL,
    CONSTRAINT fk_movimiento_cuenta
        FOREIGN KEY (id_cuenta)
        REFERENCES cuentas(id_cuenta)
) ENGINE=InnoDB;

-- ============================================================================
-- DATOS DE PRUEBA (Contraseñas hasheadas con BCrypt cost=12)
--   MONSTER -> MONSTER9 (credencial principal obligatoria en mayúsculas)
--   mgarcia -> maria123 (cuenta secundaria para pruebas de aislamiento IDOR)
-- ============================================================================

INSERT INTO clientes (identificacion, nombre, apellido, correo, telefono)
VALUES
    ('1712345678', 'James P.', 'Sullivan (MONSTER)', 'monster@monster.edu.ec', '0991234567'),
    ('1798765432', 'María', 'García', 'maria@gmail.com', '0987654321');

INSERT INTO usuarios (id_cliente, username, password_hash, rol, activo)
VALUES
    (1, 'MONSTER', '$2a$12$5Buec8VZFcv5yZYBnlvOm.RmvfCLx6/FJ5edTSFnhWxd5M8S1H5cO', 'CLIENTE', TRUE),
    (2, 'mgarcia', '$2a$12$.skF.1t7hHv0pMW/0YQOK.MAeHWj9FFaBmp7lHouWwiFZnl2F2hTy', 'CLIENTE', TRUE);

INSERT INTO cuentas (id_cliente, numero_cuenta, tipo, saldo, moneda, estado)
VALUES
    (1, '22000012345', 'AHORROS', 2500.00, 'USD', 'ACTIVA'),
    (1, '22000054321', 'CORRIENTE', 500.00, 'USD', 'INACTIVA'),
    (2, '22000099999', 'AHORROS', 1200.00, 'USD', 'ACTIVA');

INSERT INTO movimientos (id_cuenta, tipo, valor, descripcion, saldo_resultante)
VALUES
    (1, 'DEPOSITO', 2500.00, 'Depósito inicial de prueba', 2500.00),
    (3, 'DEPOSITO', 1200.00, 'Depósito inicial de prueba', 1200.00);
