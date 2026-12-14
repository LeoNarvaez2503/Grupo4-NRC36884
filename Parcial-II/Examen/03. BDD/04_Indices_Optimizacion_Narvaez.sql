-- ============================================================
-- Indices de cobertura y filtros para optimizar AWS RDS SQL Server
-- Elimina Clustered Index Scans y memory grants (RESOURCE_SEMAPHORE)
-- ============================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

USE [FifaDB_Narvaez]
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PartidosFutbol_FechaHora' AND object_id = OBJECT_ID('dbo.PartidosFutbol'))
    CREATE NONCLUSTERED INDEX [IX_PartidosFutbol_FechaHora]
    ON [dbo].[PartidosFutbol] ([FechaHora], [Codigo])
    INCLUDE ([EquipoLocal], [EquipoVisitante], [EstadioCodigo]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LocalidadesPartido_Partido' AND object_id = OBJECT_ID('dbo.LocalidadesPartido'))
    CREATE NONCLUSTERED INDEX [IX_LocalidadesPartido_Partido]
    ON [dbo].[LocalidadesPartido] ([PartidoCodigo], [Codigo])
    INCLUDE ([Descripcion], [Capacidad], [Disponibilidad], [PrecioBase]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Asientos_Localidad' AND object_id = OBJECT_ID('dbo.Asientos'))
    CREATE NONCLUSTERED INDEX [IX_Asientos_Localidad]
    ON [dbo].[Asientos] ([LocalidadPartidoCodigo], [Fila], [Numero])
    INCLUDE ([CodigoAsiento], [Estado], [TimestampReserva]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Asientos_Reservados' AND object_id = OBJECT_ID('dbo.Asientos'))
    CREATE NONCLUSTERED INDEX [IX_Asientos_Reservados]
    ON [dbo].[Asientos] ([TimestampReserva])
    WHERE [Estado] = N'RESERVADO';
GO

USE [TicketPremiumDB_Narvaez]
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Asientos_Partido' AND object_id = OBJECT_ID('dbo.Asientos'))
    CREATE NONCLUSTERED INDEX [IX_Asientos_Partido]
    ON [dbo].[Asientos] ([PartidoCodigo], [Codigo])
    INCLUDE ([Fila], [Numero], [Estado], [TimestampReserva], [ReservaClienteCedula], [LocalidadCodigo]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Asientos_Reservados' AND object_id = OBJECT_ID('dbo.Asientos'))
    CREATE NONCLUSTERED INDEX [IX_Asientos_Reservados]
    ON [dbo].[Asientos] ([TimestampReserva])
    WHERE [Estado] = N'RESERVADO';
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DetallesFactura_Asiento' AND object_id = OBJECT_ID('dbo.DetallesFactura'))
    CREATE NONCLUSTERED INDEX [IX_DetallesFactura_Asiento]
    ON [dbo].[DetallesFactura] ([AsientoCodigo])
    INCLUDE ([FacturaNumero], [PrecioUnitario], [NombreOcupante], [CedulaOcupante]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DetallesFactura_Factura' AND object_id = OBJECT_ID('dbo.DetallesFactura'))
    CREATE NONCLUSTERED INDEX [IX_DetallesFactura_Factura]
    ON [dbo].[DetallesFactura] ([FacturaNumero])
    INCLUDE ([AsientoCodigo], [PrecioUnitario], [NombreOcupante], [CedulaOcupante]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Facturas_Cliente' AND object_id = OBJECT_ID('dbo.Facturas'))
    CREATE NONCLUSTERED INDEX [IX_Facturas_Cliente]
    ON [dbo].[Facturas] ([ClienteCedula], [Fecha] DESC)
    INCLUDE ([Numero], [Total], [MetodoPago]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Partidos_Estadio' AND object_id = OBJECT_ID('dbo.Partidos'))
    CREATE NONCLUSTERED INDEX [IX_Partidos_Estadio]
    ON [dbo].[Partidos] ([EstadioCodigo], [FechaHora])
    INCLUDE ([Codigo], [EquipoLocal], [EquipoVisitante]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_Email' AND object_id = OBJECT_ID('dbo.Clientes'))
    CREATE NONCLUSTERED INDEX [IX_Clientes_Email]
    ON [dbo].[Clientes] ([Email])
    INCLUDE ([Cedula]);
GO

USE [BancoDB_Narvaez]
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Cuentas_ClienteId' AND object_id = OBJECT_ID('dbo.Cuentas'))
    CREATE NONCLUSTERED INDEX [IX_Cuentas_ClienteId]
    ON [dbo].[Cuentas] ([ClienteId])
    INCLUDE ([Numero], [Tipo], [Saldo]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Movimientos_CuentaFecha' AND object_id = OBJECT_ID('dbo.Movimientos'))
    CREATE NONCLUSTERED INDEX [IX_Movimientos_CuentaFecha]
    ON [dbo].[Movimientos] ([CuentaNumero], [Fecha] DESC)
    INCLUDE ([Tipo], [Monto]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Creditos_ClienteEstado' AND object_id = OBJECT_ID('dbo.Creditos'))
    CREATE NONCLUSTERED INDEX [IX_Creditos_ClienteEstado]
    ON [dbo].[Creditos] ([ClienteId], [Estado])
    INCLUDE ([Codigo], [Monto], [PlazoMeses], [TasaAnual], [FechaAprobacion]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Amortizaciones_Credito' AND object_id = OBJECT_ID('dbo.Amortizaciones'))
    CREATE NONCLUSTERED INDEX [IX_Amortizaciones_Credito]
    ON [dbo].[Amortizaciones] ([CreditoCodigo], [NumeroCuota])
    INCLUDE ([ValorCuota], [InteresPagado], [CapitalPagado], [Saldo], [FechaPago]);
GO

PRINT 'Indices de optimizacion aplicados correctamente en las 3 bases Narvaez.';
GO
