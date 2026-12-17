using System.Globalization;
using Microsoft.Data.SqlClient;

namespace ec.edu.monster.model
{
    public class TicketPremiumBddModel
    {
        // Compatibilidad con bases que aún tienen el calendario original de demostración.
        private static DateTime FechaPartidoDemo(DateTime fecha) =>
            fecha >= new DateTime(2026, 6, 11) && fecha < new DateTime(2026, 7, 20)
                ? fecha.AddYears(1)
                : fecha;

        public static string ConnectionString { get; set; } = string.Empty;
        private static readonly object EstadiosCacheLock = new();
        private static List<EstadioDto>? _estadiosCache;
        private static DateTime _estadiosCacheExpira = DateTime.MinValue;
        private readonly FifaRestClient _fifa = new();
        private readonly BancoRestClient _banco = new();

        private static void InvalidarCacheEstadios()
        {
            lock (EstadiosCacheLock)
            {
                _estadiosCache = null;
                _estadiosCacheExpira = DateTime.MinValue;
            }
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
                using var cmd = new SqlCommand("SELECT COUNT(*) FROM [dbo].[Partidos]", conn);
                int total = Convert.ToInt32(cmd.ExecuteScalar());
                detalle = $"Conectado a TicketPremiumDB_Narvaez ({total} partidos)";
                return true;
            }
            catch (Exception ex)
            {
                detalle = ex.Message;
                return false;
            }
        }

        private static DateTime ParseFecha(string raw, DateTime fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            string[] formatos = { "dd/MM/yyyy HH:mm", "dd/MM/yyyy", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd" };
            if (DateTime.TryParseExact(raw.Trim(), formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return dt;
            if (DateTime.TryParse(raw.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                return dt;
            return fallback;
        }

        // ============================================================
        // 1. Autenticacion y Registro
        // ============================================================
        public UsuarioSesionDto LoginCliente(string cedulaOEmail, string password)
        {
            if (string.IsNullOrWhiteSpace(cedulaOEmail) || string.IsNullOrWhiteSpace(password))
                return new UsuarioSesionDto { Autenticado = false, Mensaje = "Ingrese cédula/correo y contraseña." };

            using var conn = AbrirConexion();
            const string sql = @"
                SELECT [Cedula], [Nombre], [Apellido], [FechaNacimiento], [Genero], [Email], [PasswordHash], [Rol]
                FROM [dbo].[Clientes]
                WHERE [Cedula] = @Input OR LOWER([Email]) = LOWER(@Input) OR LOWER([Nombre]) = LOWER(@Input);";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Input", cedulaOEmail.Trim());
            using var rd = cmd.ExecuteReader();
            if (!rd.Read())
                return new UsuarioSesionDto { Autenticado = false, Mensaje = "Usuario no registrado en TicketPremium." };

            string hash = rd.GetString(6);
            bool valido = false;
            try { valido = BCrypt.Net.BCrypt.Verify(password, hash); } catch { valido = false; }
            if (!valido)
                return new UsuarioSesionDto { Autenticado = false, Mensaje = "Contraseña incorrecta." };

            string nombre = rd.GetString(1);
            string apellido = rd.GetString(2);
            return new UsuarioSesionDto
            {
                Autenticado = true,
                Cedula = rd.GetString(0),
                Nombre = nombre,
                Apellido = apellido,
                NombreCompleto = $"{nombre} {apellido}".Trim(),
                FechaNacimiento = rd.GetDateTime(3).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                Genero = rd.IsDBNull(4) ? string.Empty : rd.GetString(4),
                Email = rd.IsDBNull(5) ? string.Empty : rd.GetString(5),
                Rol = rd.GetString(7),
                Mensaje = $"Bienvenido, {nombre} {apellido}."
            };
        }

        public RespuestaOperacionDto RegistrarCliente(ClienteDto c, string password)
        {
            if (string.IsNullOrWhiteSpace(c.Cedula) || string.IsNullOrWhiteSpace(c.Nombre) || string.IsNullOrWhiteSpace(password))
                return new RespuestaOperacionDto { Exito = false, Mensaje = "Cédula, nombre y contraseña son obligatorios." };

            using var conn = AbrirConexion();
            const string chk = "SELECT COUNT(*) FROM [dbo].[Clientes] WHERE [Cedula] = @Ced;";
            using (var cmd = new SqlCommand(chk, conn))
            {
                cmd.Parameters.AddWithValue("@Ced", c.Cedula.Trim());
                if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                    return new RespuestaOperacionDto { Exito = false, Mensaje = $"La cédula {c.Cedula} ya está registrada." };
            }

            string hash = BCrypt.Net.BCrypt.HashPassword(password, 11);
            DateTime fnac = ParseFecha(c.FechaNacimiento, new DateTime(1995, 1, 1));
            const string ins = @"
                INSERT INTO [dbo].[Clientes] ([Cedula], [Nombre], [Apellido], [FechaNacimiento], [Genero], [Telefono], [Email], [PasswordHash], [Rol])
                VALUES (@Ced, @Nom, @Ape, @Fnac, @Gen, @Tel, @Email, @Hash, N'CLIENTE');";
            using (var cmd = new SqlCommand(ins, conn))
            {
                cmd.Parameters.AddWithValue("@Ced", c.Cedula.Trim());
                cmd.Parameters.AddWithValue("@Nom", c.Nombre.Trim());
                cmd.Parameters.AddWithValue("@Ape", string.IsNullOrWhiteSpace(c.Apellido) ? "-" : c.Apellido.Trim());
                cmd.Parameters.AddWithValue("@Fnac", fnac);
                cmd.Parameters.AddWithValue("@Gen", string.IsNullOrWhiteSpace(c.Genero) ? "MASCULINO" : c.Genero.Trim().ToUpperInvariant());
                cmd.Parameters.AddWithValue("@Tel", c.Telefono ?? string.Empty);
                cmd.Parameters.AddWithValue("@Email", c.Email ?? string.Empty);
                cmd.Parameters.AddWithValue("@Hash", hash);
                cmd.ExecuteNonQuery();
            }

            return new RespuestaOperacionDto { Exito = true, Codigo = c.Cedula.Trim(), Mensaje = "Cliente registrado correctamente." };
        }

        // ============================================================
        // 2. Catalogo FIFA + Estadios + Asientos + Ocupante
        // ============================================================
        public List<PartidoCatalogoDto> ListarPartidosDisponibles()
        {
            var fifaPartidos = _fifa.ListarPartidosDisponibles();
            var estadios = ListarEstadios().ToDictionary(e => e.Codigo, StringComparer.OrdinalIgnoreCase);

            var lista = new List<PartidoCatalogoDto>();
            foreach (var p in fifaPartidos)
            {
                estadios.TryGetValue(p.EstadioCodigo, out var est);
                lista.Add(new PartidoCatalogoDto
                {
                    Codigo = p.Codigo,
                    EquipoLocal = p.EquipoLocal,
                    EquipoVisitante = p.EquipoVisitante,
                    FechaHora = p.FechaHora,
                    FechaHoraIso = p.FechaHoraIso,
                    EstadioCodigo = p.EstadioCodigo,
                    EstadioNombre = est?.Nombre ?? p.EstadioCodigo,
                    Ciudad = est?.Ciudad ?? string.Empty,
                    PaisCodigo = est?.PaisCodigo ?? string.Empty,
                    PaisNombre = est?.PaisNombre ?? string.Empty,
                    TotalDisponibles = p.TotalDisponibles
                });
            }
            return lista;
        }

        public List<LocalidadPartidoDto> ListarLocalidadesPartido(string codigoPartido)
        {
            return _fifa.ListarLocalidadesDisponibles(codigoPartido)
                .Select(l => new LocalidadPartidoDto
                {
                    Codigo = l.Codigo,
                    Descripcion = l.Descripcion,
                    PartidoCodigo = l.PartidoCodigo,
                    Capacidad = l.Capacidad,
                    Disponibilidad = l.Disponibilidad,
                    PrecioBase = l.PrecioBase
                })
                .ToList();
        }

        public List<AsientoMapaDto> ListarAsientosPartido(string codigoPartido)
        {
            var asientosFifa = _fifa.ListarAsientosPartido(codigoPartido);

            // Cargar SOLO asientos comprados o reservados (evita escanear/unir los 230 asientos libres)
            var detalleLocal = new Dictionary<string, (string Factura, string Comprador, string Ocupante, string CedOcupante, string ReservaCed, string LocTk)>(StringComparer.OrdinalIgnoreCase);
            using (var conn = AbrirConexion())
            {
                const string sql = @"
                    SELECT a.[Codigo], ISNULL(f.[Numero], N''), ISNULL(cl.[Nombre] + N' ' + cl.[Apellido], N''),
                           ISNULL(df.[NombreOcupante], N''), ISNULL(df.[CedulaOcupante], N''),
                           ISNULL(a.[ReservaClienteCedula], N''), a.[LocalidadCodigo]
                    FROM [dbo].[Asientos] a
                    LEFT LOOP JOIN [dbo].[DetallesFactura] df ON df.[AsientoCodigo] = a.[Codigo]
                    LEFT LOOP JOIN [dbo].[Facturas] f ON f.[Numero] = df.[FacturaNumero]
                    LEFT LOOP JOIN [dbo].[Clientes] cl ON cl.[Cedula] = f.[ClienteCedula]
                    WHERE a.[PartidoCodigo] = @Partido
                      AND (a.[Estado] <> N'LIBRE' OR df.[Id] IS NOT NULL);";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Partido", codigoPartido);
                using var rd = cmd.ExecuteReader();
                while (rd.Read())
                {
                    detalleLocal[rd.GetString(0)] = (
                        rd.GetString(1),
                        rd.GetString(2),
                        rd.GetString(3),
                        rd.GetString(4),
                        rd.GetString(5),
                        rd.GetString(6)
                    );
                }
            }

            return asientosFifa.Select(a =>
            {
                detalleLocal.TryGetValue(a.CodigoAsiento, out var info);
                string comprador = info.Comprador;
                if (string.IsNullOrEmpty(comprador) && a.Estado == "RESERVADO" && !string.IsNullOrEmpty(info.ReservaCed))
                    comprador = $"Reserva cédula {info.ReservaCed}";

                return new AsientoMapaDto
                {
                    Codigo = a.CodigoAsiento,
                    Fila = a.Fila,
                    Numero = a.Numero,
                    Estado = a.Estado,
                    LocalidadCodigo = a.LocalidadPartidoCodigo,
                    DescripcionLocalidad = a.DescripcionLocalidad,
                    Precio = a.PrecioBase,
                    PartidoCodigo = codigoPartido,
                    FacturaNumero = info.Factura ?? string.Empty,
                    ClienteComprador = comprador ?? string.Empty,
                    NombreOcupante = string.IsNullOrEmpty(info.Ocupante) ? (comprador ?? string.Empty) : info.Ocupante,
                    CedulaOcupante = info.CedOcupante ?? string.Empty
                };
            }).ToList();
        }

        public DetalleOcupanteAsientoDto ObtenerDetalleOcupanteAsiento(string codigoAsiento)
        {
            using var conn = AbrirConexion();
            const string sql = @"
                SELECT a.[Codigo], a.[Estado], p.[EquipoLocal] + N' vs ' + p.[EquipoVisitante],
                       l.[Descripcion], ISNULL(f.[Numero], N''), f.[Fecha], ISNULL(f.[MetodoPago], N''),
                       ISNULL(cl.[Cedula], N''), ISNULL(cl.[Nombre] + N' ' + cl.[Apellido], N''),
                       ISNULL(df.[NombreOcupante], N''), ISNULL(df.[CedulaOcupante], N''),
                       ISNULL(df.[PrecioUnitario], l.[PrecioBase]), ISNULL(a.[ReservaClienteCedula], N'')
                FROM [dbo].[Asientos] a
                INNER JOIN [dbo].[Partidos] p ON p.[Codigo] = a.[PartidoCodigo]
                INNER JOIN [dbo].[Localidades] l ON l.[Codigo] = a.[LocalidadCodigo]
                LEFT JOIN [dbo].[DetallesFactura] df ON df.[AsientoCodigo] = a.[Codigo]
                LEFT JOIN [dbo].[Facturas] f ON f.[Numero] = df.[FacturaNumero]
                LEFT JOIN [dbo].[Clientes] cl ON cl.[Cedula] = f.[ClienteCedula]
                WHERE a.[Codigo] = @Cod;";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Cod", codigoAsiento);
            using var rd = cmd.ExecuteReader();
            if (!rd.Read())
                return new DetalleOcupanteAsientoDto { Encontrado = false, AsientoCodigo = codigoAsiento, Mensaje = "Asiento no encontrado." };

            string estado = rd.GetString(1);
            string fac = rd.GetString(4);
            string comprador = rd.GetString(8);
            string ocupante = rd.GetString(9);
            string cedOcup = rd.GetString(10);
            string resCed = rd.GetString(12);

            if (string.IsNullOrEmpty(ocupante) && !string.IsNullOrEmpty(comprador))
            {
                ocupante = comprador;
                cedOcup = rd.GetString(7);
            }

            return new DetalleOcupanteAsientoDto
            {
                Encontrado = true,
                AsientoCodigo = rd.GetString(0),
                Estado = estado,
                Partido = rd.GetString(2),
                Localidad = rd.GetString(3),
                FacturaNumero = fac,
                FechaCompra = rd.IsDBNull(5) ? string.Empty : rd.GetDateTime(5).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                MetodoPago = rd.GetString(6),
                CedulaComprador = rd.GetString(7),
                ClienteComprador = comprador,
                NombreOcupante = ocupante,
                CedulaOcupante = cedOcup,
                PrecioUnitario = rd.GetDecimal(11),
                Mensaje = estado == "COMPRADO"
                    ? $"Localidad vendida en factura {fac} a {comprador}. Ocupante: {ocupante}."
                    : estado == "RESERVADO"
                        ? $"Localidad reservada temporalmente por cédula {resCed}."
                        : "Localidad disponible (LIBRE)."
            };
        }

        public RespuestaOperacionDto ReservarAsientos(string codigoPartido, string[] codigosAsiento, string clienteCedula)
        {
            var respFifa = _fifa.ReservarAsientos(codigoPartido, codigosAsiento);
            if (!respFifa.Exito)
                return new RespuestaOperacionDto { Exito = false, Mensaje = respFifa.Mensaje };

            using var conn = AbrirConexion();
            foreach (string cod in codigosAsiento.Distinct())
            {
                const string upd = @"
                    UPDATE [dbo].[Asientos]
                    SET [Estado] = N'RESERVADO', [TimestampReserva] = GETDATE(), [ReservaClienteCedula] = @Ced
                    WHERE [Codigo] = @Cod;";
                using var cmd = new SqlCommand(upd, conn);
                cmd.Parameters.AddWithValue("@Ced", clienteCedula ?? string.Empty);
                cmd.Parameters.AddWithValue("@Cod", cod);
                cmd.ExecuteNonQuery();
            }

            return new RespuestaOperacionDto { Exito = true, Mensaje = respFifa.Mensaje };
        }

        public RespuestaOperacionDto LiberarAsientos(string[] codigosAsiento)
        {
            var respFifa = _fifa.LiberarAsientos(codigosAsiento);
            using var conn = AbrirConexion();
            foreach (string cod in (codigosAsiento ?? Array.Empty<string>()).Distinct())
            {
                const string upd = @"
                    UPDATE [dbo].[Asientos]
                    SET [Estado] = N'LIBRE', [TimestampReserva] = NULL, [ReservaClienteCedula] = NULL
                    WHERE [Codigo] = @Cod AND [Estado] = N'RESERVADO';";
                using var cmd = new SqlCommand(upd, conn);
                cmd.Parameters.AddWithValue("@Cod", cod);
                cmd.ExecuteNonQuery();
            }
            return new RespuestaOperacionDto { Exito = respFifa.Exito, Mensaje = respFifa.Mensaje };
        }

        public List<CarritoReservaDto> ObtenerCarritoCliente(string cedula)
        {
            var lista = new List<CarritoReservaDto>();
            if (string.IsNullOrWhiteSpace(cedula)) return lista;
            string ced = cedula.Trim();
            using var conn = AbrirConexion();
            const string sql = @"
                SELECT a.[PartidoCodigo],
                       p.[EquipoLocal] + N' vs ' + p.[EquipoVisitante],
                       e.[Nombre],
                       p.[FechaHora],
                       a.[LocalidadCodigo],
                       l.[Descripcion],
                       a.[Codigo],
                       l.[PrecioBase],
                       ISNULL(cl.[Nombre] + N' ' + cl.[Apellido], @Ced),
                       @Ced
                FROM [dbo].[Asientos] a
                INNER JOIN [dbo].[Partidos] p ON p.[Codigo] = a.[PartidoCodigo]
                INNER JOIN [dbo].[Estadios] e ON e.[Codigo] = p.[EstadioCodigo]
                INNER JOIN [dbo].[Localidades] l ON l.[Codigo] = a.[LocalidadCodigo]
                LEFT JOIN [dbo].[Clientes] cl ON cl.[Cedula] = a.[ReservaClienteCedula]
                WHERE a.[Estado] = N'RESERVADO' AND a.[ReservaClienteCedula] = @Ced
                ORDER BY a.[TimestampReserva] ASC, a.[Codigo] ASC;";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Ced", ced);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                lista.Add(new CarritoReservaDto
                {
                    PartidoCodigo = rd.GetString(0),
                    PartidoNombre = rd.GetString(1),
                    EstadioNombre = rd.GetString(2),
                    FechaPartido = FechaPartidoDemo(rd.GetDateTime(3)).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                    LocalidadCodigo = rd.GetString(4),
                    LocalidadNombre = rd.GetString(5),
                    AsientoCodigo = rd.GetString(6),
                    PrecioUnitario = rd.GetDecimal(7),
                    NombreOcupante = rd.GetString(8),
                    CedulaOcupante = rd.GetString(9)
                });
            }
            return lista;
        }

        // ============================================================
        // 3. Credito Directo y Facturacion Multi-Partido
        // ============================================================
        public EvaluacionCreditoDto EvaluarCreditoDirecto(string cedula)
        {
            bool esClienteTp = false;
            using (var conn = AbrirConexion())
            {
                const string sql = "SELECT COUNT(*) FROM [dbo].[Clientes] WHERE [Cedula] = @Ced;";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Ced", cedula?.Trim() ?? string.Empty);
                esClienteTp = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
            return _banco.EvaluarSujetoCredito(cedula ?? string.Empty, esClienteTp);
        }

        public List<CuotaAmortizacionDto> SimularTablaAmortizacion(decimal monto, int plazoMeses) =>
            _banco.SimularAmortizacion(monto, plazoMeses);

        public FacturaResultadoDto ProcesarCompra(CompraSolicitudDto solicitud)
        {
            if (solicitud == null || solicitud.Items == null || solicitud.Items.Count == 0)
                return new FacturaResultadoDto { Exito = false, Mensaje = "El carrito no tiene localidades seleccionadas." };

            if (string.IsNullOrWhiteSpace(solicitud.ClienteCedula))
                return new FacturaResultadoDto { Exito = false, Mensaje = "Debe indicar la cédula del cliente comprador." };

            string metodo = (solicitud.MetodoPago ?? "EFECTIVO").Trim().ToUpperInvariant();
            if (metodo != "EFECTIVO" && metodo != "CREDITO" && metodo != "QR")
                return new FacturaResultadoDto { Exito = false, Mensaje = $"Método de pago no soportado: {metodo}." };

            if (metodo == "CREDITO" && (solicitud.PlazoMeses < 3 || solicitud.PlazoMeses > 18))
                return new FacturaResultadoDto { Exito = false, Mensaje = "Para Crédito Directo el plazo debe ser entre 3 y 18 meses." };

            string cedulaCliente = solicitud.ClienteCedula.Trim();
            string nombreCliente;

            // 1) Validar cliente y precios reales desde TicketPremiumDB_Narvaez
            var itemsValidados = new List<ItemCompraDto>();
            using (var conn = AbrirConexion())
            {
                const string sqlCli = "SELECT [Nombre] + N' ' + [Apellido] FROM [dbo].[Clientes] WHERE [Cedula] = @Ced;";
                using (var cmd = new SqlCommand(sqlCli, conn))
                {
                    cmd.Parameters.AddWithValue("@Ced", cedulaCliente);
                    object? obj = cmd.ExecuteScalar();
                    if (obj == null)
                        return new FacturaResultadoDto { Exito = false, Mensaje = $"El cliente {cedulaCliente} no está registrado en TicketPremium." };
                    nombreCliente = Convert.ToString(obj) ?? cedulaCliente;
                }

                foreach (var it in solicitud.Items.GroupBy(i => i.AsientoCodigo).Select(g => g.First()))
                {
                    const string sqlSeat = @"
                        SELECT a.[Estado], l.[PrecioBase], a.[PartidoCodigo], a.[LocalidadCodigo]
                        FROM [dbo].[Asientos] a
                        INNER JOIN [dbo].[Localidades] l ON l.[Codigo] = a.[LocalidadCodigo]
                        WHERE a.[Codigo] = @Asiento;";
                    using var cmd = new SqlCommand(sqlSeat, conn);
                    cmd.Parameters.AddWithValue("@Asiento", it.AsientoCodigo);
                    using var rd = cmd.ExecuteReader();
                    if (!rd.Read())
                        return new FacturaResultadoDto { Exito = false, Mensaje = $"Asiento {it.AsientoCodigo} no encontrado." };
                    string est = rd.GetString(0);
                    if (est == "COMPRADO")
                        return new FacturaResultadoDto { Exito = false, Mensaje = $"El asiento {it.AsientoCodigo} ya fue vendido." };

                    decimal precioBd = rd.GetDecimal(1);
                    string parBd = rd.GetString(2);
                    string locBd = string.IsNullOrWhiteSpace(it.LocalidadCodigo) ? rd.GetString(3) : it.LocalidadCodigo;

                    itemsValidados.Add(new ItemCompraDto
                    {
                        PartidoCodigo = string.IsNullOrWhiteSpace(it.PartidoCodigo) ? parBd : it.PartidoCodigo,
                        LocalidadCodigo = locBd,
                        AsientoCodigo = it.AsientoCodigo,
                        PrecioUnitario = precioBd,
                        NombreOcupante = string.IsNullOrWhiteSpace(it.NombreOcupante) ? nombreCliente : it.NombreOcupante.Trim(),
                        CedulaOcupante = string.IsNullOrWhiteSpace(it.CedulaOcupante) ? cedulaCliente : it.CedulaOcupante.Trim()
                    });
                }
            }

            // 2) Calculo de totales: Efectivo 12% descuento, IVA 15% sobre (Subtotal - Descuento)
            decimal subtotal = Math.Round(itemsValidados.Sum(x => x.PrecioUnitario), 2, MidpointRounding.AwayFromZero);
            decimal descuento = metodo == "EFECTIVO" ? Math.Round(subtotal * 0.12m, 2, MidpointRounding.AwayFromZero) : 0.00m;
            decimal baseImponible = subtotal - descuento;
            decimal iva = Math.Round(baseImponible * 0.15m, 2, MidpointRounding.AwayFromZero);
            decimal total = Math.Round(baseImponible + iva, 2, MidpointRounding.AwayFromZero);

            DateTime ahora = DateTime.Now;
            string numeroFactura = $"FAC-{ahora:yyyyMMddHHmmss}";

            // Asegurar unicidad de numeroFactura si hay multiples compras en el mismo segundo
            using (var conn = AbrirConexion())
            {
                const string chkF = "SELECT COUNT(*) FROM [dbo].[Facturas] WHERE [Numero] = @Num;";
                using var cmd = new SqlCommand(chkF, conn);
                cmd.Parameters.AddWithValue("@Num", numeroFactura);
                if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                    numeroFactura = $"FAC-{ahora:yyyyMMddHHmmssff}";
            }

            int creditoCodigo = 0;
            var tablaAmort = new List<CuotaAmortizacionDto>();
            string codigoQr = string.Empty;
            string imagenQr = string.Empty;
            string numOpBanco = string.Empty;

            // 3) Autorizar con Core Bancario si es CREDITO o QR
            if (metodo == "CREDITO")
            {
                var respCred = _banco.OtorgarCreditoYAmortizar(cedulaCliente, total, solicitud.PlazoMeses, true);
                if (!respCred.Aprobado)
                    return new FacturaResultadoDto { Exito = false, Mensaje = respCred.Mensaje };

                creditoCodigo = respCred.CreditoCodigo;
                tablaAmort = respCred.TablaAmortizacion;
            }
            else if (metodo == "QR")
            {
                codigoQr = string.IsNullOrWhiteSpace(solicitud.CodigoQR)
                    ? $"TP2026|{numeroFactura}|{cedulaCliente}|{total.ToString("F2", CultureInfo.InvariantCulture)}"
                    : solicitud.CodigoQR.Trim();

                // Evitar doble cobro si el QR ya fue pagado desde otro dispositivo
                using (var connChk = AbrirConexion())
                {
                    const string sqlQrChk = "SELECT [Estado], ISNULL([FacturaNumero], N'') FROM [dbo].[PagosQR] WHERE [CodigoQR] = @Qr;";
                    using var cmdChk = new SqlCommand(sqlQrChk, connChk);
                    cmdChk.Parameters.AddWithValue("@Qr", codigoQr);
                    using var rdChk = cmdChk.ExecuteReader();
                    if (rdChk.Read() && rdChk.GetString(0) == "COMPLETADO")
                    {
                        string facYa = rdChk.GetString(1);
                        return new FacturaResultadoDto
                        {
                            Exito = false,
                            Mensaje = string.IsNullOrEmpty(facYa)
                                ? "Este código QR ya fue pagado anteriormente."
                                : $"Este código QR ya fue pagado y facturado en #{facYa}."
                        };
                    }
                }

                var respQr = _banco.ProcesarPagoQR(cedulaCliente, total, numeroFactura, codigoQr, "TicketPremium FIFA 2026");
                if (!respQr.Exito)
                    return new FacturaResultadoDto { Exito = false, Mensaje = respQr.Mensaje };

                numOpBanco = respQr.NumeroOperacion;
                imagenQr = MashupExternosModel.GenerarImagenQRBase64(codigoQr);
            }

            // 4) Decrementar disponibilidad en WS_Fifa_DotNet_REST por (Partido, Localidad)
            foreach (var grupo in itemsValidados.GroupBy(i => new { i.PartidoCodigo, i.LocalidadCodigo }))
            {
                var asientosGrupo = grupo.Select(g => g.AsientoCodigo).ToArray();
                var respFifa = _fifa.DecrementarDisponibilidad(grupo.Key.PartidoCodigo, grupo.Key.LocalidadCodigo, asientosGrupo.Length, asientosGrupo);
                if (!respFifa.Exito)
                    return new FacturaResultadoDto { Exito = false, Mensaje = $"FIFA rechazó la confirmación de boletos: {respFifa.Mensaje}" };
            }

            // 5) Persistir Factura, DetallesFactura, Asientos y PagosQR en TicketPremiumDB_Narvaez
            using (var conn = AbrirConexion())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    const string insFac = @"
                        INSERT INTO [dbo].[Facturas] ([Numero], [Fecha], [Subtotal], [Descuento], [Iva], [Total], [MetodoPago], [ClienteCedula])
                        VALUES (@Num, @Fec, @Sub, @Desc, @Iva, @Tot, @Met, @Ced);";
                    using (var cmd = new SqlCommand(insFac, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@Num", numeroFactura);
                        cmd.Parameters.AddWithValue("@Fec", ahora);
                        cmd.Parameters.AddWithValue("@Sub", subtotal);
                        cmd.Parameters.AddWithValue("@Desc", descuento);
                        cmd.Parameters.AddWithValue("@Iva", iva);
                        cmd.Parameters.AddWithValue("@Tot", total);
                        cmd.Parameters.AddWithValue("@Met", metodo);
                        cmd.Parameters.AddWithValue("@Ced", cedulaCliente);
                        cmd.ExecuteNonQuery();
                    }

                    foreach (var it in itemsValidados)
                    {
                        const string insDet = @"
                            INSERT INTO [dbo].[DetallesFactura] ([FacturaNumero], [AsientoCodigo], [PrecioUnitario], [NombreOcupante], [CedulaOcupante])
                            VALUES (@Fac, @Asiento, @Precio, @NomOc, @CedOc);";
                        using (var cmd = new SqlCommand(insDet, conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@Fac", numeroFactura);
                            cmd.Parameters.AddWithValue("@Asiento", it.AsientoCodigo);
                            cmd.Parameters.AddWithValue("@Precio", it.PrecioUnitario);
                            cmd.Parameters.AddWithValue("@NomOc", it.NombreOcupante);
                            cmd.Parameters.AddWithValue("@CedOc", it.CedulaOcupante);
                            cmd.ExecuteNonQuery();
                        }

                        const string updAs = @"
                            UPDATE [dbo].[Asientos]
                            SET [Estado] = N'COMPRADO', [TimestampReserva] = NULL, [ReservaClienteCedula] = NULL
                            WHERE [Codigo] = @Asiento;";
                        using (var cmd = new SqlCommand(updAs, conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@Asiento", it.AsientoCodigo);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    if (metodo == "QR")
                    {
                        const string insQr = @"
                            IF EXISTS (SELECT 1 FROM [dbo].[PagosQR] WHERE [CodigoQR] = @Qr)
                                UPDATE [dbo].[PagosQR]
                                SET [FacturaNumero] = @Fac, [ClienteCedula] = @Ced, [Concepto] = @Conc, [Monto] = @Monto, [Estado] = N'COMPLETADO', [FechaPago] = @Fec
                                WHERE [CodigoQR] = @Qr;
                            ELSE
                                INSERT INTO [dbo].[PagosQR] ([CodigoQR], [FacturaNumero], [ClienteCedula], [Comercio], [Concepto], [Monto], [Estado], [FechaCreacion], [FechaPago])
                                VALUES (@Qr, @Fac, @Ced, N'TicketPremium FIFA 2026', @Conc, @Monto, N'COMPLETADO', @Fec, @Fec);";
                        using var cmd = new SqlCommand(insQr, conn, tx);
                        cmd.Parameters.AddWithValue("@Qr", codigoQr);
                        cmd.Parameters.AddWithValue("@Fac", numeroFactura);
                        cmd.Parameters.AddWithValue("@Ced", cedulaCliente);
                        cmd.Parameters.AddWithValue("@Conc", $"Compra de {itemsValidados.Count} entrada(s) - {numeroFactura}");
                        cmd.Parameters.AddWithValue("@Monto", total);
                        cmd.Parameters.AddWithValue("@Fec", ahora);
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                }
                catch (Exception ex)
                {
                    try { tx.Rollback(); } catch { }
                    return new FacturaResultadoDto { Exito = false, Mensaje = $"Error guardando factura: {ex.Message}" };
                }
            }

            return new FacturaResultadoDto
            {
                Exito = true,
                NumeroFactura = numeroFactura,
                Fecha = ahora.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                ClienteCedula = cedulaCliente,
                ClienteNombre = nombreCliente,
                MetodoPago = metodo,
                Subtotal = subtotal,
                Descuento = descuento,
                Iva = iva,
                Total = total,
                CreditoCodigo = creditoCodigo,
                TablaAmortizacion = tablaAmort,
                CodigoQR = codigoQr,
                ImagenQRBase64 = imagenQr,
                NumeroOperacionBanco = numOpBanco,
                Mensaje = $"Factura {numeroFactura} emitida correctamente por ${total:F2} ({metodo})."
            };
        }

        // ============================================================
        // 4. Mis Compras, Creditos y Reporte de Ventas
        // ============================================================
        public List<BoletoCompradoDto> ListarComprasCliente(string cedula)
        {
            var lista = new List<BoletoCompradoDto>();
            using var conn = AbrirConexion();
            const string sql = @"
                SELECT f.[Numero], f.[Fecha], ISNULL(f.[MetodoPago], N'EFECTIVO'),
                       p.[EquipoLocal] + N' vs ' + p.[EquipoVisitante], p.[FechaHora], e.[Nombre],
                       l.[Descripcion], a.[Codigo],
                       ISNULL(df.[NombreOcupante], cl.[Nombre] + N' ' + cl.[Apellido]),
                       ISNULL(df.[CedulaOcupante], cl.[Cedula]),
                       df.[PrecioUnitario], f.[Total]
                FROM [dbo].[Facturas] f
                INNER JOIN [dbo].[Clientes] cl ON cl.[Cedula] = f.[ClienteCedula]
                INNER JOIN [dbo].[DetallesFactura] df ON df.[FacturaNumero] = f.[Numero]
                INNER JOIN [dbo].[Asientos] a ON a.[Codigo] = df.[AsientoCodigo]
                INNER JOIN [dbo].[Localidades] l ON l.[Codigo] = a.[LocalidadCodigo]
                INNER JOIN [dbo].[Partidos] p ON p.[Codigo] = a.[PartidoCodigo]
                INNER JOIN [dbo].[Estadios] e ON e.[Codigo] = p.[EstadioCodigo]
                WHERE f.[ClienteCedula] = @Ced
                ORDER BY f.[Fecha] DESC, df.[Id] DESC;";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Ced", cedula);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                lista.Add(new BoletoCompradoDto
                {
                    FacturaNumero = rd.GetString(0),
                    FechaCompra = rd.GetDateTime(1).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                    MetodoPago = rd.GetString(2),
                    Partido = rd.GetString(3),
                    FechaPartido = FechaPartidoDemo(rd.GetDateTime(4)).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                    Estadio = rd.GetString(5),
                    Localidad = rd.GetString(6),
                    AsientoCodigo = rd.GetString(7),
                    NombreOcupante = rd.GetString(8),
                    CedulaOcupante = rd.GetString(9),
                    PrecioUnitario = rd.GetDecimal(10),
                    TotalFactura = rd.GetDecimal(11)
                });
            }
            return lista;
        }

        public List<CreditoBancoDto> ConsultarCreditosCliente(string cedula) => _banco.ConsultarCreditosCliente(cedula);
        public CuentaBancoDto ConsultarCuentaBancoCliente(string cedula) => _banco.ConsultarCuentaCliente(cedula);

        public ReporteVentasPartidoDto ObtenerReporteVentasPartido(string codigoPartido)
        {
            var rep = new ReporteVentasPartidoDto { PartidoCodigo = codigoPartido };
            using var conn = AbrirConexion();

            // Un solo roundtrip con LOOP JOIN y agregacion en C# (0 memory grant en RDS)
            const string sql = @"
                SELECT p.[EquipoLocal] + N' vs ' + p.[EquipoVisitante], p.[FechaHora], e.[Nombre], p.[EstadioCodigo]
                FROM [dbo].[Partidos] p
                INNER LOOP JOIN [dbo].[Estadios] e ON e.[Codigo] = p.[EstadioCodigo]
                WHERE p.[Codigo] = @Par;

                SELECT l.[Descripcion]
                FROM [dbo].[Localidades] l
                INNER LOOP JOIN [dbo].[Partidos] p ON p.[EstadioCodigo] = l.[EstadioCodigo]
                WHERE p.[Codigo] = @Par;

                SELECT l.[Descripcion], df.[PrecioUnitario]
                FROM [dbo].[Asientos] a
                INNER LOOP JOIN [dbo].[DetallesFactura] df ON df.[AsientoCodigo] = a.[Codigo]
                INNER LOOP JOIN [dbo].[Localidades] l ON l.[Codigo] = a.[LocalidadCodigo]
                WHERE a.[PartidoCodigo] = @Par;";

            var mapa = new Dictionary<string, (int Vendidos, decimal Total)>(StringComparer.OrdinalIgnoreCase);
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Par", codigoPartido);
            using var rd = cmd.ExecuteReader();
            if (!rd.Read()) return rep;
            rep.Partido = rd.GetString(0);
            rep.Fecha = FechaPartidoDemo(rd.GetDateTime(1)).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
            rep.Estadio = rd.GetString(2);

            if (rd.NextResult())
            {
                while (rd.Read())
                {
                    string desc = rd.GetString(0);
                    if (!mapa.ContainsKey(desc)) mapa[desc] = (0, 0m);
                }
            }
            if (rd.NextResult())
            {
                while (rd.Read())
                {
                    string desc = rd.GetString(0);
                    decimal pre = rd.GetDecimal(1);
                    var cur = mapa.TryGetValue(desc, out var v) ? v : (0, 0m);
                    mapa[desc] = (cur.Item1 + 1, cur.Item2 + pre);
                }
            }

            foreach (var kv in mapa.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                rep.Detalles.Add(new VentaLocalidadResumenDto
                {
                    Localidad = kv.Key,
                    Vendidos = kv.Value.Vendidos,
                    TotalRecaudado = kv.Value.Total
                });
                rep.TotalVendidos += kv.Value.Vendidos;
                rep.TotalRecaudado += kv.Value.Total;
            }
            return rep;
        }

        // ============================================================
        // 5. CRUD (Paises, Estadios, Localidades, Partidos, Clientes)
        // ============================================================
        public List<PaisDto> ListarPaises()
        {
            var lista = new List<PaisDto>();
            using var conn = AbrirConexion();
            using var cmd = new SqlCommand("SELECT [Codigo], [Nombre], ISNULL([Continente], N'') FROM [dbo].[Paises] ORDER BY [Nombre];", conn);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
                lista.Add(new PaisDto { Codigo = rd.GetString(0), Nombre = rd.GetString(1), Continente = rd.GetString(2) });
            return lista;
        }

        public RespuestaOperacionDto GuardarPais(PaisDto p)
        {
            if (string.IsNullOrWhiteSpace(p.Codigo) || string.IsNullOrWhiteSpace(p.Nombre))
                return new RespuestaOperacionDto { Exito = false, Mensaje = "Código y nombre del país son obligatorios." };

            using var conn = AbrirConexion();
            const string sql = @"
                IF EXISTS (SELECT 1 FROM [dbo].[Paises] WHERE [Codigo] = @Cod)
                    UPDATE [dbo].[Paises] SET [Nombre] = @Nom, [Continente] = @Cont WHERE [Codigo] = @Cod;
                ELSE
                    INSERT INTO [dbo].[Paises] ([Codigo], [Nombre], [Continente]) VALUES (@Cod, @Nom, @Cont);";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Cod", p.Codigo.Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("@Nom", p.Nombre.Trim());
            cmd.Parameters.AddWithValue("@Cont", p.Continente ?? string.Empty);
            cmd.ExecuteNonQuery();
            InvalidarCacheEstadios();
            return new RespuestaOperacionDto { Exito = true, Codigo = p.Codigo, Mensaje = "País guardado correctamente." };
        }

        public RespuestaOperacionDto EliminarPais(string codigo)
        {
            using var conn = AbrirConexion();
            using var cmd = new SqlCommand("DELETE FROM [dbo].[Paises] WHERE [Codigo] = @Cod;", conn);
            cmd.Parameters.AddWithValue("@Cod", codigo);
            int n = cmd.ExecuteNonQuery();
            if (n > 0) InvalidarCacheEstadios();
            return new RespuestaOperacionDto { Exito = n > 0, Mensaje = n > 0 ? "País eliminado." : "País no encontrado." };
        }

        public List<EstadioDto> ListarEstadios()
        {
            lock (EstadiosCacheLock)
            {
                if (_estadiosCache != null && DateTime.UtcNow < _estadiosCacheExpira)
                    return _estadiosCache.ToList();
            }

            var lista = new List<EstadioDto>();
            using var conn = AbrirConexion();
            const string sql = @"
                SELECT e.[Codigo], e.[Nombre], ISNULL(e.[Ciudad], N''), e.[CapacidadTotal], e.[PaisCodigo],
                       ISNULL(p.[Nombre], e.[PaisCodigo]), ISNULL(e.[Latitud], 0), ISNULL(e.[Longitud], 0)
                FROM [dbo].[Estadios] e
                LEFT LOOP JOIN [dbo].[Paises] p ON p.[Codigo] = e.[PaisCodigo];";
            using var cmd = new SqlCommand(sql, conn);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                lista.Add(new EstadioDto
                {
                    Codigo = rd.GetString(0),
                    Nombre = rd.GetString(1),
                    Ciudad = rd.GetString(2),
                    CapacidadTotal = rd.GetInt32(3),
                    PaisCodigo = rd.GetString(4),
                    PaisNombre = rd.GetString(5),
                    Latitud = rd.GetDouble(6),
                    Longitud = rd.GetDouble(7)
                });
            }
            lista = lista.OrderBy(x => x.Codigo, StringComparer.Ordinal).ToList();
            lock (EstadiosCacheLock)
            {
                _estadiosCache = lista;
                _estadiosCacheExpira = DateTime.UtcNow.AddSeconds(60);
            }
            return lista.ToList();
        }

        public RespuestaOperacionDto GuardarEstadio(EstadioDto e)
        {
            if (string.IsNullOrWhiteSpace(e.Codigo) || string.IsNullOrWhiteSpace(e.Nombre) || string.IsNullOrWhiteSpace(e.PaisCodigo))
                return new RespuestaOperacionDto { Exito = false, Mensaje = "Código, nombre y país del estadio son obligatorios." };

            using var conn = AbrirConexion();
            const string sql = @"
                IF EXISTS (SELECT 1 FROM [dbo].[Estadios] WHERE [Codigo] = @Cod)
                    UPDATE [dbo].[Estadios]
                    SET [Nombre] = @Nom, [Ciudad] = @Ciu, [CapacidadTotal] = @Cap, [PaisCodigo] = @Pais, [Latitud] = @Lat, [Longitud] = @Lon
                    WHERE [Codigo] = @Cod;
                ELSE
                    INSERT INTO [dbo].[Estadios] ([Codigo], [Nombre], [Ciudad], [CapacidadTotal], [PaisCodigo], [Latitud], [Longitud])
                    VALUES (@Cod, @Nom, @Ciu, @Cap, @Pais, @Lat, @Lon);";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Cod", e.Codigo.Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("@Nom", e.Nombre.Trim());
            cmd.Parameters.AddWithValue("@Ciu", e.Ciudad ?? string.Empty);
            cmd.Parameters.AddWithValue("@Cap", e.CapacidadTotal);
            cmd.Parameters.AddWithValue("@Pais", e.PaisCodigo.Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("@Lat", e.Latitud);
            cmd.Parameters.AddWithValue("@Lon", e.Longitud);
            cmd.ExecuteNonQuery();
            InvalidarCacheEstadios();
            return new RespuestaOperacionDto { Exito = true, Codigo = e.Codigo, Mensaje = "Estadio guardado correctamente." };
        }

        public RespuestaOperacionDto EliminarEstadio(string codigo)
        {
            using var conn = AbrirConexion();
            using var cmd = new SqlCommand("DELETE FROM [dbo].[Estadios] WHERE [Codigo] = @Cod;", conn);
            cmd.Parameters.AddWithValue("@Cod", codigo);
            int n = cmd.ExecuteNonQuery();
            if (n > 0) InvalidarCacheEstadios();
            return new RespuestaOperacionDto { Exito = n > 0, Mensaje = n > 0 ? "Estadio eliminado." : "Estadio no encontrado." };
        }

        public List<LocalidadDto> ListarLocalidades(string? estadioCodigo)
        {
            var lista = new List<LocalidadDto>();
            using var conn = AbrirConexion();
            const string sql = @"
                SELECT l.[Codigo], ISNULL(l.[Descripcion], N''), l.[Capacidad], l.[PrecioBase], l.[EstadioCodigo], ISNULL(e.[Nombre], N'')
                FROM [dbo].[Localidades] l
                LEFT JOIN [dbo].[Estadios] e ON e.[Codigo] = l.[EstadioCodigo]
                WHERE (@Est IS NULL OR @Est = N'' OR l.[EstadioCodigo] = @Est)
                ORDER BY l.[Codigo];";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Est", estadioCodigo ?? string.Empty);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                lista.Add(new LocalidadDto
                {
                    Codigo = rd.GetString(0),
                    Descripcion = rd.GetString(1),
                    Capacidad = rd.GetInt32(2),
                    PrecioBase = rd.GetDecimal(3),
                    EstadioCodigo = rd.GetString(4),
                    EstadioNombre = rd.GetString(5)
                });
            }
            return lista;
        }

        public RespuestaOperacionDto GuardarLocalidad(LocalidadDto l)
        {
            if (string.IsNullOrWhiteSpace(l.Codigo) || string.IsNullOrWhiteSpace(l.EstadioCodigo))
                return new RespuestaOperacionDto { Exito = false, Mensaje = "Código y estadio son obligatorios." };

            using var conn = AbrirConexion();
            const string sql = @"
                IF EXISTS (SELECT 1 FROM [dbo].[Localidades] WHERE [Codigo] = @Cod)
                    UPDATE [dbo].[Localidades] SET [Descripcion] = @Desc, [Capacidad] = @Cap, [PrecioBase] = @Pre, [EstadioCodigo] = @Est WHERE [Codigo] = @Cod;
                ELSE
                    INSERT INTO [dbo].[Localidades] ([Codigo], [Descripcion], [Capacidad], [PrecioBase], [EstadioCodigo]) VALUES (@Cod, @Desc, @Cap, @Pre, @Est);";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Cod", l.Codigo.Trim());
            cmd.Parameters.AddWithValue("@Desc", l.Descripcion ?? string.Empty);
            cmd.Parameters.AddWithValue("@Cap", l.Capacidad);
            cmd.Parameters.AddWithValue("@Pre", l.PrecioBase);
            cmd.Parameters.AddWithValue("@Est", l.EstadioCodigo.Trim());
            cmd.ExecuteNonQuery();
            return new RespuestaOperacionDto { Exito = true, Codigo = l.Codigo, Mensaje = "Localidad guardada correctamente." };
        }

        public RespuestaOperacionDto EliminarLocalidad(string codigo)
        {
            using var conn = AbrirConexion();
            using var cmd = new SqlCommand("DELETE FROM [dbo].[Localidades] WHERE [Codigo] = @Cod;", conn);
            cmd.Parameters.AddWithValue("@Cod", codigo);
            int n = cmd.ExecuteNonQuery();
            return new RespuestaOperacionDto { Exito = n > 0, Mensaje = n > 0 ? "Localidad eliminada." : "Localidad no encontrada." };
        }

        public List<PartidoCatalogoDto> ListarTodosPartidos()
        {
            var lista = new List<PartidoCatalogoDto>();
            using var conn = AbrirConexion();
            const string sql = @"
                SELECT p.[Codigo], p.[EquipoLocal], p.[EquipoVisitante], p.[FechaHora], p.[EstadioCodigo],
                       e.[Nombre], ISNULL(e.[Ciudad], N''), e.[PaisCodigo], ISNULL(pa.[Nombre], N'')
                FROM [dbo].[Partidos] p
                INNER JOIN [dbo].[Estadios] e ON e.[Codigo] = p.[EstadioCodigo]
                LEFT JOIN [dbo].[Paises] pa ON pa.[Codigo] = e.[PaisCodigo]
                ORDER BY p.[Codigo];";
            using var cmd = new SqlCommand(sql, conn);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                DateTime fh = FechaPartidoDemo(rd.GetDateTime(3));
                lista.Add(new PartidoCatalogoDto
                {
                    Codigo = rd.GetString(0),
                    EquipoLocal = rd.GetString(1),
                    EquipoVisitante = rd.GetString(2),
                    FechaHora = fh.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                    FechaHoraIso = fh.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                    EstadioCodigo = rd.GetString(4),
                    EstadioNombre = rd.GetString(5),
                    Ciudad = rd.GetString(6),
                    PaisCodigo = rd.GetString(7),
                    PaisNombre = rd.GetString(8)
                });
            }
            return lista;
        }

        public RespuestaOperacionDto GuardarPartido(PartidoCatalogoDto p)
        {
            if (string.IsNullOrWhiteSpace(p.Codigo) || string.IsNullOrWhiteSpace(p.EquipoLocal) || string.IsNullOrWhiteSpace(p.EquipoVisitante) || string.IsNullOrWhiteSpace(p.EstadioCodigo))
                return new RespuestaOperacionDto { Exito = false, Mensaje = "Todos los campos del partido son obligatorios." };

            DateTime fecha = ParseFecha(!string.IsNullOrWhiteSpace(p.FechaHora) ? p.FechaHora : p.FechaHoraIso, DateTime.Today.AddDays(7).AddHours(18));
            string codigo = p.Codigo.Trim().ToUpperInvariant();
            string estCod = p.EstadioCodigo.Trim().ToUpperInvariant();
            bool esNuevo;

            using (var conn = AbrirConexion())
            {
                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM [dbo].[Partidos] WHERE [Codigo] = @Cod;", conn))
                {
                    cmd.Parameters.AddWithValue("@Cod", codigo);
                    esNuevo = Convert.ToInt32(cmd.ExecuteScalar()) == 0;
                }

                if (esNuevo)
                {
                    const string ins = "INSERT INTO [dbo].[Partidos] ([Codigo], [EquipoLocal], [EquipoVisitante], [FechaHora], [EstadioCodigo]) VALUES (@Cod, @Loc, @Vis, @Fec, @Est);";
                    using var cmd = new SqlCommand(ins, conn);
                    cmd.Parameters.AddWithValue("@Cod", codigo);
                    cmd.Parameters.AddWithValue("@Loc", p.EquipoLocal.Trim());
                    cmd.Parameters.AddWithValue("@Vis", p.EquipoVisitante.Trim());
                    cmd.Parameters.AddWithValue("@Fec", fecha);
                    cmd.Parameters.AddWithValue("@Est", estCod);
                    cmd.ExecuteNonQuery();

                    // Generar 230 asientos en TicketPremiumDB para el nuevo partido
                    string estNum = estCod.Replace("EST-", "");
                    var bloques = new[] { (1, 1, 10), (2, 1, 10), (3, 5, 14), (4, 5, 14), (5, 5, 14) };
                    foreach (var (idx, filas, cols) in bloques)
                    {
                        string locTk = $"L-{estNum}-{idx}";
                        string locFifa = $"L-{codigo}-{idx}";
                        for (int f = 1; f <= filas; f++)
                        {
                            string letra = ((char)(64 + f)).ToString();
                            for (int n = 1; n <= cols; n++)
                            {
                                const string insAs = "INSERT INTO [dbo].[Asientos] ([Codigo], [Fila], [Numero], [Estado], [LocalidadCodigo], [PartidoCodigo]) VALUES (@Cod, @Fila, @Num, N'LIBRE', @Loc, @Par);";
                                using var cmdAs = new SqlCommand(insAs, conn);
                                cmdAs.Parameters.AddWithValue("@Cod", $"AS-{locFifa}-{letra}{n}");
                                cmdAs.Parameters.AddWithValue("@Fila", letra);
                                cmdAs.Parameters.AddWithValue("@Num", n);
                                cmdAs.Parameters.AddWithValue("@Loc", locTk);
                                cmdAs.Parameters.AddWithValue("@Par", codigo);
                                cmdAs.ExecuteNonQuery();
                            }
                        }
                    }
                }
                else
                {
                    const string upd = "UPDATE [dbo].[Partidos] SET [EquipoLocal] = @Loc, [EquipoVisitante] = @Vis, [FechaHora] = @Fec, [EstadioCodigo] = @Est WHERE [Codigo] = @Cod;";
                    using var cmd = new SqlCommand(upd, conn);
                    cmd.Parameters.AddWithValue("@Cod", codigo);
                    cmd.Parameters.AddWithValue("@Loc", p.EquipoLocal.Trim());
                    cmd.Parameters.AddWithValue("@Vis", p.EquipoVisitante.Trim());
                    cmd.Parameters.AddWithValue("@Fec", fecha);
                    cmd.Parameters.AddWithValue("@Est", estCod);
                    cmd.ExecuteNonQuery();
                }
            }

            _fifa.SincronizarPartido(new PartidoFifaProxyDto
            {
                Codigo = codigo,
                EquipoLocal = p.EquipoLocal.Trim(),
                EquipoVisitante = p.EquipoVisitante.Trim(),
                FechaHora = fecha.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                FechaHoraIso = fecha.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                EstadioCodigo = estCod
            });

            return new RespuestaOperacionDto { Exito = true, Codigo = codigo, Mensaje = $"Partido {codigo} guardado y sincronizado con FIFA." };
        }

        public RespuestaOperacionDto EliminarPartido(string codigo)
        {
            using var conn = AbrirConexion();
            using (var cmd = new SqlCommand("DELETE FROM [dbo].[Asientos] WHERE [PartidoCodigo] = @Cod;", conn))
            {
                cmd.Parameters.AddWithValue("@Cod", codigo);
                cmd.ExecuteNonQuery();
            }
            int n;
            using (var cmd = new SqlCommand("DELETE FROM [dbo].[Partidos] WHERE [Codigo] = @Cod;", conn))
            {
                cmd.Parameters.AddWithValue("@Cod", codigo);
                n = cmd.ExecuteNonQuery();
            }
            if (n > 0) _fifa.EliminarPartidoFifa(codigo);
            return new RespuestaOperacionDto { Exito = n > 0, Mensaje = n > 0 ? "Partido eliminado." : "Partido no encontrado." };
        }

        public List<ClienteDto> ListarClientes()
        {
            var lista = new List<ClienteDto>();
            using var conn = AbrirConexion();
            const string sql = "SELECT [Cedula], [Nombre], [Apellido], [FechaNacimiento], ISNULL([Genero], N''), ISNULL([Telefono], N''), ISNULL([Email], N''), [Rol] FROM [dbo].[Clientes] ORDER BY [Nombre];";
            using var cmd = new SqlCommand(sql, conn);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                lista.Add(new ClienteDto
                {
                    Cedula = rd.GetString(0),
                    Nombre = rd.GetString(1),
                    Apellido = rd.GetString(2),
                    FechaNacimiento = rd.GetDateTime(3).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                    Genero = rd.GetString(4),
                    Telefono = rd.GetString(5),
                    Email = rd.GetString(6),
                    Rol = rd.GetString(7)
                });
            }
            return lista;
        }

        public RespuestaOperacionDto GuardarClienteAdmin(ClienteDto c, string? password)
        {
            if (string.IsNullOrWhiteSpace(c.Cedula) || string.IsNullOrWhiteSpace(c.Nombre))
                return new RespuestaOperacionDto { Exito = false, Mensaje = "Cédula y nombre son obligatorios." };

            DateTime fnac = ParseFecha(c.FechaNacimiento, new DateTime(1995, 1, 1));
            using var conn = AbrirConexion();
            bool existe;
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM [dbo].[Clientes] WHERE [Cedula] = @Ced;", conn))
            {
                cmd.Parameters.AddWithValue("@Ced", c.Cedula.Trim());
                existe = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }

            if (!existe)
            {
                string pass = string.IsNullOrWhiteSpace(password) ? "cliente123" : password;
                string hash = BCrypt.Net.BCrypt.HashPassword(pass, 11);
                const string ins = @"
                    INSERT INTO [dbo].[Clientes] ([Cedula], [Nombre], [Apellido], [FechaNacimiento], [Genero], [Telefono], [Email], [PasswordHash], [Rol])
                    VALUES (@Ced, @Nom, @Ape, @Fnac, @Gen, @Tel, @Email, @Hash, @Rol);";
                using var cmd = new SqlCommand(ins, conn);
                cmd.Parameters.AddWithValue("@Ced", c.Cedula.Trim());
                cmd.Parameters.AddWithValue("@Nom", c.Nombre.Trim());
                cmd.Parameters.AddWithValue("@Ape", c.Apellido ?? string.Empty);
                cmd.Parameters.AddWithValue("@Fnac", fnac);
                cmd.Parameters.AddWithValue("@Gen", string.IsNullOrWhiteSpace(c.Genero) ? "MASCULINO" : c.Genero.Trim().ToUpperInvariant());
                cmd.Parameters.AddWithValue("@Tel", c.Telefono ?? string.Empty);
                cmd.Parameters.AddWithValue("@Email", c.Email ?? string.Empty);
                cmd.Parameters.AddWithValue("@Hash", hash);
                cmd.Parameters.AddWithValue("@Rol", string.IsNullOrWhiteSpace(c.Rol) ? "CLIENTE" : c.Rol.Trim().ToUpperInvariant());
                cmd.ExecuteNonQuery();
            }
            else
            {
                const string upd = @"
                    UPDATE [dbo].[Clientes]
                    SET [Nombre] = @Nom, [Apellido] = @Ape, [FechaNacimiento] = @Fnac, [Genero] = @Gen,
                        [Telefono] = @Tel, [Email] = @Email, [Rol] = @Rol
                    WHERE [Cedula] = @Ced;";
                using var cmd = new SqlCommand(upd, conn);
                cmd.Parameters.AddWithValue("@Ced", c.Cedula.Trim());
                cmd.Parameters.AddWithValue("@Nom", c.Nombre.Trim());
                cmd.Parameters.AddWithValue("@Ape", c.Apellido ?? string.Empty);
                cmd.Parameters.AddWithValue("@Fnac", fnac);
                cmd.Parameters.AddWithValue("@Gen", string.IsNullOrWhiteSpace(c.Genero) ? "MASCULINO" : c.Genero.Trim().ToUpperInvariant());
                cmd.Parameters.AddWithValue("@Tel", c.Telefono ?? string.Empty);
                cmd.Parameters.AddWithValue("@Email", c.Email ?? string.Empty);
                cmd.Parameters.AddWithValue("@Rol", string.IsNullOrWhiteSpace(c.Rol) ? "CLIENTE" : c.Rol.Trim().ToUpperInvariant());
                cmd.ExecuteNonQuery();
            }
            return new RespuestaOperacionDto { Exito = true, Codigo = c.Cedula, Mensaje = "Cliente guardado correctamente." };
        }

        public RespuestaOperacionDto EliminarCliente(string cedula)
        {
            using var conn = AbrirConexion();
            using var cmd = new SqlCommand("DELETE FROM [dbo].[Clientes] WHERE [Cedula] = @Ced;", conn);
            cmd.Parameters.AddWithValue("@Ced", cedula);
            int n = cmd.ExecuteNonQuery();
            return new RespuestaOperacionDto { Exito = n > 0, Mensaje = n > 0 ? "Cliente eliminado." : "Cliente no encontrado." };
        }

        // ============================================================
        // 6. Mashups (Divisas Frankfurter, Mapa 16 Estadios, Pagos QR)
        // ============================================================
        public ConversionDivisaDto ConvertirDivisa(string origen, string destino, decimal monto) =>
            MashupExternosModel.ConvertirDivisa(origen, destino, monto);

        public List<EstadioMapaDto> ListarEstadiosMapa()
        {
            var estadios = ListarEstadios();
            var proxPorEstadio = new Dictionary<string, (DateTime Fecha, string Texto)>(StringComparer.OrdinalIgnoreCase);

            using (var conn = AbrirConexion())
            {
                const string sql = "SELECT [EstadioCodigo], [EquipoLocal], [EquipoVisitante], [FechaHora] FROM [dbo].[Partidos];";
                using var cmd = new SqlCommand(sql, conn);
                using var rd = cmd.ExecuteReader();
                while (rd.Read())
                {
                    string est = rd.GetString(0);
                    DateTime fh = FechaPartidoDemo(rd.GetDateTime(3));
                    if (!proxPorEstadio.TryGetValue(est, out var cur) || fh < cur.Fecha)
                    {
                        proxPorEstadio[est] = (fh, $"{rd.GetString(1)} vs {rd.GetString(2)} ({fh:dd/MM/yyyy})");
                    }
                }
            }

            return estadios.Select(e => new EstadioMapaDto
            {
                Codigo = e.Codigo,
                Nombre = e.Nombre,
                Ciudad = e.Ciudad,
                PaisCodigo = e.PaisCodigo,
                PaisNombre = e.PaisNombre,
                CapacidadTotal = e.CapacidadTotal,
                Latitud = e.Latitud,
                Longitud = e.Longitud,
                ProximoPartido = proxPorEstadio.TryGetValue(e.Codigo, out var p) ? p.Texto : "Sin partidos"
            }).ToList();
        }

        public PagoQRDto GenerarCodigoQRPago(string clienteCedula, string comercio, string concepto, decimal monto, string? facturaNumero)
        {
            if (monto <= 0)
                return new PagoQRDto { Exito = false, Mensaje = "El monto del pago QR debe ser mayor a cero." };

            DateTime ahora = DateTime.Now;
            string token = $"TP2026|{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}|{monto.ToString("F2", CultureInfo.InvariantCulture)}";
            string com = string.IsNullOrWhiteSpace(comercio) ? "TicketPremium FIFA 2026" : comercio.Trim();
            string conc = string.IsNullOrWhiteSpace(concepto) ? "Pago de boletería / servicios FIFA 2026" : concepto.Trim();
            string fac = facturaNumero ?? string.Empty;

            int id;
            using (var conn = AbrirConexion())
            {
                const string ins = @"
                    INSERT INTO [dbo].[PagosQR] ([CodigoQR], [FacturaNumero], [ClienteCedula], [Comercio], [Concepto], [Monto], [Estado], [FechaCreacion])
                    OUTPUT INSERTED.[Codigo]
                    VALUES (@Qr, @Fac, @Ced, @Com, @Conc, @Monto, N'PENDIENTE', @Fec);";
                using var cmd = new SqlCommand(ins, conn);
                cmd.Parameters.AddWithValue("@Qr", token);
                cmd.Parameters.AddWithValue("@Fac", string.IsNullOrEmpty(fac) ? DBNull.Value : fac);
                cmd.Parameters.AddWithValue("@Ced", clienteCedula ?? string.Empty);
                cmd.Parameters.AddWithValue("@Com", com);
                cmd.Parameters.AddWithValue("@Conc", conc);
                cmd.Parameters.AddWithValue("@Monto", monto);
                cmd.Parameters.AddWithValue("@Fec", ahora);
                id = Convert.ToInt32(cmd.ExecuteScalar());
            }

            return new PagoQRDto
            {
                Exito = true,
                Codigo = id,
                CodigoQR = token,
                FacturaNumero = fac,
                ClienteCedula = clienteCedula ?? string.Empty,
                Comercio = com,
                Concepto = conc,
                Monto = monto,
                Estado = "PENDIENTE",
                Fecha = ahora.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                ImagenQRBase64 = MashupExternosModel.GenerarImagenQRBase64(token),
                Mensaje = "Código QR generado listo para escanear."
            };
        }

        public PagoQRDto ConfirmarPagoQRIndependiente(string codigoQR, string clienteCedula)
        {
            if (string.IsNullOrWhiteSpace(codigoQR) || string.IsNullOrWhiteSpace(clienteCedula))
                return new PagoQRDto { Exito = false, Mensaje = "Código QR y cédula del pagador son obligatorios." };

            string token = codigoQR.Trim();
            int id = 0;
            string comercio = "TicketPremium FIFA 2026";
            string concepto = "Pago QR FIFA 2026";
            string factura = string.Empty;
            decimal monto = 0m;
            string estado = string.Empty;

            using (var conn = AbrirConexion())
            {
                const string sql = "SELECT [Codigo], [Comercio], [Concepto], ISNULL([FacturaNumero], N''), [Monto], [Estado] FROM [dbo].[PagosQR] WHERE [CodigoQR] = @Qr;";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Qr", token);
                using var rd = cmd.ExecuteReader();
                if (rd.Read())
                {
                    id = rd.GetInt32(0);
                    comercio = rd.GetString(1);
                    concepto = rd.GetString(2);
                    factura = rd.GetString(3);
                    monto = rd.GetDecimal(4);
                    estado = rd.GetString(5);
                }
            }

            if (id == 0)
            {
                // Permitir tambien pagar un token QR estructurado TP2026|REF|CED|MONTO
                var parts = token.Split('|');
                if (parts.Length >= 3 && decimal.TryParse(parts[^1], NumberStyles.Any, CultureInfo.InvariantCulture, out decimal parsedMonto) && parsedMonto > 0)
                {
                    monto = parsedMonto;
                    factura = parts.Length >= 2 ? parts[1] : string.Empty;
                }
                else
                {
                    return new PagoQRDto { Exito = false, Mensaje = $"El código QR '{token}' no existe o es inválido." };
                }
            }
            else if (estado == "COMPLETADO")
            {
                return new PagoQRDto { Exito = false, Mensaje = "Este código QR ya fue pagado anteriormente." };
            }

            // Si el QR corresponde a un Carrito de boletos (CARRITO|asiento1,asiento2...), emitir factura automaticamente
            if (concepto.StartsWith("CARRITO|", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(factura))
            {
                var asientosCod = concepto["CARRITO|".Length..]
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                if (asientosCod.Count > 0)
                {
                    var compraRes = ProcesarCompra(new CompraSolicitudDto
                    {
                        ClienteCedula = clienteCedula.Trim(),
                        MetodoPago = "QR",
                        CodigoQR = token,
                        Items = asientosCod.Select(a => new ItemCompraDto { AsientoCodigo = a }).ToList()
                    });
                    if (!compraRes.Exito)
                        return new PagoQRDto { Exito = false, Mensaje = compraRes.Mensaje };

                    var ctaPost = ConsultarCuentaBancoCliente(clienteCedula.Trim());
                    return new PagoQRDto
                    {
                        Exito = true,
                        Codigo = id,
                        CodigoQR = token,
                        FacturaNumero = compraRes.NumeroFactura,
                        ClienteCedula = clienteCedula.Trim(),
                        Comercio = comercio,
                        Concepto = $"Compra de {asientosCod.Count} entrada(s) - {compraRes.NumeroFactura}",
                        Monto = compraRes.Total,
                        Estado = "COMPLETADO",
                        Fecha = compraRes.Fecha,
                        ImagenQRBase64 = compraRes.ImagenQRBase64,
                        NumeroOperacionBanco = compraRes.NumeroOperacionBanco,
                        SaldoRestanteBanco = ctaPost.Saldo,
                        Mensaje = $"✅ Factura {compraRes.NumeroFactura} emitida y pagada con QR ({asientosCod.Count} boleto(s))."
                    };
                }
            }

            var respBanco = _banco.ProcesarPagoQR(clienteCedula.Trim(), monto, factura, token, comercio);
            if (!respBanco.Exito)
                return new PagoQRDto { Exito = false, Mensaje = respBanco.Mensaje };

            DateTime ahora = DateTime.Now;
            using (var conn = AbrirConexion())
            {
                if (id > 0)
                {
                    const string upd = "UPDATE [dbo].[PagosQR] SET [Estado] = N'COMPLETADO', [ClienteCedula] = @Ced, [FechaPago] = @Fec WHERE [Codigo] = @Id;";
                    using var cmd = new SqlCommand(upd, conn);
                    cmd.Parameters.AddWithValue("@Ced", clienteCedula.Trim());
                    cmd.Parameters.AddWithValue("@Fec", ahora);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
                else
                {
                    const string ins = @"
                        INSERT INTO [dbo].[PagosQR] ([CodigoQR], [FacturaNumero], [ClienteCedula], [Comercio], [Concepto], [Monto], [Estado], [FechaCreacion], [FechaPago])
                        OUTPUT INSERTED.[Codigo]
                        VALUES (@Qr, @Fac, @Ced, @Com, @Conc, @Monto, N'COMPLETADO', @Fec, @Fec);";
                    using var cmd = new SqlCommand(ins, conn);
                    cmd.Parameters.AddWithValue("@Qr", token);
                    cmd.Parameters.AddWithValue("@Fac", string.IsNullOrEmpty(factura) ? DBNull.Value : factura);
                    cmd.Parameters.AddWithValue("@Ced", clienteCedula.Trim());
                    cmd.Parameters.AddWithValue("@Com", comercio);
                    cmd.Parameters.AddWithValue("@Conc", concepto);
                    cmd.Parameters.AddWithValue("@Monto", monto);
                    cmd.Parameters.AddWithValue("@Fec", ahora);
                    id = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }

            return new PagoQRDto
            {
                Exito = true,
                Codigo = id,
                CodigoQR = token,
                FacturaNumero = factura,
                ClienteCedula = clienteCedula.Trim(),
                Comercio = comercio,
                Concepto = concepto,
                Monto = monto,
                Estado = "COMPLETADO",
                Fecha = ahora.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                ImagenQRBase64 = MashupExternosModel.GenerarImagenQRBase64(token),
                NumeroOperacionBanco = respBanco.NumeroOperacion,
                SaldoRestanteBanco = respBanco.SaldoActual,
                Mensaje = respBanco.Mensaje
            };
        }

        public PagoQRDto ConsultarEstadoQR(string codigoQR)
        {
            if (string.IsNullOrWhiteSpace(codigoQR))
                return new PagoQRDto { Exito = false, Mensaje = "Código QR vacío." };
            using var conn = AbrirConexion();
            const string sql = @"
                SELECT [Codigo], [CodigoQR], ISNULL([FacturaNumero], N''), [ClienteCedula], [Comercio], [Concepto], [Monto], [Estado],
                       ISNULL([FechaPago], [FechaCreacion])
                FROM [dbo].[PagosQR]
                WHERE [CodigoQR] = @Qr;";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Qr", codigoQR.Trim());
            using var rd = cmd.ExecuteReader();
            if (!rd.Read())
                return new PagoQRDto { Exito = false, CodigoQR = codigoQR.Trim(), Estado = "NO_ENCONTRADO", Mensaje = "QR no encontrado." };
            return new PagoQRDto
            {
                Exito = true,
                Codigo = rd.GetInt32(0),
                CodigoQR = rd.GetString(1),
                FacturaNumero = rd.GetString(2),
                ClienteCedula = rd.GetString(3),
                Comercio = rd.GetString(4),
                Concepto = rd.GetString(5),
                Monto = rd.GetDecimal(6),
                Estado = rd.GetString(7),
                Fecha = rd.GetDateTime(8).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                Mensaje = rd.GetString(7) == "COMPLETADO" ? $"Pagado en factura {rd.GetString(2)}" : "Pendiente de pago"
            };
        }

        public List<PagoQRDto> ListarHistorialPagosQR(string? clienteCedula)
        {
            var lista = new List<PagoQRDto>();
            using var conn = AbrirConexion();
            const string sql = @"
                SELECT [Codigo], [CodigoQR], ISNULL([FacturaNumero], N''), [ClienteCedula], [Comercio], [Concepto], [Monto], [Estado],
                       ISNULL([FechaPago], [FechaCreacion])
                FROM [dbo].[PagosQR]
                WHERE (@Ced = N'' OR [ClienteCedula] = @Ced)
                ORDER BY [Codigo] DESC;";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Ced", clienteCedula?.Trim() ?? string.Empty);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                string qr = rd.GetString(1);
                lista.Add(new PagoQRDto
                {
                    Exito = true,
                    Codigo = rd.GetInt32(0),
                    CodigoQR = qr,
                    FacturaNumero = rd.GetString(2),
                    ClienteCedula = rd.GetString(3),
                    Comercio = rd.GetString(4),
                    Concepto = rd.GetString(5),
                    Monto = rd.GetDecimal(6),
                    Estado = rd.GetString(7),
                    Fecha = rd.GetDateTime(8).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                    ImagenQRBase64 = MashupExternosModel.GenerarImagenQRBase64(qr)
                });
            }
            return lista;
        }
    }
}
