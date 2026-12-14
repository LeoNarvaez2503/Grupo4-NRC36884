USE [master]
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'BancoDB_Narvaez')
BEGIN
    CREATE DATABASE [BancoDB_Narvaez];
END
GO

USE [BancoDB_Narvaez]
GO

-- ============================================================
-- 1. Clientes
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Clientes')
BEGIN
    CREATE TABLE [dbo].[Clientes] (
        [Id]                UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
        [Cedula]            NVARCHAR(50)    NOT NULL,
        [Nombre]            NVARCHAR(200)   NOT NULL,
        [Apellido]          NVARCHAR(200)   NOT NULL,
        [FechaNacimiento]   DATETIME2       NOT NULL,
        [Genero]            NVARCHAR(50)    NOT NULL,
        [Estado]            NVARCHAR(50)    NOT NULL,
        CONSTRAINT [PK_Clientes] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [UQ_Clientes_Cedula] UNIQUE ([Cedula])
    );
END
GO

-- ============================================================
-- 2. Cuentas
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Cuentas')
BEGIN
    CREATE TABLE [dbo].[Cuentas] (
        [Numero]            NVARCHAR(50)    NOT NULL,
        [ClienteId]         UNIQUEIDENTIFIER NOT NULL,
        [Tipo]              NVARCHAR(50)    NOT NULL,
        [Saldo]             DECIMAL(18,2)   NOT NULL,
        CONSTRAINT [PK_Cuentas] PRIMARY KEY CLUSTERED ([Numero]),
        CONSTRAINT [FK_Cuentas_Clientes_ClienteId] FOREIGN KEY ([ClienteId])
            REFERENCES [dbo].[Clientes] ([Id])
            ON DELETE CASCADE
    );
END
GO

-- ============================================================
-- 3. Movimientos
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Movimientos')
BEGIN
    CREATE TABLE [dbo].[Movimientos] (
        [Codigo]            INT             IDENTITY(1,1) NOT NULL,
        [CuentaNumero]      NVARCHAR(50)    NOT NULL,
        [Tipo]              NVARCHAR(50)    NOT NULL,
        [Monto]             DECIMAL(18,2)   NOT NULL,
        [Fecha]             DATETIME2       NOT NULL,
        CONSTRAINT [PK_Movimientos] PRIMARY KEY CLUSTERED ([Codigo]),
        CONSTRAINT [FK_Movimientos_Cuentas_CuentaNumero] FOREIGN KEY ([CuentaNumero])
            REFERENCES [dbo].[Cuentas] ([Numero])
            ON DELETE CASCADE
    );
END
GO

-- ============================================================
-- 4. Creditos
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Creditos')
BEGIN
    CREATE TABLE [dbo].[Creditos] (
        [Codigo]            INT             IDENTITY(1,1) NOT NULL,
        [ClienteId]         UNIQUEIDENTIFIER NOT NULL,
        [Monto]             DECIMAL(18,2)   NOT NULL,
        [PlazoMeses]        INT             NOT NULL,
        [TasaAnual]         DECIMAL(18,2)   NOT NULL,
        [FechaAprobacion]   DATETIME2       NOT NULL,
        [Estado]            NVARCHAR(50)    NOT NULL,
        CONSTRAINT [PK_Creditos] PRIMARY KEY CLUSTERED ([Codigo]),
        CONSTRAINT [FK_Creditos_Clientes_ClienteId] FOREIGN KEY ([ClienteId])
            REFERENCES [dbo].[Clientes] ([Id])
            ON DELETE CASCADE
    );
END
GO

-- ============================================================
-- 5. Amortizaciones (con columnas completas de la tabla del proyecto)
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Amortizaciones')
BEGIN
    CREATE TABLE [dbo].[Amortizaciones] (
        [Codigo]            INT             IDENTITY(1,1) NOT NULL,
        [CreditoCodigo]     INT             NOT NULL,
        [NumeroCuota]       INT             NOT NULL,
        [ValorCuota]        DECIMAL(18,2)   NOT NULL,
        [InteresPagado]     DECIMAL(18,2)   NOT NULL DEFAULT 0,
        [CapitalPagado]     DECIMAL(18,2)   NOT NULL DEFAULT 0,
        [Saldo]             DECIMAL(18,2)   NOT NULL DEFAULT 0,
        [FechaPago]         DATETIME2       NOT NULL,
        CONSTRAINT [PK_Amortizaciones] PRIMARY KEY CLUSTERED ([Codigo]),
        CONSTRAINT [FK_Amortizaciones_Creditos_CreditoCodigo] FOREIGN KEY ([CreditoCodigo])
            REFERENCES [dbo].[Creditos] ([Codigo])
            ON DELETE CASCADE
    );
END
ELSE
BEGIN
    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Amortizaciones]') AND name = 'InteresPagado')
        ALTER TABLE [dbo].[Amortizaciones] ADD [InteresPagado] DECIMAL(18,2) NOT NULL DEFAULT 0;
    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Amortizaciones]') AND name = 'CapitalPagado')
        ALTER TABLE [dbo].[Amortizaciones] ADD [CapitalPagado] DECIMAL(18,2) NOT NULL DEFAULT 0;
    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Amortizaciones]') AND name = 'Saldo')
        ALTER TABLE [dbo].[Amortizaciones] ADD [Saldo] DECIMAL(18,2) NOT NULL DEFAULT 0;
END
GO

-- ============================================================
-- 6. PagosQRBanco (registro bancario de pagos QR)
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PagosQRBanco')
BEGIN
    CREATE TABLE [dbo].[PagosQRBanco] (
        [Codigo]            INT             IDENTITY(1,1) NOT NULL,
        [CodigoQR]          NVARCHAR(120)   NOT NULL,
        [ClienteId]         UNIQUEIDENTIFIER NOT NULL,
        [CuentaNumero]      NVARCHAR(50)    NULL,
        [Comercio]          NVARCHAR(150)   NOT NULL,
        [ReferenciaFactura] NVARCHAR(50)    NULL,
        [Monto]             DECIMAL(18,2)   NOT NULL,
        [Estado]            NVARCHAR(30)    NOT NULL,
        [Fecha]             DATETIME2       NOT NULL,
        CONSTRAINT [PK_PagosQRBanco] PRIMARY KEY CLUSTERED ([Codigo]),
        CONSTRAINT [FK_PagosQRBanco_Clientes_ClienteId] FOREIGN KEY ([ClienteId])
            REFERENCES [dbo].[Clientes] ([Id])
            ON DELETE CASCADE
    );
END
GO

PRINT 'DDL BancoDB_Narvaez ejecutado correctamente.';
GO
