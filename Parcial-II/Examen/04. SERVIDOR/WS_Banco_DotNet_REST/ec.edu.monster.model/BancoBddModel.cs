using System.Globalization;
using Microsoft.Data.SqlClient;

namespace ec.edu.monster.model
{
    public class BancoBddModel
    {
        public static string ConnectionString { get; set; } = string.Empty;
        private const decimal TasaAnualFija = 16.5m;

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
                using var cmd = new SqlCommand("SELECT COUNT(*) FROM [dbo].[Clientes]", conn);
                int total = Convert.ToInt32(cmd.ExecuteScalar());
                detalle = $"Conectado a BancoDB_Narvaez ({total} clientes)";
                return true;
            }
            catch (Exception ex)
            {
                detalle = ex.Message;
                return false;
            }
        }

        public EvaluacionCreditoDto EvaluarSujetoCredito(string cedula, bool esClienteComercializadora)
        {
            var res = new EvaluacionCreditoDto { Cedula = cedula?.Trim() ?? string.Empty };

            if (string.IsNullOrWhiteSpace(res.Cedula))
            {
                res.Mensaje = "Debe ingresar la cédula del solicitante.";
                return res;
            }

            using var conn = AbrirConexion();

            const string sqlCli = @"
                SELECT [Id], [Nombre], [Apellido], [FechaNacimiento], [Genero], [Estado]
                FROM [dbo].[Clientes]
                WHERE [Cedula] = @Cedula;";
            Guid clienteId = Guid.Empty;
            string nombreCompleto = string.Empty;
            DateTime fechaNac = DateTime.Now;
            string genero = string.Empty;
            string estadoCli = string.Empty;

            using (var cmd = new SqlCommand(sqlCli, conn))
            {
                cmd.Parameters.AddWithValue("@Cedula", res.Cedula);
                using var rd = cmd.ExecuteReader();
                if (!rd.Read())
                {
                    res.Mensaje = $"El solicitante con cédula {res.Cedula} no existe en el Core Bancario.";
                    res.DetalleReglas = "Regla 1 fallida: cliente no registrado en BancoDB_Narvaez.";
                    return res;
                }
                clienteId = rd.GetGuid(0);
                nombreCompleto = $"{rd.GetString(1)} {rd.GetString(2)}".Trim();
                fechaNac = rd.GetDateTime(3);
                genero = rd.GetString(4).Trim().ToUpperInvariant();
                estadoCli = rd.GetString(5).Trim().ToUpperInvariant();
            }

            res.NombreCliente = nombreCompleto;

            // Regla 1: Es cliente de comercializadora y activo en banco
            res.Regla1ClienteActivo = esClienteComercializadora && estadoCli == "ACTIVO";

            // Obtener movimientos ultimos 3 meses y ultimo mes
            DateTime ahora = DateTime.Now;
            DateTime hace1Mes = ahora.AddDays(-30);
            DateTime hace3Meses = ahora.AddMonths(-3);

            var depositos3M = new List<decimal>();
            var retiros3M = new List<decimal>();
            bool depositoUltimoMes = false;

            const string sqlMov = @"
                SELECT m.[Tipo], m.[Monto], m.[Fecha]
                FROM [dbo].[Movimientos] m
                INNER JOIN [dbo].[Cuentas] c ON c.[Numero] = m.[CuentaNumero]
                WHERE c.[ClienteId] = @ClienteId
                  AND m.[Fecha] >= @Hace3Meses;";
            using (var cmd = new SqlCommand(sqlMov, conn))
            {
                cmd.Parameters.AddWithValue("@ClienteId", clienteId);
                cmd.Parameters.AddWithValue("@Hace3Meses", hace3Meses);
                using var rd = cmd.ExecuteReader();
                while (rd.Read())
                {
                    string tipo = rd.GetString(0).Trim().ToUpperInvariant();
                    decimal monto = rd.GetDecimal(1);
                    DateTime fecha = rd.GetDateTime(2);
                    if (tipo == "DEPOSITO" || tipo == "DEPÓSITO")
                    {
                        depositos3M.Add(monto);
                        if (fecha >= hace1Mes)
                            depositoUltimoMes = true;
                    }
                    else if (tipo == "RETIRO")
                    {
                        retiros3M.Add(monto);
                    }
                }
            }

            // Regla 2: Al menos un deposito en el ultimo mes
            res.Regla2DepositoUltimoMes = depositoUltimoMes;

            // Regla 3: No ser menor de 25 anios si genero es MASCULINO
            int edad = ahora.Year - fechaNac.Year;
            if (fechaNac.Date > ahora.Date.AddYears(-edad)) edad--;
            bool esMasculino = genero.StartsWith("M");
            res.Regla3EdadGenero = !esMasculino || edad >= 25;

            // Regla 4: No tener credito activo en el banco
            const string sqlCred = "SELECT COUNT(*) FROM [dbo].[Creditos] WHERE [ClienteId] = @ClienteId AND [Estado] = N'ACTIVO';";
            using (var cmd = new SqlCommand(sqlCred, conn))
            {
                cmd.Parameters.AddWithValue("@ClienteId", clienteId);
                res.Regla4SinCreditoActivo = Convert.ToInt32(cmd.ExecuteScalar()) == 0;
            }

            // Monto maximo: ((PromedioDepositos3M - PromedioRetiros3M) * 30%) * 6
            decimal promDep = depositos3M.Count > 0 ? Math.Round(depositos3M.Average(), 2, MidpointRounding.AwayFromZero) : 0m;
            decimal promRet = retiros3M.Count > 0 ? Math.Round(retiros3M.Average(), 2, MidpointRounding.AwayFromZero) : 0m;
            decimal diferencia = promDep - promRet;
            decimal montoMax = diferencia > 0m
                ? Math.Round((diferencia * 0.30m) * 6m, 2, MidpointRounding.AwayFromZero)
                : 0m;

            res.PromedioDepositos3M = promDep;
            res.PromedioRetiros3M = promRet;
            res.MontoMaximoAprobado = montoMax;

            res.EsSujetoCredito = res.Regla1ClienteActivo
                               && res.Regla2DepositoUltimoMes
                               && res.Regla3EdadGenero
                               && res.Regla4SinCreditoActivo
                               && res.MontoMaximoAprobado > 0m;

            var fallas = new List<string>();
            if (!res.Regla1ClienteActivo)
                fallas.Add(!esClienteComercializadora ? "No es cliente registrado en TicketPremium" : $"Cliente bancario en estado {estadoCli}");
            if (!res.Regla2DepositoUltimoMes)
                fallas.Add("Sin transacción de depósito en el último mes (30 días)");
            if (!res.Regla3EdadGenero)
                fallas.Add($"Solicitante masculino menor de 25 años ({edad} años)");
            if (!res.Regla4SinCreditoActivo)
                fallas.Add("Posee un crédito ACTIVO vigente en el banco");
            if (res.MontoMaximoAprobado <= 0m)
                fallas.Add("Capacidad de endeudamiento insuficiente (Promedio Depósitos <= Promedio Retiros)");

            res.DetalleReglas =
                $"R1(Cliente Activo): {(res.Regla1ClienteActivo ? "OK" : "NO")} | " +
                $"R2(Depósito 30d): {(res.Regla2DepositoUltimoMes ? "OK" : "NO")} | " +
                $"R3(Edad {edad}a/{genero}): {(res.Regla3EdadGenero ? "OK" : "NO")} | " +
                $"R4(Sin Crédito Activo): {(res.Regla4SinCreditoActivo ? "OK" : "NO")}";

            res.Mensaje = res.EsSujetoCredito
                ? $"Sujeto de crédito APROBADO. Cupo máximo autorizado: ${res.MontoMaximoAprobado:F2}."
                : $"Crédito NO autorizado: {string.Join("; ", fallas)}.";

            return res;
        }

        public List<CuotaAmortizacionDto> SimularAmortizacion(decimal monto, int plazoMeses, DateTime? fechaBase = null)
        {
            var tabla = new List<CuotaAmortizacionDto>();
            if (monto <= 0 || plazoMeses < 3 || plazoMeses > 18)
                return tabla;

            DateTime inicio = fechaBase ?? DateTime.Now;
            double tasaPeriodo = (double)TasaAnualFija / 100.0 / 12.0; // 16.5% / 12 = 0.01375
            double factor = 1.0 - Math.Pow(1.0 + tasaPeriodo, -plazoMeses);
            decimal cuotaFija = Math.Round((decimal)((double)monto * tasaPeriodo / factor), 2, MidpointRounding.AwayFromZero);

            // Fila 0: Saldo inicial
            tabla.Add(new CuotaAmortizacionDto
            {
                NumeroCuota = 0,
                ValorCuota = 0.00m,
                InteresPagado = 0.00m,
                CapitalPagado = 0.00m,
                Saldo = Math.Round(monto, 2, MidpointRounding.AwayFromZero),
                FechaPago = inicio.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
            });

            decimal saldo = Math.Round(monto, 2, MidpointRounding.AwayFromZero);
            for (int i = 1; i <= plazoMeses; i++)
            {
                decimal interes = Math.Round(saldo * (decimal)tasaPeriodo, 2, MidpointRounding.AwayFromZero);
                decimal capital;
                decimal valorCuota;

                if (i < plazoMeses)
                {
                    valorCuota = cuotaFija;
                    capital = Math.Round(valorCuota - interes, 2, MidpointRounding.AwayFromZero);
                    saldo = Math.Round(saldo - capital, 2, MidpointRounding.AwayFromZero);
                }
                else
                {
                    decimal capitalNominal = Math.Round(cuotaFija - interes, 2, MidpointRounding.AwayFromZero);
                    if (Math.Abs(saldo - capitalNominal) <= 0.05m)
                    {
                        valorCuota = cuotaFija;
                        capital = capitalNominal;
                        saldo = 0.00m;
                    }
                    else
                    {
                        capital = saldo;
                        valorCuota = Math.Round(capital + interes, 2, MidpointRounding.AwayFromZero);
                        saldo = 0.00m;
                    }
                }

                tabla.Add(new CuotaAmortizacionDto
                {
                    NumeroCuota = i,
                    ValorCuota = valorCuota,
                    InteresPagado = interes,
                    CapitalPagado = capital,
                    Saldo = saldo,
                    FechaPago = inicio.AddMonths(i).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                });
            }

            return tabla;
        }

        public CreditoBancoDto OtorgarCreditoYAmortizar(string cedula, decimal monto, int plazoMeses, bool esClienteComercializadora)
        {
            if (plazoMeses < 3 || plazoMeses > 18)
                return new CreditoBancoDto { Aprobado = false, Cedula = cedula, Mensaje = "El plazo del crédito debe estar entre 3 y 18 meses." };

            if (monto <= 0)
                return new CreditoBancoDto { Aprobado = false, Cedula = cedula, Mensaje = "El monto del crédito debe ser mayor que cero." };

            var eval = EvaluarSujetoCredito(cedula, esClienteComercializadora);
            if (!eval.EsSujetoCredito)
            {
                return new CreditoBancoDto
                {
                    Aprobado = false,
                    Cedula = eval.Cedula,
                    NombreCliente = eval.NombreCliente,
                    Mensaje = eval.Mensaje
                };
            }

            if (monto > eval.MontoMaximoAprobado)
            {
                return new CreditoBancoDto
                {
                    Aprobado = false,
                    Cedula = eval.Cedula,
                    NombreCliente = eval.NombreCliente,
                    Monto = monto,
                    Mensaje = $"El monto solicitado (${monto:F2}) supera el crédito máximo aprobado (${eval.MontoMaximoAprobado:F2})."
                };
            }

            DateTime ahora = DateTime.Now;
            var tabla = SimularAmortizacion(monto, plazoMeses, ahora);
            decimal cuotaMensual = tabla.Count > 1 ? tabla[1].ValorCuota : 0m;

            using var conn = AbrirConexion();
            using var tx = conn.BeginTransaction();
            try
            {
                Guid clienteId;
                const string sqlCid = "SELECT [Id] FROM [dbo].[Clientes] WHERE [Cedula] = @Cedula;";
                using (var cmd = new SqlCommand(sqlCid, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@Cedula", eval.Cedula);
                    clienteId = (Guid)cmd.ExecuteScalar()!;
                }

                // Verificar concurrencia sobre credito activo
                const string sqlChk = "SELECT COUNT(*) FROM [dbo].[Creditos] WITH (UPDLOCK, HOLDLOCK) WHERE [ClienteId] = @Cid AND [Estado] = N'ACTIVO';";
                using (var cmd = new SqlCommand(sqlChk, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@Cid", clienteId);
                    if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                    {
                        tx.Rollback();
                        return new CreditoBancoDto { Aprobado = false, Cedula = eval.Cedula, Mensaje = "El cliente ya posee un crédito activo." };
                    }
                }

                const string insCred = @"
                    INSERT INTO [dbo].[Creditos] ([ClienteId], [Monto], [PlazoMeses], [TasaAnual], [FechaAprobacion], [Estado])
                    OUTPUT INSERTED.[Codigo]
                    VALUES (@Cid, @Monto, @Plazo, @Tasa, @Fecha, N'ACTIVO');";
                int creditoCodigo;
                using (var cmd = new SqlCommand(insCred, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@Cid", clienteId);
                    cmd.Parameters.AddWithValue("@Monto", monto);
                    cmd.Parameters.AddWithValue("@Plazo", plazoMeses);
                    cmd.Parameters.AddWithValue("@Tasa", TasaAnualFija);
                    cmd.Parameters.AddWithValue("@Fecha", ahora);
                    creditoCodigo = Convert.ToInt32(cmd.ExecuteScalar());
                }

                foreach (var fila in tabla)
                {
                    DateTime fp = DateTime.ParseExact(fila.FechaPago, "dd/MM/yyyy", CultureInfo.InvariantCulture);
                    const string insAm = @"
                        INSERT INTO [dbo].[Amortizaciones] ([CreditoCodigo], [NumeroCuota], [ValorCuota], [InteresPagado], [CapitalPagado], [Saldo], [FechaPago])
                        VALUES (@Cred, @Num, @Val, @Int, @Cap, @Saldo, @Fecha);";
                    using var cmd = new SqlCommand(insAm, conn, tx);
                    cmd.Parameters.AddWithValue("@Cred", creditoCodigo);
                    cmd.Parameters.AddWithValue("@Num", fila.NumeroCuota);
                    cmd.Parameters.AddWithValue("@Val", fila.ValorCuota);
                    cmd.Parameters.AddWithValue("@Int", fila.InteresPagado);
                    cmd.Parameters.AddWithValue("@Cap", fila.CapitalPagado);
                    cmd.Parameters.AddWithValue("@Saldo", fila.Saldo);
                    cmd.Parameters.AddWithValue("@Fecha", fp);
                    cmd.ExecuteNonQuery();
                }

                tx.Commit();
                return new CreditoBancoDto
                {
                    Aprobado = true,
                    CreditoCodigo = creditoCodigo,
                    Cedula = eval.Cedula,
                    NombreCliente = eval.NombreCliente,
                    Monto = monto,
                    PlazoMeses = plazoMeses,
                    TasaAnual = TasaAnualFija,
                    CuotaMensual = cuotaMensual,
                    FechaAprobacion = ahora.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                    Estado = "ACTIVO",
                    Mensaje = $"Crédito #{creditoCodigo} aprobado por ${monto:F2} a {plazoMeses} cuotas de ${cuotaMensual:F2}.",
                    TablaAmortizacion = tabla
                };
            }
            catch (Exception ex)
            {
                try { tx.Rollback(); } catch { }
                return new CreditoBancoDto { Aprobado = false, Cedula = eval.Cedula, Mensaje = $"Error Banco al otorgar crédito: {ex.Message}" };
            }
        }

        public List<CreditoBancoDto> ConsultarCreditosCliente(string cedula)
        {
            var lista = new List<CreditoBancoDto>();
            using var conn = AbrirConexion();

            const string sql = @"
                SELECT cr.[Codigo], cl.[Cedula], cl.[Nombre] + N' ' + cl.[Apellido], cr.[Monto], cr.[PlazoMeses],
                       cr.[TasaAnual], cr.[FechaAprobacion], cr.[Estado]
                FROM [dbo].[Creditos] cr
                INNER JOIN [dbo].[Clientes] cl ON cl.[Id] = cr.[ClienteId]
                WHERE cl.[Cedula] = @Cedula
                ORDER BY cr.[Codigo] DESC;";
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@Cedula", cedula);
                using var rd = cmd.ExecuteReader();
                while (rd.Read())
                {
                    lista.Add(new CreditoBancoDto
                    {
                        Aprobado = true,
                        CreditoCodigo = rd.GetInt32(0),
                        Cedula = rd.GetString(1),
                        NombreCliente = rd.GetString(2),
                        Monto = rd.GetDecimal(3),
                        PlazoMeses = rd.GetInt32(4),
                        TasaAnual = rd.GetDecimal(5),
                        FechaAprobacion = rd.GetDateTime(6).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                        Estado = rd.GetString(7)
                    });
                }
            }

            foreach (var cr in lista)
            {
                const string sqlAm = @"
                    SELECT [NumeroCuota], [ValorCuota], [InteresPagado], [CapitalPagado], [Saldo], [FechaPago]
                    FROM [dbo].[Amortizaciones]
                    WHERE [CreditoCodigo] = @Cred
                    ORDER BY [NumeroCuota];";
                using var cmd = new SqlCommand(sqlAm, conn);
                cmd.Parameters.AddWithValue("@Cred", cr.CreditoCodigo);
                using var rd = cmd.ExecuteReader();
                while (rd.Read())
                {
                    cr.TablaAmortizacion.Add(new CuotaAmortizacionDto
                    {
                        NumeroCuota = rd.GetInt32(0),
                        ValorCuota = rd.GetDecimal(1),
                        InteresPagado = rd.GetDecimal(2),
                        CapitalPagado = rd.GetDecimal(3),
                        Saldo = rd.GetDecimal(4),
                        FechaPago = rd.GetDateTime(5).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                    });
                }
                if (cr.TablaAmortizacion.Count > 1)
                    cr.CuotaMensual = cr.TablaAmortizacion[1].ValorCuota;
            }

            return lista;
        }

        public CuentaBancoDto ConsultarCuentaCliente(string cedula)
        {
            var res = new CuentaBancoDto { Cedula = cedula };
            using var conn = AbrirConexion();

            const string sql = @"
                SELECT TOP 1 cl.[Nombre] + N' ' + cl.[Apellido], cl.[Estado], cu.[Numero], cu.[Tipo], cu.[Saldo]
                FROM [dbo].[Clientes] cl
                LEFT JOIN [dbo].[Cuentas] cu ON cu.[ClienteId] = cl.[Id]
                WHERE cl.[Cedula] = @Cedula;";
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@Cedula", cedula);
                using var rd = cmd.ExecuteReader();
                if (!rd.Read()) return res;

                res.Encontrada = true;
                res.NombreCompleto = rd.GetString(0);
                res.EstadoCliente = rd.GetString(1);
                res.NumeroCuenta = rd.IsDBNull(2) ? string.Empty : rd.GetString(2);
                res.TipoCuenta = rd.IsDBNull(3) ? string.Empty : rd.GetString(3);
                res.Saldo = rd.IsDBNull(4) ? 0m : rd.GetDecimal(4);
            }

            if (!string.IsNullOrEmpty(res.NumeroCuenta))
            {
                const string sqlMov = @"
                    SELECT TOP 20 [Codigo], [CuentaNumero], [Tipo], [Monto], [Fecha]
                    FROM [dbo].[Movimientos]
                    WHERE [CuentaNumero] = @Cuenta
                    ORDER BY [Fecha] DESC, [Codigo] DESC;";
                using var cmd = new SqlCommand(sqlMov, conn);
                cmd.Parameters.AddWithValue("@Cuenta", res.NumeroCuenta);
                using var rd = cmd.ExecuteReader();
                while (rd.Read())
                {
                    res.Movimientos.Add(new MovimientoBancoDto
                    {
                        Codigo = rd.GetInt32(0),
                        CuentaNumero = rd.GetString(1),
                        Tipo = rd.GetString(2),
                        Monto = rd.GetDecimal(3),
                        Fecha = rd.GetDateTime(4).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)
                    });
                }
            }

            return res;
        }

        public RespuestaPagoQRBancoDto RegistrarMovimientoBancario(string cedula, string tipo, decimal monto)
        {
            if (monto <= 0)
                return new RespuestaPagoQRBancoDto { Exito = false, Mensaje = "El monto debe ser mayor que cero." };

            string tipoNorm = (tipo ?? "").Trim().ToUpperInvariant();
            if (tipoNorm != "DEPOSITO" && tipoNorm != "RETIRO")
                return new RespuestaPagoQRBancoDto { Exito = false, Mensaje = "Tipo de movimiento inválido (use DEPOSITO o RETIRO)." };

            using var conn = AbrirConexion();
            using var tx = conn.BeginTransaction();
            try
            {
                const string sql = @"
                    SELECT TOP 1 cu.[Numero], cu.[Saldo], cl.[Estado]
                    FROM [dbo].[Clientes] cl
                    INNER JOIN [dbo].[Cuentas] cu WITH (UPDLOCK, ROWLOCK) ON cu.[ClienteId] = cl.[Id]
                    WHERE cl.[Cedula] = @Cedula;";
                string cuenta = string.Empty;
                decimal saldoAnt = 0m;
                string estado = string.Empty;

                using (var cmd = new SqlCommand(sql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@Cedula", cedula);
                    using var rd = cmd.ExecuteReader();
                    if (!rd.Read())
                    {
                        tx.Rollback();
                        return new RespuestaPagoQRBancoDto { Exito = false, Mensaje = "Cliente o cuenta no encontrada en BancoDB_Narvaez." };
                    }
                    cuenta = rd.GetString(0);
                    saldoAnt = rd.GetDecimal(1);
                    estado = rd.GetString(2);
                }

                if (estado != "ACTIVO")
                {
                    tx.Rollback();
                    return new RespuestaPagoQRBancoDto { Exito = false, Mensaje = $"Cliente en estado {estado}." };
                }

                if (tipoNorm == "RETIRO" && saldoAnt < monto)
                {
                    tx.Rollback();
                    return new RespuestaPagoQRBancoDto { Exito = false, Mensaje = $"Saldo insuficiente (${saldoAnt:F2})." };
                }

                decimal nuevoSaldo = tipoNorm == "DEPOSITO" ? saldoAnt + monto : saldoAnt - monto;
                DateTime ahora = DateTime.Now;

                using (var cmd = new SqlCommand("UPDATE [dbo].[Cuentas] SET [Saldo] = @Saldo WHERE [Numero] = @Cuenta;", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@Saldo", nuevoSaldo);
                    cmd.Parameters.AddWithValue("@Cuenta", cuenta);
                    cmd.ExecuteNonQuery();
                }

                using (var cmd = new SqlCommand("INSERT INTO [dbo].[Movimientos] ([CuentaNumero], [Tipo], [Monto], [Fecha]) VALUES (@Cuenta, @Tipo, @Monto, @Fecha);", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@Cuenta", cuenta);
                    cmd.Parameters.AddWithValue("@Tipo", tipoNorm);
                    cmd.Parameters.AddWithValue("@Monto", monto);
                    cmd.Parameters.AddWithValue("@Fecha", ahora);
                    cmd.ExecuteNonQuery();
                }

                tx.Commit();
                return new RespuestaPagoQRBancoDto
                {
                    Exito = true,
                    NumeroOperacion = $"MOV-{ahora:yyyyMMddHHmmss}",
                    CuentaDebitada = cuenta,
                    SaldoAnterior = saldoAnt,
                    SaldoActual = nuevoSaldo,
                    Fecha = ahora.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                    Mensaje = $"{tipoNorm} por ${monto:F2} registrado correctamente."
                };
            }
            catch (Exception ex)
            {
                try { tx.Rollback(); } catch { }
                return new RespuestaPagoQRBancoDto { Exito = false, Mensaje = ex.Message };
            }
        }

        public RespuestaPagoQRBancoDto ProcesarPagoQR(string cedula, decimal monto, string referenciaFactura, string codigoQR, string comercio)
        {
            if (monto <= 0)
                return new RespuestaPagoQRBancoDto { Exito = false, Mensaje = "Monto QR inválido." };

            using var conn = AbrirConexion();
            using var tx = conn.BeginTransaction();
            try
            {
                const string sql = @"
                    SELECT TOP 1 cl.[Id], cl.[Estado], cu.[Numero], cu.[Saldo]
                    FROM [dbo].[Clientes] cl
                    INNER JOIN [dbo].[Cuentas] cu WITH (UPDLOCK, ROWLOCK) ON cu.[ClienteId] = cl.[Id]
                    WHERE cl.[Cedula] = @Cedula;";
                Guid clienteId;
                string estado;
                string cuenta;
                decimal saldoAnt;

                using (var cmd = new SqlCommand(sql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@Cedula", cedula);
                    using var rd = cmd.ExecuteReader();
                    if (!rd.Read())
                    {
                        tx.Rollback();
                        return new RespuestaPagoQRBancoDto { Exito = false, Mensaje = $"Cliente {cedula} sin cuenta bancaria en BancoDB_Narvaez." };
                    }
                    clienteId = rd.GetGuid(0);
                    estado = rd.GetString(1);
                    cuenta = rd.GetString(2);
                    saldoAnt = rd.GetDecimal(3);
                }

                if (!estado.Equals("ACTIVO", StringComparison.OrdinalIgnoreCase))
                {
                    tx.Rollback();
                    return new RespuestaPagoQRBancoDto { Exito = false, Mensaje = $"La cuenta del cliente está en estado {estado}." };
                }

                if (saldoAnt < monto)
                {
                    tx.Rollback();
                    return new RespuestaPagoQRBancoDto { Exito = false, Mensaje = $"Saldo insuficiente para Pago QR (Disponible: ${saldoAnt:F2}, Requerido: ${monto:F2})." };
                }

                decimal saldoAct = Math.Round(saldoAnt - monto, 2, MidpointRounding.AwayFromZero);
                DateTime ahora = DateTime.Now;

                using (var cmd = new SqlCommand("UPDATE [dbo].[Cuentas] SET [Saldo] = @Saldo WHERE [Numero] = @Cuenta;", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@Saldo", saldoAct);
                    cmd.Parameters.AddWithValue("@Cuenta", cuenta);
                    cmd.ExecuteNonQuery();
                }

                using (var cmd = new SqlCommand("INSERT INTO [dbo].[Movimientos] ([CuentaNumero], [Tipo], [Monto], [Fecha]) VALUES (@Cuenta, N'RETIRO', @Monto, @Fecha);", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@Cuenta", cuenta);
                    cmd.Parameters.AddWithValue("@Monto", monto);
                    cmd.Parameters.AddWithValue("@Fecha", ahora);
                    cmd.ExecuteNonQuery();
                }

                int pagoId;
                const string insQr = @"
                    INSERT INTO [dbo].[PagosQRBanco] ([CodigoQR], [ClienteId], [CuentaNumero], [Comercio], [ReferenciaFactura], [Monto], [Estado], [Fecha])
                    OUTPUT INSERTED.[Codigo]
                    VALUES (@Qr, @Cid, @Cuenta, @Comercio, @Ref, @Monto, N'COMPLETADO', @Fecha);";
                using (var cmd = new SqlCommand(insQr, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@Qr", codigoQR);
                    cmd.Parameters.AddWithValue("@Cid", clienteId);
                    cmd.Parameters.AddWithValue("@Cuenta", cuenta);
                    cmd.Parameters.AddWithValue("@Comercio", string.IsNullOrWhiteSpace(comercio) ? "TicketPremium FIFA 2026" : comercio);
                    cmd.Parameters.AddWithValue("@Ref", referenciaFactura ?? string.Empty);
                    cmd.Parameters.AddWithValue("@Monto", monto);
                    cmd.Parameters.AddWithValue("@Fecha", ahora);
                    pagoId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                tx.Commit();
                return new RespuestaPagoQRBancoDto
                {
                    Exito = true,
                    NumeroOperacion = $"QRB-{pagoId:D5}",
                    CuentaDebitada = cuenta,
                    SaldoAnterior = saldoAnt,
                    SaldoActual = saldoAct,
                    Fecha = ahora.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                    Mensaje = $"Pago QR aprobado desde cuenta {cuenta}. Nuevo saldo: ${saldoAct:F2}."
                };
            }
            catch (Exception ex)
            {
                try { tx.Rollback(); } catch { }
                return new RespuestaPagoQRBancoDto { Exito = false, Mensaje = $"Error Banco Pago QR: {ex.Message}" };
            }
        }
    }
}
