using ec.edu.monster.controller;
using ec.edu.monster.model;

namespace ec.edu.monster.view
{
    public class ConsolaView
    {
        private readonly AppControlador _ctrl = new();

        public void Ejecutar()
        {
            Console.Title = "TicketPremium FIFA 2027 - Cliente Consola RESTful .NET (GR04)";
            Console.WriteLine("=================================================================");
            Console.WriteLine("  TICKET PREMIUM FIFA 2027 — CLIENTE CONSOLA RESTful .NET (GR04)");
            Console.WriteLine($"  Endpoint: {_ctrl.EndpointActual}");
            Console.WriteLine("=================================================================");

            while (true)
            {
                if (_ctrl.SesionActual == null)
                {
                    if (!MenuAcceso()) return;
                }
                else
                {
                    MenuPrincipal();
                }
            }
        }

        private bool MenuAcceso()
        {
            Console.WriteLine("\n--- ACCESO AL SISTEMA ---");
            Console.WriteLine("1. Iniciar Sesión (Ej. Admin: 1712345675 / Monster9 | Cliente: 1718765439 / cliente123)");
            Console.WriteLine("2. Registrar Nuevo Cliente");
            Console.WriteLine("0. Salir");
            Console.Write("Opción: ");
            string op = Console.ReadLine()?.Trim() ?? "";
            if (op == "0") return false;

            if (op == "2")
            {
                Console.Write("Cédula: "); string ced = Console.ReadLine()?.Trim() ?? "";
                Console.Write("Nombre: "); string nom = Console.ReadLine()?.Trim() ?? "";
                Console.Write("Apellido: "); string ape = Console.ReadLine()?.Trim() ?? "";
                Console.Write("Fecha Nacimiento (dd/MM/yyyy): "); string fnac = Console.ReadLine()?.Trim() ?? "01/01/1995";
                Console.Write("Género (MASCULINO/FEMENINO): "); string gen = Console.ReadLine()?.Trim() ?? "MASCULINO";
                Console.Write("Email: "); string mail = Console.ReadLine()?.Trim() ?? "";
                Console.Write("Contraseña: "); string pass = Console.ReadLine()?.Trim() ?? "cliente123";
                var reg = _ctrl.RegistrarCliente(new ClienteDto
                {
                    Cedula = ced, Nombre = nom, Apellido = ape, FechaNacimiento = fnac, Genero = gen, Email = mail
                }, pass);
                Console.WriteLine(reg.Exito ? $"[OK] {reg.Mensaje}" : $"[ERROR] {reg.Mensaje}");
                return true;
            }

            Console.Write("Cédula o Email: ");
            string user = Console.ReadLine()?.Trim() ?? "";
            Console.Write("Contraseña: ");
            string pwd = Console.ReadLine()?.Trim() ?? "";
            try
            {
                var ses = _ctrl.Login(user, pwd);
                Console.WriteLine(ses.Autenticado
                    ? $"\n[OK] {ses.Mensaje} | Rol: {ses.Rol} | Cédula: {ses.Cedula}"
                    : $"\n[ERROR] {ses.Mensaje}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR REST] {ex.Message}");
            }
            return true;
        }

        private void MenuPrincipal()
        {
            var ses = _ctrl.SesionActual!;
            Console.WriteLine($"\n================ MENÚ PRINCIPAL ({ses.NombreCompleto} [{ses.Rol}]) ================");
            Console.WriteLine("1. Partidos FIFA 2027 Disponibles");
            Console.WriteLine("2. Localidades, Asientos e Inspección de Ocupante");
            Console.WriteLine($"3. Carrito ({_ctrl.Carrito.Count} items) y Facturación (Efectivo / Crédito Directo / QR)");
            Console.WriteLine("4. Mis Compras, Créditos y Cuenta Bancaria");
            Console.WriteLine("5. Reporte Resumen de Ventas de un Partido");
            Console.WriteLine("6. Mashups (Conversión Divisas, Mapa 16 Estadios, Pagos QR)");
            Console.WriteLine("7. Administración CRUD (Países, Estadios, Localidades, Partidos, Clientes)");
            Console.WriteLine("8. Cerrar Sesión");
            Console.Write("Opción: ");
            string op = Console.ReadLine()?.Trim() ?? "";

            try
            {
                switch (op)
                {
                    case "1": VerPartidos(); break;
                    case "2": VerLocalidadesYAsientos(); break;
                    case "3": VerCarritoYFacturar(); break;
                    case "4": VerMisComprasYCreditos(); break;
                    case "5": VerReporteVentas(); break;
                    case "6": MenuMashups(); break;
                    case "7": MenuAdminCrud(); break;
                    case "8": _ctrl.Logout(); break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] {ex.Message}");
            }
        }

        private void VerPartidos()
        {
            var partidos = _ctrl.ListarPartidosDisponibles();
            Console.WriteLine($"\n--- PARTIDOS DISPONIBLES ({partidos.Count}) ---");
            Console.Write("Filtro país, equipo, grupo (ej. Grupo E) o Eliminatorias (Enter para primeros 20): ");
            string f = Console.ReadLine()?.Trim() ?? "";
            var filtrados = string.IsNullOrEmpty(f)
                ? partidos.Take(20).ToList()
                : partidos.Where(p => p.Grupo.Equals(f, StringComparison.OrdinalIgnoreCase)
                                   || p.EquipoLocal.Contains(f, StringComparison.OrdinalIgnoreCase)
                                   || p.EquipoVisitante.Contains(f, StringComparison.OrdinalIgnoreCase)
                                   || p.PaisNombre.Contains(f, StringComparison.OrdinalIgnoreCase)
                                   || p.Codigo.Contains(f, StringComparison.OrdinalIgnoreCase)).ToList();

            foreach (var p in filtrados)
                Console.WriteLine($"{p.Codigo,-8} | {p.Grupo,-13} | {p.EquipoLocal,-16} vs {p.EquipoVisitante,-18} | {p.FechaHora,-16} | {p.EstadioNombre} ({p.PaisCodigo}) | Disp: {p.TotalDisponibles}");
        }

        private void VerLocalidadesYAsientos()
        {
            Console.Write("Partido (ej. 1 o PAR-001, Enter para volver): ");
            string codigo = Console.ReadLine()?.Trim().ToUpperInvariant() ?? "";
            if (codigo.Length == 0) return;
            if (int.TryParse(codigo, out int numero) && numero > 0)
                codigo = $"PAR-{numero:D3}";

            var asientos = _ctrl.ListarAsientosPartido(codigo);
            if (asientos.Count == 0)
            {
                Console.WriteLine("No se encontraron asientos. Revisa el partido seleccionado.");
                return;
            }
            SeleccionarAsientos(codigo, asientos);
        }

        private void SeleccionarAsientos(string codPar, List<AsientoMapaDto> asientos)
        {
            var localidades = asientos.GroupBy(a => a.LocalidadCodigo)
                .OrderBy(g => g.Key)
                .Select(g => g.OrderBy(a => a.Fila).ThenBy(a => a.Numero).ToList())
                .ToList();
            bool EnCarrito(AsientoMapaDto a) => _ctrl.Carrito.Any(i => i.AsientoCodigo == a.Codigo);

            while (true)
            {
                Console.WriteLine($"\n--- LOCALIDADES {codPar} ---");
                for (int i = 0; i < localidades.Count; i++)
                {
                    var zona = localidades[i];
                    int libres = zona.Count(a => a.Estado == "LIBRE" && !EnCarrito(a));
                    Console.WriteLine($"{i + 1}. {zona[0].DescripcionLocalidad,-25} | Libres: {libres,3} | ${zona[0].Precio:F2}");
                }
                Console.Write("Número de localidad (Enter para volver al menú): ");
                string opcion = Console.ReadLine()?.Trim() ?? "";
                if (opcion.Length == 0) return;
                if (!int.TryParse(opcion, out int indice) || indice < 1 || indice > localidades.Count)
                {
                    Console.WriteLine("Localidad inválida. Elige un número de la lista.");
                    continue;
                }

                var seleccion = localidades[indice - 1];
                while (true)
                {
                    Console.WriteLine($"\n{seleccion[0].DescripcionLocalidad} | L libre · R reservado · X ocupado · C en carrito");
                    foreach (var fila in seleccion.GroupBy(a => a.Fila))
                    {
                        foreach (var a in fila)
                        {
                            string estado = EnCarrito(a) ? "C" : a.Estado switch
                            {
                                "LIBRE" => "L", "RESERVADO" => "R", _ => "X"
                            };
                            Console.Write($"{a.Fila}{a.Numero}({estado}) ");
                        }
                        Console.WriteLine();
                    }

                    Console.Write("Asiento (ej. A1), I A1 para inspeccionar, Enter para cambiar de localidad: ");
                    string entrada = Console.ReadLine()?.Trim().ToUpperInvariant() ?? "";
                    if (entrada.Length == 0) break;
                    bool inspeccionar = entrada.StartsWith("I ", StringComparison.Ordinal);
                    string etiqueta = inspeccionar ? entrada[2..].Trim() : entrada;
                    var seat = seleccion.FirstOrDefault(a =>
                        etiqueta.Equals($"{a.Fila}{a.Numero}", StringComparison.OrdinalIgnoreCase)
                        || etiqueta.Equals(a.Codigo, StringComparison.OrdinalIgnoreCase));
                    if (seat == null)
                    {
                        Console.WriteLine("Ese asiento no existe en esta localidad.");
                        continue;
                    }
                    if (inspeccionar)
                    {
                        InspeccionarAsiento(seat.Codigo);
                        continue;
                    }
                    if (EnCarrito(seat) || seat.Estado != "LIBRE")
                    {
                        Console.WriteLine(EnCarrito(seat) ? "Ya está en el carrito." : "El asiento no está libre.");
                        continue;
                    }
                    AgregarAsiento(codPar, seat);
                    Console.Write("¿Agregar otro asiento en esta localidad? (S/N, Enter para ir al menú): ");
                    if (!string.Equals(Console.ReadLine()?.Trim(), "S", StringComparison.OrdinalIgnoreCase)) return;
                }
            }
        }

        private void AgregarAsiento(string codPar, AsientoMapaDto seat)
        {
            Console.Write("Nombre del ocupante (Enter = titular sesión): ");
            string nomOc = Console.ReadLine()?.Trim() ?? "";
            Console.Write("Cédula del ocupante (Enter = titular sesión): ");
            string cedOc = Console.ReadLine()?.Trim() ?? "";
            var ses = _ctrl.SesionActual!;
            _ctrl.Carrito.Add(new ItemCompraDto
            {
                PartidoCodigo = codPar,
                LocalidadCodigo = seat.LocalidadCodigo,
                AsientoCodigo = seat.Codigo,
                PrecioUnitario = seat.Precio,
                NombreOcupante = string.IsNullOrEmpty(nomOc) ? ses.NombreCompleto : nomOc,
                CedulaOcupante = string.IsNullOrEmpty(cedOc) ? ses.Cedula : cedOc
            });
            Console.WriteLine($"[OK] {seat.DescripcionLocalidad} · {seat.Fila}{seat.Numero} en el carrito (${seat.Precio:F2}).");
        }

        private void InspeccionarAsiento(string codAs)
        {
            var det = _ctrl.ObtenerDetalleOcupanteAsiento(codAs);
            Console.WriteLine(det.Encontrado
                ? $"Estado: {det.Estado} | Factura: {det.FacturaNumero} | Comprador: {det.ClienteComprador} | Ocupante: {det.NombreOcupante} ({det.CedulaOcupante}) | {det.Mensaje}"
                : det.Mensaje);
        }

        private void VerCarritoYFacturar()
        {
            Console.WriteLine("\n--- CARRITO DE COMPRAS ---");
            if (_ctrl.Carrito.Count == 0)
            {
                Console.WriteLine("El carrito está vacío.");
                return;
            }
            for (int i = 0; i < _ctrl.Carrito.Count; i++)
            {
                var it = _ctrl.Carrito[i];
                Console.WriteLine($"{i + 1}. {it.PartidoCodigo} | {it.AsientoCodigo} | ${it.PrecioUnitario:F2} | Ocupante: {it.NombreOcupante}");
            }
            decimal sub = _ctrl.Carrito.Sum(x => x.PrecioUnitario);
            Console.WriteLine($"Subtotal: ${sub:F2}");
            Console.WriteLine("Opciones: [1] Pagar Efectivo (-12% + IVA 15%) | [2] Crédito Directo | [3] Pago QR | [4] Vaciar | [0] Volver");
            string op = Console.ReadLine()?.Trim() ?? "";
            if (op == "0") return;
            if (op == "4") { _ctrl.Carrito.Clear(); Console.WriteLine("Carrito vaciado."); return; }

            Console.Write($"Cédula cliente comprador (Enter = {_ctrl.SesionActual!.Cedula}): ");
            string ced = Console.ReadLine()?.Trim() ?? "";
            if (string.IsNullOrEmpty(ced)) ced = _ctrl.SesionActual!.Cedula;

            string metodo = op == "2" ? "CREDITO" : op == "3" ? "QR" : "EFECTIVO";
            int plazo = 6;
            if (metodo == "CREDITO")
            {
                var eval = _ctrl.EvaluarCreditoDirecto(ced);
                Console.WriteLine($"Evaluación Core Bancario: {eval.DetalleReglas}");
                Console.WriteLine($"Resultado: {eval.Mensaje}");
                if (!eval.EsSujetoCredito) return;

                Console.Write("Plazo en meses (3 a 18): ");
                if (!int.TryParse(Console.ReadLine(), out plazo) || plazo < 3 || plazo > 18) plazo = 6;
                decimal totalCred = Math.Round(sub * 1.15m, 2);
                var sim = _ctrl.SimularTablaAmortizacion(totalCred, plazo);
                Console.WriteLine("\n# Cuota | Valor Cuota | Interés Pagado | Capital Pagado | Saldo");
                foreach (var q in sim)
                    Console.WriteLine($"{q.NumeroCuota,7} | ${q.ValorCuota,10:F2} | ${q.InteresPagado,13:F2} | ${q.CapitalPagado,13:F2} | ${q.Saldo,9:F2}");
            }

            var res = _ctrl.ProcesarCompra(ced, metodo, plazo);
            if (!res.Exito)
            {
                Console.WriteLine($"[RECHAZADO] {res.Mensaje}");
                return;
            }
            _ctrl.Carrito.Clear();
            Console.WriteLine("\n================ FACTURA GENERADA ================");
            Console.WriteLine($"Factura: {res.NumeroFactura} | Fecha: {res.Fecha}");
            Console.WriteLine($"Cliente: {res.ClienteNombre} ({res.ClienteCedula}) | Método: {res.MetodoPago}");
            Console.WriteLine($"Subtotal: ${res.Subtotal:F2} | Descuento: -${res.Descuento:F2} | IVA 15%: ${res.Iva:F2} | TOTAL: ${res.Total:F2}");
            if (!string.IsNullOrEmpty(res.CodigoQR))
                Console.WriteLine($"QR Token: {res.CodigoQR} | Op. Banco: {res.NumeroOperacionBanco}");
            if (res.CreditoCodigo > 0)
                Console.WriteLine($"Crédito #{res.CreditoCodigo} aprobado con {res.TablaAmortizacion.Count - 1} cuotas.");
        }

        private void VerMisComprasYCreditos()
        {
            string ced = _ctrl.SesionActual!.Cedula;
            var compras = _ctrl.ListarComprasCliente(ced);
            Console.WriteLine($"\n--- MIS COMPRAS ({compras.Count}) ---");
            foreach (var b in compras)
                Console.WriteLine($"{b.FacturaNumero} | {b.FechaCompra} | {b.Partido} | {b.Localidad} {b.AsientoCodigo} | Ocupante: {b.NombreOcupante} | ${b.PrecioUnitario:F2} ({b.MetodoPago})");

            var cuenta = _ctrl.ConsultarCuentaBancoCliente(ced);
            if (cuenta.Encontrada)
                Console.WriteLine($"\nCuenta Banco: {cuenta.NumeroCuenta} ({cuenta.TipoCuenta}) | Saldo: ${cuenta.Saldo:F2}");

            var creds = _ctrl.ConsultarCreditosCliente(ced);
            Console.WriteLine($"Créditos registrados: {creds.Count}");
            foreach (var c in creds)
                Console.WriteLine($"  Crédito #{c.CreditoCodigo} | Monto: ${c.Monto:F2} | {c.PlazoMeses} cuotas de ${c.CuotaMensual:F2} | {c.Estado}");
        }

        private void VerReporteVentas()
        {
            Console.Write("Código de partido (ej. PAR-001): ");
            string cod = Console.ReadLine()?.Trim().ToUpperInvariant() ?? "PAR-001";
            var rep = _ctrl.ObtenerReporteVentasPartido(cod);
            Console.WriteLine($"\nPartido: {rep.Partido} | Fecha: {rep.Fecha} | Estadio: {rep.Estadio}");
            Console.WriteLine("Localidad                | Vendidos | Total recaudado");
            Console.WriteLine("-------------------------------------------------------");
            foreach (var d in rep.Detalles)
                Console.WriteLine($"{d.Localidad,-24} | {d.Vendidos,8} | ${d.TotalRecaudado,14:F2}");
            Console.WriteLine($"TOTAL                    | {rep.TotalVendidos,8} | ${rep.TotalRecaudado,14:F2}");
        }

        private void MenuMashups()
        {
            Console.WriteLine("\n--- MASHUPS ---");
            Console.WriteLine("1. Conversión de Divisas (Frankfurter API v2)");
            Console.WriteLine("2. Mapa de 16 Estadios FIFA 2027 (Coordenadas GPS)");
            Console.WriteLine("3. Pagos QR (Generar / Pagar / Historial)");
            Console.Write("Opción: ");
            string op = Console.ReadLine()?.Trim() ?? "";
            if (op == "1")
            {
                Console.Write("Moneda origen (USD/EUR/MXN/CAD/GBP): "); string o = Console.ReadLine()?.Trim() ?? "USD";
                Console.Write("Moneda destino: "); string d = Console.ReadLine()?.Trim() ?? "EUR";
                Console.Write("Monto: "); decimal.TryParse(Console.ReadLine(), out decimal m);
                var r = _ctrl.ConvertirDivisa(o, d, m <= 0 ? 100 : m);
                Console.WriteLine(r.Exito
                    ? $"{r.MontoOriginal:F2} {r.Origen} = {r.MontoConvertido:F2} {r.Destino} (Tasa {r.Tasa} | {r.Fecha} | {r.Fuente})"
                    : r.Mensaje);
            }
            else if (op == "2")
            {
                foreach (var e in _ctrl.ListarEstadiosMapa())
                    Console.WriteLine($"{e.Codigo} | {e.Nombre,-24} | {e.Ciudad} ({e.PaisCodigo}) | GPS: {e.Latitud:F4}, {e.Longitud:F4} | {e.ProximoPartido}");
            }
            else if (op == "3")
            {
                Console.WriteLine("1. Generar QR | 2. Pagar QR | 3. Historial");
                string sq = Console.ReadLine()?.Trim() ?? "";
                if (sq == "1")
                {
                    Console.Write("Monto USD: "); decimal.TryParse(Console.ReadLine(), out decimal m);
                    var qr = _ctrl.GenerarCodigoQRPago(_ctrl.SesionActual!.Cedula, "TicketPremium FIFA 2027", "Recarga / Boleto QR", m <= 0 ? 50 : m, null);
                    Console.WriteLine($"QR Generado: {qr.CodigoQR} | Monto: ${qr.Monto:F2} | Estado: {qr.Estado}");
                }
                else if (sq == "2")
                {
                    Console.Write("Token QR: "); string tok = Console.ReadLine()?.Trim() ?? "";
                    var p = _ctrl.ConfirmarPagoQRIndependiente(tok, _ctrl.SesionActual!.Cedula);
                    Console.WriteLine(p.Exito ? $"[OK] Comprobante {p.NumeroOperacionBanco} | {p.Mensaje}" : $"[ERROR] {p.Mensaje}");
                }
                else
                {
                    foreach (var h in _ctrl.ListarHistorialPagosQR(_ctrl.SesionActual!.Cedula))
                        Console.WriteLine($"{h.Fecha} | {h.CodigoQR} | ${h.Monto:F2} | {h.Estado}");
                }
            }
        }

        private void MenuAdminCrud()
        {
            Console.WriteLine("\n--- ADMINISTRACIÓN CRUD ---");
            Console.WriteLine("1. Países | 2. Estadios | 3. Localidades | 4. Partidos | 5. Clientes");
            string op = Console.ReadLine()?.Trim() ?? "";
            if (op == "1")
            {
                foreach (var p in _ctrl.ListarPaises()) Console.WriteLine($"{p.Codigo} | {p.Nombre} | {p.Continente}");
                Console.Write("¿Crear/Editar (G) o Eliminar (E)? ");
                string a = Console.ReadLine()?.Trim().ToUpperInvariant() ?? "";
                if (a == "G")
                {
                    Console.Write("Código: "); string c = Console.ReadLine()?.Trim() ?? "";
                    Console.Write("Nombre: "); string n = Console.ReadLine()?.Trim() ?? "";
                    Console.Write("Continente: "); string ct = Console.ReadLine()?.Trim() ?? "";
                    Console.WriteLine(_ctrl.GuardarPais(new PaisDto { Codigo = c, Nombre = n, Continente = ct }).Mensaje);
                }
                else if (a == "E")
                {
                    Console.Write("Código: "); Console.WriteLine(_ctrl.EliminarPais(Console.ReadLine()?.Trim() ?? "").Mensaje);
                }
            }
            else if (op == "2")
            {
                foreach (var e in _ctrl.ListarEstadios()) Console.WriteLine($"{e.Codigo} | {e.Nombre} | {e.Ciudad} ({e.PaisCodigo}) Cap:{e.CapacidadTotal}");
            }
            else if (op == "3")
            {
                foreach (var l in _ctrl.ListarLocalidades("").Take(20)) Console.WriteLine($"{l.Codigo} | {l.Descripcion} | ${l.PrecioBase:F2} | {l.EstadioCodigo}");
            }
            else if (op == "4")
            {
                foreach (var p in _ctrl.ListarTodosPartidos().Take(20)) Console.WriteLine($"{p.Codigo} | {p.EquipoLocal} vs {p.EquipoVisitante} | {p.FechaHora} | {p.EstadioCodigo}");
            }
            else if (op == "5")
            {
                foreach (var c in _ctrl.ListarClientes()) Console.WriteLine($"{c.Cedula} | {c.Nombre} {c.Apellido} | {c.FechaNacimiento} | {c.Rol}");
            }
        }
    }
}
