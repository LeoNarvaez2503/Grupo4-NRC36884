USE [BancoDB_Narvaez]
GO

-- ============================================================
-- Limpiar tablas respetando claves foraneas
-- ============================================================
DELETE FROM [dbo].[PagosQRBanco];
DELETE FROM [dbo].[Amortizaciones];
DELETE FROM [dbo].[Creditos];
DELETE FROM [dbo].[Movimientos];
DELETE FROM [dbo].[Cuentas];
DELETE FROM [dbo].[Clientes];
GO

-- ============================================================
-- Clientes (5 originales de BancoDB + clientes de TicketPremiumDB)
-- ============================================================
INSERT INTO [dbo].[Clientes]
([Cedula], [Nombre], [Apellido], [FechaNacimiento], [Genero], [Estado])
VALUES
(N'1712345678', N'Juan',    N'Perez',   '1981-03-15', N'MASCULINO', N'ACTIVO'),
(N'1712345679', N'Maria',   N'Gomez',   '1996-05-20', N'FEMENINO',  N'ACTIVO'),
(N'1712345680', N'Pedro',   N'Ramirez', '2004-01-10', N'MASCULINO', N'ACTIVO'),
(N'1712345681', N'Ana',     N'Lopez',   '1998-07-22', N'FEMENINO',  N'INACTIVO'),
(N'1712345682', N'Carlos',  N'Ruiz',    '1991-08-05', N'MASCULINO', N'ACTIVO'),
(N'1712345675', N'Monster', N'Admin',   '1990-01-01', N'MASCULINO', N'ACTIVO'),
(N'1718765439', N'Maria',   N'Garcia',  '1985-10-20', N'FEMENINO',  N'ACTIVO'),
(N'1709876542', N'Carlos',  N'Lopez',   '1995-03-08', N'MASCULINO', N'ACTIVO'),
(N'1712345683', N'Ana',     N'Clienta', '2004-07-22', N'FEMENINO',  N'ACTIVO'),
(N'1712345691', N'Pedro',   N'Usuario', '1992-03-15', N'MASCULINO', N'ACTIVO');
GO

-- ============================================================
-- Cuentas
-- ============================================================
INSERT INTO [dbo].[Cuentas] ([Numero], [ClienteId], [Tipo], [Saldo])
SELECT N'CTA-1001', [Id], N'AHORROS',   18500.00 FROM [dbo].[Clientes] WHERE [Cedula] = N'1712345675' UNION ALL
SELECT N'CTA-1002', [Id], N'CORRIENTE', 12400.00 FROM [dbo].[Clientes] WHERE [Cedula] = N'1718765439' UNION ALL
SELECT N'CTA-1003', [Id], N'AHORROS',    9200.00 FROM [dbo].[Clientes] WHERE [Cedula] = N'1712345683' UNION ALL
SELECT N'CTA-1004', [Id], N'AHORROS',   15000.00 FROM [dbo].[Clientes] WHERE [Cedula] = N'1712345678' UNION ALL
SELECT N'CTA-1005', [Id], N'AHORROS',    8500.00 FROM [dbo].[Clientes] WHERE [Cedula] = N'1712345679' UNION ALL
SELECT N'CTA-1006', [Id], N'AHORROS',    1200.00 FROM [dbo].[Clientes] WHERE [Cedula] = N'1712345682' UNION ALL
SELECT N'CTA-1007', [Id], N'AHORROS',    3500.00 FROM [dbo].[Clientes] WHERE [Cedula] = N'1712345680' UNION ALL
SELECT N'CTA-1008', [Id], N'AHORROS',    2000.00 FROM [dbo].[Clientes] WHERE [Cedula] = N'1712345681' UNION ALL
SELECT N'CTA-1009', [Id], N'AHORROS',    6400.00 FROM [dbo].[Clientes] WHERE [Cedula] = N'1712345691' UNION ALL
SELECT N'CTA-1010', [Id], N'CORRIENTE',  7500.00 FROM [dbo].[Clientes] WHERE [Cedula] = N'1709876542';
GO

-- ============================================================
-- Movimientos (ultimos 3 meses respecto a GETDATE() para reglas de credito)
-- Formula: ((PromDepositos3M - PromRetiros3M) * 30%) * 6
-- ============================================================
INSERT INTO [dbo].[Movimientos] ([CuentaNumero], [Tipo], [Monto], [Fecha]) VALUES
-- CTA-1001 Monster Admin (1712345675) -> PromDep=3500, PromRet=500 => Max = $5,400.00
(N'CTA-1001', N'DEPOSITO', 3000.00, DATEADD(DAY, -70, GETDATE())),
(N'CTA-1001', N'DEPOSITO', 3500.00, DATEADD(DAY, -40, GETDATE())),
(N'CTA-1001', N'DEPOSITO', 4000.00, DATEADD(DAY, -5,  GETDATE())),
(N'CTA-1001', N'RETIRO',    500.00, DATEADD(DAY, -45, GETDATE())),
(N'CTA-1001', N'RETIRO',    500.00, DATEADD(DAY, -12, GETDATE())),

-- CTA-1002 Maria Garcia (1718765439) -> PromDep=2500, PromRet=300 => Max = $3,960.00
(N'CTA-1002', N'DEPOSITO', 2400.00, DATEADD(DAY, -55, GETDATE())),
(N'CTA-1002', N'DEPOSITO', 2600.00, DATEADD(DAY, -7,  GETDATE())),
(N'CTA-1002', N'RETIRO',    300.00, DATEADD(DAY, -35, GETDATE())),
(N'CTA-1002', N'RETIRO',    300.00, DATEADD(DAY, -15, GETDATE())),

-- CTA-1003 Ana Clienta (1712345683, F < 25 anios) -> PromDep=2200, PromRet=200 => Max = $3,600.00
(N'CTA-1003', N'DEPOSITO', 2200.00, DATEADD(DAY, -48, GETDATE())),
(N'CTA-1003', N'DEPOSITO', 2200.00, DATEADD(DAY, -4,  GETDATE())),
(N'CTA-1003', N'RETIRO',    200.00, DATEADD(DAY, -20, GETDATE())),

-- CTA-1004 Juan Perez (1712345678) -> PromDep=2900, PromRet=400 => Max = $4,500.00
(N'CTA-1004', N'DEPOSITO', 2800.00, DATEADD(DAY, -60, GETDATE())),
(N'CTA-1004', N'DEPOSITO', 3000.00, DATEADD(DAY, -10, GETDATE())),
(N'CTA-1004', N'RETIRO',    400.00, DATEADD(DAY, -25, GETDATE())),

-- CTA-1005 Maria Gomez (1712345679) -> PromDep=2100, PromRet=300 => Max = $3,240.00
(N'CTA-1005', N'DEPOSITO', 2000.00, DATEADD(DAY, -50, GETDATE())),
(N'CTA-1005', N'DEPOSITO', 2200.00, DATEADD(DAY, -6,  GETDATE())),
(N'CTA-1005', N'RETIRO',    300.00, DATEADD(DAY, -18, GETDATE())),

-- CTA-1006 Carlos Ruiz (1712345682) -> PromDep=500, PromRet=300 => Max = $360.00 (cupo bajo)
(N'CTA-1006', N'DEPOSITO',  500.00, DATEADD(DAY, -45, GETDATE())),
(N'CTA-1006', N'DEPOSITO',  500.00, DATEADD(DAY, -8,  GETDATE())),
(N'CTA-1006', N'RETIRO',    300.00, DATEADD(DAY, -14, GETDATE())),

-- CTA-1007 Pedro Ramirez (1712345680, M < 25 anios) -> Rechazo Regla 3
(N'CTA-1007', N'DEPOSITO', 1000.00, DATEADD(DAY, -5,  GETDATE())),
(N'CTA-1007', N'RETIRO',    100.00, DATEADD(DAY, -20, GETDATE())),

-- CTA-1008 Ana Lopez (1712345681, INACTIVO) -> Rechazo Regla 1
(N'CTA-1008', N'DEPOSITO',  900.00, DATEADD(DAY, -5,  GETDATE())),

-- CTA-1009 Pedro Usuario (1712345691, sin deposito ultimo mes) -> Rechazo Regla 2
(N'CTA-1009', N'DEPOSITO', 2500.00, DATEADD(DAY, -75, GETDATE())),
(N'CTA-1009', N'DEPOSITO', 2500.00, DATEADD(DAY, -50, GETDATE())),
(N'CTA-1009', N'RETIRO',    300.00, DATEADD(DAY, -15, GETDATE())),

-- CTA-1010 Carlos Lopez (1709876542, con credito activo) -> Rechazo Regla 4
(N'CTA-1010', N'DEPOSITO', 2200.00, DATEADD(DAY, -3,  GETDATE())),
(N'CTA-1010', N'RETIRO',    200.00, DATEADD(DAY, -12, GETDATE()));
GO

-- ============================================================
-- Credito Activo de prueba para Carlos Lopez (1709876542) -> Regla 4
-- ============================================================
INSERT INTO [dbo].[Creditos] ([ClienteId], [Monto], [PlazoMeses], [TasaAnual], [FechaAprobacion], [Estado])
SELECT [Id], 450.00, 6, 16.50, DATEADD(DAY, -15, GETDATE()), N'ACTIVO'
FROM [dbo].[Clientes] WHERE [Cedula] = N'1709876542';
GO

DECLARE @credId INT = SCOPE_IDENTITY();
INSERT INTO [dbo].[Amortizaciones] ([CreditoCodigo], [NumeroCuota], [ValorCuota], [InteresPagado], [CapitalPagado], [Saldo], [FechaPago]) VALUES
(@credId, 0,  0.00, 0.00,  0.00, 450.00, DATEADD(DAY, -15, GETDATE())),
(@credId, 1, 78.65, 6.19, 72.46, 377.54, DATEADD(MONTH, 1, DATEADD(DAY, -15, GETDATE()))),
(@credId, 2, 78.65, 5.19, 73.46, 304.08, DATEADD(MONTH, 2, DATEADD(DAY, -15, GETDATE()))),
(@credId, 3, 78.65, 4.18, 74.47, 229.61, DATEADD(MONTH, 3, DATEADD(DAY, -15, GETDATE()))),
(@credId, 4, 78.65, 3.16, 75.49, 154.12, DATEADD(MONTH, 4, DATEADD(DAY, -15, GETDATE()))),
(@credId, 5, 78.65, 2.12, 76.53,  77.59, DATEADD(MONTH, 5, DATEADD(DAY, -15, GETDATE()))),
(@credId, 6, 78.65, 1.07, 77.58,   0.00, DATEADD(MONTH, 6, DATEADD(DAY, -15, GETDATE())));
GO

PRINT 'DML BancoDB_Narvaez ejecutado correctamente.';
GO
