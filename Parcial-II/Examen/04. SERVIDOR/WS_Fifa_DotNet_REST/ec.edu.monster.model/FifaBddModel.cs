using System.Globalization;
using Microsoft.Data.SqlClient;

namespace ec.edu.monster.model
{
    public class FifaBddModel
    {
        // Compatibilidad con bases que aún tienen el calendario original de demostración.
        private static DateTime FechaPartidoDemo(DateTime fecha) =>
            fecha >= new DateTime(2026, 6, 11) && fecha < new DateTime(2026, 7, 20)
                ? fecha.AddYears(1)
                : fecha;

        public static string ConnectionString { get; set; } = string.Empty;
        public static string FechaReferenciaConfig { get; set; } = "NOW";
        private static readonly object CacheLock = new();
        private static List<PartidoFifaDto>? _partidosCache;
        private static DateTime _partidosCacheExpira = DateTime.MinValue;
        private static DateTime _ultimaLimpiezaReservas = DateTime.MinValue;

        public static void InvalidarCachePartidos()
        {
            lock (CacheLock)
            {
                _partidosCache = null;
                _partidosCacheExpira = DateTime.MinValue;
            }
        }

        public static DateTime ObtenerFechaReferencia()
        {
            string raw = (FechaReferenciaConfig ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(raw) || raw.Equals("NOW", StringComparison.OrdinalIgnoreCase))
                return DateTime.Now.Date;

            string[] formatos = { "dd/MM/yyyy", "dd/MM/yyyy HH:mm", "yyyy-MM-dd", "yyyy-MM-ddTHH:mm:ss" };
            if (DateTime.TryParseExact(raw, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return dt;

            return DateTime.Today;
        }

        private SqlConnection AbrirConexion()
        {
            var conn = new SqlConnection(ConnectionString);
            conn.Open();
            return conn;
        }

        public bool ProbarConexion(out string detalle)
        {
            try
            {
                using var conn = AbrirConexion();
                using var cmd = new SqlCommand("SELECT COUNT(*) FROM [dbo].[PartidosFutbol]", conn);
                int total = Convert.ToInt32(cmd.ExecuteScalar());
                detalle = $"Conectado a FifaDB_Narvaez ({total} partidos)";
                return true;
            }
            catch (Exception ex)
            {
                detalle = ex.Message;
                return false;
            }
        }

        private static void LiberarReservasExpiradas(SqlConnection conn, SqlTransaction? tx = null, bool forzar = false)
        {
            if (!forzar && DateTime.UtcNow < _ultimaLimpiezaReservas.AddSeconds(60))
                return;
            _ultimaLimpiezaReservas = DateTime.UtcNow;

            const string sql = @"
                UPDATE [dbo].[Asientos]
                SET [Estado] = N'LIBRE', [TimestampReserva] = NULL
                WHERE [Estado] = N'RESERVADO'
                  AND [TimestampReserva] IS NOT NULL
                  AND [TimestampReserva] < DATEADD(MINUTE, -15, GETDATE());";
            using var cmd = new SqlCommand(sql, conn, tx);
            cmd.ExecuteNonQuery();
        }

        public List<PartidoFifaDto> ListarPartidosDisponibles()
        {
            lock (CacheLock)
            {
                if (_partidosCache != null && DateTime.UtcNow < _partidosCacheExpira)
                    return _partidosCache.ToList();
            }

            var lista = new List<PartidoFifaDto>();
            var dispPorPartido = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            DateTime fechaRef = ObtenerFechaReferencia();

            using var conn = AbrirConexion();
            // Dos lecturas simples por indice en un solo roundtrip: 0 memory grant (sin GROUP BY / HASH / SORT en SQL Server)
            const string sql = @"
                SELECT [Codigo], [EquipoLocal], [EquipoVisitante], [FechaHora], [EstadioCodigo]
                FROM [dbo].[PartidosFutbol]
                WHERE [FechaHora] >= @FechaRef OR ([FechaHora] >= '20260611' AND [FechaHora] < '20260720');

                SELECT [PartidoCodigo], [Disponibilidad]
                FROM [dbo].[LocalidadesPartido];";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@FechaRef", fechaRef);
            using var rd = cmd.ExecuteReader();
            var raw = new List<(string Cod, string Loc, string Vis, DateTime Fh, string Est)>();
            while (rd.Read())
            {
                var fecha = FechaPartidoDemo(rd.GetDateTime(3));
                if (fecha >= fechaRef)
                    raw.Add((rd.GetString(0), rd.GetString(1), rd.GetString(2), fecha, rd.GetString(4)));
            }
            if (rd.NextResult())
            {
                while (rd.Read())
                {
                    string parCod = rd.GetString(0);
                    int disp = rd.GetInt32(1);
                    dispPorPartido[parCod] = dispPorPartido.TryGetValue(parCod, out int cur) ? cur + disp : disp;
                }
            }

            foreach (var r in raw.OrderBy(x => x.Fh).ThenBy(x => x.Cod, StringComparer.Ordinal))
            {
                lista.Add(new PartidoFifaDto
                {
                    Codigo = r.Cod,
                    EquipoLocal = r.Loc,
                    EquipoVisitante = r.Vis,
                    FechaHora = r.Fh.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                    FechaHoraIso = r.Fh.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                    EstadioCodigo = r.Est,
                    TotalDisponibles = dispPorPartido.TryGetValue(r.Cod, out int tot) ? tot : 0
                });
            }

            lock (CacheLock)
            {
                _partidosCache = lista;
                _partidosCacheExpira = DateTime.UtcNow.AddSeconds(20);
            }
            return lista.ToList();
        }

        public PartidoFifaDto? ObtenerPartido(string codigoPartido)
        {
            using var conn = AbrirConexion();
            const string sql = @"
                SELECT p.[Codigo], p.[EquipoLocal], p.[EquipoVisitante], p.[FechaHora], p.[EstadioCodigo],
                       ISNULL(SUM(lp.[Disponibilidad]), 0)
                FROM [dbo].[PartidosFutbol] p
                LEFT JOIN [dbo].[LocalidadesPartido] lp ON lp.[PartidoCodigo] = p.[Codigo]
                WHERE p.[Codigo] = @Codigo
                GROUP BY p.[Codigo], p.[EquipoLocal], p.[EquipoVisitante], p.[FechaHora], p.[EstadioCodigo];";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Codigo", codigoPartido);
            using var rd = cmd.ExecuteReader();
            if (!rd.Read()) return null;
            DateTime fh = FechaPartidoDemo(rd.GetDateTime(3));
            return new PartidoFifaDto
            {
                Codigo = rd.GetString(0),
                EquipoLocal = rd.GetString(1),
                EquipoVisitante = rd.GetString(2),
                FechaHora = fh.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                FechaHoraIso = fh.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                EstadioCodigo = rd.GetString(4),
                TotalDisponibles = rd.IsDBNull(5) ? 0 : rd.GetInt32(5)
            };
        }

        public List<LocalidadFifaDto> ListarLocalidadesDisponibles(string codigoPartido)
        {
            var lista = new List<LocalidadFifaDto>();
            using var conn = AbrirConexion();
            LiberarReservasExpiradas(conn);

            const string sql = @"
                SELECT [Codigo], [Descripcion], [PartidoCodigo], [Capacidad], [Disponibilidad], [PrecioBase]
                FROM [dbo].[LocalidadesPartido]
                WHERE [PartidoCodigo] = @PartidoCodigo
                  AND [Disponibilidad] > 0
                ORDER BY [Codigo];";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@PartidoCodigo", codigoPartido);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                lista.Add(new LocalidadFifaDto
                {
                    Codigo = rd.GetString(0),
                    Descripcion = rd.GetString(1),
                    PartidoCodigo = rd.GetString(2),
                    Capacidad = rd.GetInt32(3),
                    Disponibilidad = rd.GetInt32(4),
                    PrecioBase = rd.GetDecimal(5)
                });
            }
            return lista;
        }

        public List<AsientoFifaDto> ListarAsientosPartido(string codigoPartido)
        {
            var lista = new List<AsientoFifaDto>();
            using var conn = AbrirConexion();
            LiberarReservasExpiradas(conn);

            // INNER LOOP JOIN + sin ORDER BY en SQL => 0 memory grant (evita RESOURCE_SEMAPHORE en RDS)
            const string sql = @"
                SELECT a.[CodigoAsiento], a.[Fila], a.[Numero], a.[Estado], a.[LocalidadPartidoCodigo],
                       lp.[Descripcion], lp.[PrecioBase], a.[TimestampReserva]
                FROM [dbo].[LocalidadesPartido] lp
                INNER LOOP JOIN [dbo].[Asientos] a ON a.[LocalidadPartidoCodigo] = lp.[Codigo]
                WHERE lp.[PartidoCodigo] = @PartidoCodigo;";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@PartidoCodigo", codigoPartido);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                lista.Add(new AsientoFifaDto
                {
                    CodigoAsiento = rd.GetString(0),
                    Fila = rd.GetString(1),
                    Numero = rd.GetInt32(2),
                    Estado = rd.GetString(3),
                    LocalidadPartidoCodigo = rd.GetString(4),
                    DescripcionLocalidad = rd.GetString(5),
                    PrecioBase = rd.GetDecimal(6),
                    TimestampReserva = rd.IsDBNull(7) ? string.Empty : rd.GetDateTime(7).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)
                });
            }
            return lista
                .OrderBy(a => a.LocalidadPartidoCodigo, StringComparer.Ordinal)
                .ThenBy(a => a.Fila, StringComparer.Ordinal)
                .ThenBy(a => a.Numero)
                .ToList();
        }

        public RespuestaFifaDto ReservarAsientos(string codigoPartido, string[] codigosAsiento)
        {
            if (codigosAsiento == null || codigosAsiento.Length == 0)
                return new RespuestaFifaDto { Exito = false, Mensaje = "No se enviaron asientos para reservar." };

            using var conn = AbrirConexion();
            using var tx = conn.BeginTransaction(System.Data.IsolationLevel.Serializable);
            try
            {
                LiberarReservasExpiradas(conn, tx);
                foreach (string cod in codigosAsiento.Distinct())
                {
                    const string chk = @"
                        SELECT a.[Estado]
                        FROM [dbo].[Asientos] a WITH (UPDLOCK, ROWLOCK)
                        INNER JOIN [dbo].[LocalidadesPartido] lp ON lp.[Codigo] = a.[LocalidadPartidoCodigo]
                        WHERE a.[CodigoAsiento] = @Cod AND lp.[PartidoCodigo] = @Par;";
                    using var cmdChk = new SqlCommand(chk, conn, tx);
                    cmdChk.Parameters.AddWithValue("@Cod", cod);
                    cmdChk.Parameters.AddWithValue("@Par", codigoPartido);
                    object? estObj = cmdChk.ExecuteScalar();
                    if (estObj == null)
                    {
                        tx.Rollback();
                        return new RespuestaFifaDto { Exito = false, Mensaje = $"Asiento {cod} no pertenece al partido {codigoPartido}." };
                    }
                    string est = Convert.ToString(estObj) ?? "";
                    if (est == "COMPRADO")
                    {
                        tx.Rollback();
                        return new RespuestaFifaDto { Exito = false, Mensaje = $"El asiento {cod} ya fue comprado." };
                    }
                    if (est == "RESERVADO")
                    {
                        tx.Rollback();
                        return new RespuestaFifaDto { Exito = false, Mensaje = $"El asiento {cod} se encuentra reservado temporalmente." };
                    }

                    const string upd = @"
                        UPDATE [dbo].[Asientos]
                        SET [Estado] = N'RESERVADO', [TimestampReserva] = GETDATE()
                        WHERE [CodigoAsiento] = @Cod;";
                    using var cmdUpd = new SqlCommand(upd, conn, tx);
                    cmdUpd.Parameters.AddWithValue("@Cod", cod);
                    cmdUpd.ExecuteNonQuery();
                }

                tx.Commit();
                return new RespuestaFifaDto { Exito = true, Mensaje = $"{codigosAsiento.Length} asiento(s) reservado(s) en FIFA." };
            }
            catch (Exception ex)
            {
                try { tx.Rollback(); } catch { }
                return new RespuestaFifaDto { Exito = false, Mensaje = $"Error FIFA al reservar: {ex.Message}" };
            }
        }

        public RespuestaFifaDto LiberarAsientos(string[] codigosAsiento)
        {
            if (codigosAsiento == null || codigosAsiento.Length == 0)
                return new RespuestaFifaDto { Exito = true, Mensaje = "Sin asientos a liberar." };

            using var conn = AbrirConexion();
            using var tx = conn.BeginTransaction();
            try
            {
                foreach (string cod in codigosAsiento.Distinct())
                {
                    const string upd = @"
                        UPDATE [dbo].[Asientos]
                        SET [Estado] = N'LIBRE', [TimestampReserva] = NULL
                        WHERE [CodigoAsiento] = @Cod AND [Estado] = N'RESERVADO';";
                    using var cmd = new SqlCommand(upd, conn, tx);
                    cmd.Parameters.AddWithValue("@Cod", cod);
                    cmd.ExecuteNonQuery();
                }
                tx.Commit();
                return new RespuestaFifaDto { Exito = true, Mensaje = "Asientos liberados correctamente." };
            }
            catch (Exception ex)
            {
                try { tx.Rollback(); } catch { }
                return new RespuestaFifaDto { Exito = false, Mensaje = ex.Message };
            }
        }

        public RespuestaFifaDto DecrementarDisponibilidad(string codigoPartido, string codigoLocalidad, int cantidad, string[] codigosAsiento)
        {
            if (cantidad <= 0)
                return new RespuestaFifaDto { Exito = false, Mensaje = "La cantidad debe ser mayor que cero." };

            using var conn = AbrirConexion();
            using var tx = conn.BeginTransaction(System.Data.IsolationLevel.Serializable);
            try
            {
                LiberarReservasExpiradas(conn, tx);

                // Resolver localidad FIFA: puede venir como L-PAR-001-1 o sufijo 1..5
                string locFifa = codigoLocalidad;
                if (!locFifa.Contains($"-{codigoPartido}-", StringComparison.OrdinalIgnoreCase))
                {
                    // Si viene L-012-1 (de TicketPremium), tomamos el ultimo digito
                    var parts = locFifa.Split('-');
                    string idx = parts.Length > 0 ? parts[^1] : "1";
                    locFifa = $"L-{codigoPartido}-{idx}";
                }

                const string sqlLoc = @"
                    SELECT [Disponibilidad]
                    FROM [dbo].[LocalidadesPartido] WITH (UPDLOCK, ROWLOCK)
                    WHERE [Codigo] = @Loc AND [PartidoCodigo] = @Par;";
                using var cmdLoc = new SqlCommand(sqlLoc, conn, tx);
                cmdLoc.Parameters.AddWithValue("@Loc", locFifa);
                cmdLoc.Parameters.AddWithValue("@Par", codigoPartido);
                object? dispObj = cmdLoc.ExecuteScalar();
                if (dispObj == null)
                {
                    tx.Rollback();
                    return new RespuestaFifaDto { Exito = false, Mensaje = $"Localidad FIFA {locFifa} no encontrada para {codigoPartido}." };
                }

                int dispActual = Convert.ToInt32(dispObj);
                if (dispActual < cantidad)
                {
                    tx.Rollback();
                    return new RespuestaFifaDto { Exito = false, Mensaje = $"Disponibilidad insuficiente en {locFifa} ({dispActual} disponibles)." };
                }

                if (codigosAsiento != null && codigosAsiento.Length > 0)
                {
                    foreach (string cod in codigosAsiento)
                    {
                        const string chkSeat = "SELECT [Estado] FROM [dbo].[Asientos] WITH (UPDLOCK, ROWLOCK) WHERE [CodigoAsiento] = @Cod;";
                        using var cmdS = new SqlCommand(chkSeat, conn, tx);
                        cmdS.Parameters.AddWithValue("@Cod", cod);
                        string? est = Convert.ToString(cmdS.ExecuteScalar());
                        if (est == null)
                        {
                            tx.Rollback();
                            return new RespuestaFifaDto { Exito = false, Mensaje = $"Asiento FIFA {cod} no encontrado." };
                        }
                        if (est == "COMPRADO")
                        {
                            tx.Rollback();
                            return new RespuestaFifaDto { Exito = false, Mensaje = $"El asiento {cod} ya fue vendido previamente." };
                        }

                        const string updSeat = @"
                            UPDATE [dbo].[Asientos]
                            SET [Estado] = N'COMPRADO', [TimestampReserva] = NULL
                            WHERE [CodigoAsiento] = @Cod;";
                        using var cmdU = new SqlCommand(updSeat, conn, tx);
                        cmdU.Parameters.AddWithValue("@Cod", cod);
                        cmdU.ExecuteNonQuery();
                    }
                }

                int nuevaDisp = dispActual - cantidad;
                const string updLoc = @"
                    UPDATE [dbo].[LocalidadesPartido]
                    SET [Disponibilidad] = @NuevaDisp
                    WHERE [Codigo] = @Loc;";
                using var cmdULoc = new SqlCommand(updLoc, conn, tx);
                cmdULoc.Parameters.AddWithValue("@NuevaDisp", nuevaDisp);
                cmdULoc.Parameters.AddWithValue("@Loc", locFifa);
                cmdULoc.ExecuteNonQuery();

                tx.Commit();
                InvalidarCachePartidos();
                return new RespuestaFifaDto
                {
                    Exito = true,
                    Mensaje = $"Disponibilidad decrementada en {locFifa}: {dispActual} -> {nuevaDisp}",
                    DisponibilidadRestante = nuevaDisp
                };
            }
            catch (Exception ex)
            {
                try { tx.Rollback(); } catch { }
                return new RespuestaFifaDto { Exito = false, Mensaje = $"Error FIFA: {ex.Message}" };
            }
        }

        public RespuestaFifaDto SincronizarPartido(PartidoFifaDto partido)
        {
            if (partido == null || string.IsNullOrWhiteSpace(partido.Codigo))
                return new RespuestaFifaDto { Exito = false, Mensaje = "Datos de partido invalidos." };

            DateTime fecha = DateTime.Now;
            string[] formatos = { "dd/MM/yyyy HH:mm", "dd/MM/yyyy", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd" };
            if (!DateTime.TryParseExact(partido.FechaHoraIso, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha) &&
                !DateTime.TryParseExact(partido.FechaHora, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
            {
                fecha = DateTime.Today.AddDays(7).AddHours(18);
            }

            using var conn = AbrirConexion();
            using var tx = conn.BeginTransaction();
            try
            {
                const string existsSql = "SELECT COUNT(*) FROM [dbo].[PartidosFutbol] WHERE [Codigo] = @Cod;";
                using var cmdEx = new SqlCommand(existsSql, conn, tx);
                cmdEx.Parameters.AddWithValue("@Cod", partido.Codigo);
                bool existe = Convert.ToInt32(cmdEx.ExecuteScalar()) > 0;

                if (existe)
                {
                    const string upd = @"
                        UPDATE [dbo].[PartidosFutbol]
                        SET [EquipoLocal] = @Loc, [EquipoVisitante] = @Vis, [FechaHora] = @Fec, [EstadioCodigo] = @Est
                        WHERE [Codigo] = @Cod;";
                    using var cmdU = new SqlCommand(upd, conn, tx);
                    cmdU.Parameters.AddWithValue("@Cod", partido.Codigo);
                    cmdU.Parameters.AddWithValue("@Loc", partido.EquipoLocal);
                    cmdU.Parameters.AddWithValue("@Vis", partido.EquipoVisitante);
                    cmdU.Parameters.AddWithValue("@Fec", fecha);
                    cmdU.Parameters.AddWithValue("@Est", partido.EstadioCodigo);
                    cmdU.ExecuteNonQuery();
                }
                else
                {
                    const string ins = @"
                        INSERT INTO [dbo].[PartidosFutbol] ([Codigo], [EquipoLocal], [EquipoVisitante], [FechaHora], [EstadioCodigo])
                        VALUES (@Cod, @Loc, @Vis, @Fec, @Est);";
                    using var cmdI = new SqlCommand(ins, conn, tx);
                    cmdI.Parameters.AddWithValue("@Cod", partido.Codigo);
                    cmdI.Parameters.AddWithValue("@Loc", partido.EquipoLocal);
                    cmdI.Parameters.AddWithValue("@Vis", partido.EquipoVisitante);
                    cmdI.Parameters.AddWithValue("@Fec", fecha);
                    cmdI.Parameters.AddWithValue("@Est", partido.EstadioCodigo);
                    cmdI.ExecuteNonQuery();

                    // Crear las 5 localidades y 230 asientos por partido nuevo
                    var locs = new[]
                    {
                        (Idx: 1, Desc: "Palco VIP Norte", Cap: 2500, Disp: 10, Precio: 450.00m, Filas: 1, PorFila: 10),
                        (Idx: 2, Desc: "Palco VIP Sur", Cap: 2500, Disp: 10, Precio: 450.00m, Filas: 1, PorFila: 10),
                        (Idx: 3, Desc: "Tribuna Lateral", Cap: 15000, Disp: 70, Precio: 250.00m, Filas: 5, PorFila: 14),
                        (Idx: 4, Desc: "General Cabecera Norte", Cap: 15000, Disp: 70, Precio: 100.00m, Filas: 5, PorFila: 14),
                        (Idx: 5, Desc: "General Cabecera Sur", Cap: 15000, Disp: 70, Precio: 100.00m, Filas: 5, PorFila: 14)
                    };

                    foreach (var l in locs)
                    {
                        string locCod = $"L-{partido.Codigo}-{l.Idx}";
                        const string insLoc = @"
                            INSERT INTO [dbo].[LocalidadesPartido] ([Codigo], [Descripcion], [PartidoCodigo], [Capacidad], [Disponibilidad], [PrecioBase])
                            VALUES (@Cod, @Desc, @Par, @Cap, @Disp, @Precio);";
                        using var cmdL = new SqlCommand(insLoc, conn, tx);
                        cmdL.Parameters.AddWithValue("@Cod", locCod);
                        cmdL.Parameters.AddWithValue("@Desc", l.Desc);
                        cmdL.Parameters.AddWithValue("@Par", partido.Codigo);
                        cmdL.Parameters.AddWithValue("@Cap", l.Cap);
                        cmdL.Parameters.AddWithValue("@Disp", l.Disp);
                        cmdL.Parameters.AddWithValue("@Precio", l.Precio);
                        cmdL.ExecuteNonQuery();

                        for (int f = 1; f <= l.Filas; f++)
                        {
                            string letra = ((char)(64 + f)).ToString();
                            for (int n = 1; n <= l.PorFila; n++)
                            {
                                string seatCod = $"AS-{locCod}-{letra}{n}";
                                const string insSeat = @"
                                    INSERT INTO [dbo].[Asientos] ([CodigoAsiento], [Fila], [Numero], [Estado], [LocalidadPartidoCodigo])
                                    VALUES (@Cod, @Fila, @Num, N'LIBRE', @Loc);";
                                using var cmdAs = new SqlCommand(insSeat, conn, tx);
                                cmdAs.Parameters.AddWithValue("@Cod", seatCod);
                                cmdAs.Parameters.AddWithValue("@Fila", letra);
                                cmdAs.Parameters.AddWithValue("@Num", n);
                                cmdAs.Parameters.AddWithValue("@Loc", locCod);
                                cmdAs.ExecuteNonQuery();
                            }
                        }
                    }
                }

                tx.Commit();
                InvalidarCachePartidos();
                return new RespuestaFifaDto { Exito = true, Mensaje = $"Partido {partido.Codigo} sincronizado en FIFA." };
            }
            catch (Exception ex)
            {
                try { tx.Rollback(); } catch { }
                return new RespuestaFifaDto { Exito = false, Mensaje = ex.Message };
            }
        }

        public RespuestaFifaDto EliminarPartidoFifa(string codigoPartido)
        {
            using var conn = AbrirConexion();
            const string sql = "DELETE FROM [dbo].[PartidosFutbol] WHERE [Codigo] = @Cod;";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Cod", codigoPartido);
            int rows = cmd.ExecuteNonQuery();
            if (rows > 0) InvalidarCachePartidos();
            return new RespuestaFifaDto
            {
                Exito = rows > 0,
                Mensaje = rows > 0 ? $"Partido {codigoPartido} eliminado de FIFA." : $"Partido {codigoPartido} no encontrado en FIFA."
            };
        }
    }
}
