using AcerosApi.Data;
using AcerosApi.Models;
using AcerosApi.Models.Request;
using AcerosApi.Models.Response;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.Json;
using System.Data;
using System.Data.Common;
using System.Net.WebSockets;
using System.Transactions;

namespace AcerosApi.Services
{
    public class VentaService
    {
        private readonly AcerosDbContext _context;
        private readonly DbHelper _db;
        private readonly SucursalService _sucursalService;
        private readonly ClienteService _clienteService;

        public VentaService(AcerosDbContext context, DbHelper db, SucursalService sucursalService, ClienteService clienteService)
        {
            _context = context;
            _db = db;
            _sucursalService = sucursalService;
            _clienteService = clienteService;
        }

        public async Task<(bool isValid, string Mensaje)> ValidarEstadoCarritoAsync(int idCarrito)
        {
            var carrito = await _context.Carrito.AsNoTracking().FirstOrDefaultAsync(x => x.IDCarrito == idCarrito);

            if (carrito == null)
            {
                return (false, "Carrito no encontrado");
            }

            if (carrito.Estado != "ABIERTO")
            {
                return (false, "El carrito ya fue procesado o cerrado");
            }
            return (true, "Carrito verificado correctamente");
        }

        public async Task<ValidarVentaResponse> ValidarVenta(ValidarVentaRequest request)
        {
            try
            {
                // Obtener el carrito
                var carrito = await _context.Carrito.AsNoTracking().FirstOrDefaultAsync(x => x.IDCarrito == request.IdCarrito);
                if (carrito == null)
                {
                    return Error("Carrito no encontrado");
                }
                if (carrito.IDCliente <= 0)
                {
                    return Error("Cliente no válido");
                }
                if (carrito.IDSucursal == 0)
                {
                    return Error("Sucursal no válida");
                }
                //Obtener los productos del carrito
                var detalle = await _context.CarritoDetalle.AsNoTracking().Where(x => x.IDCarrito == request.IdCarrito).ToListAsync();
                if (!detalle.Any())
                {
                    return Error("Carrito vacio");
                }
                //Validar cantidades
                if (detalle.Any(x => x.Cantidad <= 0))
                {
                    return Error("Cantidad invalida");
                }
                //Validar importes
                foreach (var item in detalle)
                {
                    var calculado = decimal.Round(item.Cantidad * item.PrecioUnitario, 2, MidpointRounding.AwayFromZero);
                    if (calculado != decimal.Round(item.Subtotal, 2, MidpointRounding.AwayFromZero))
                    {
                        return Error($"Importe incorrecto en {item.NombreProducto}");
                    }
                }
                //Comprobar existencias
                var resExistencia = await ValidarExistencias(detalle, request.NombreSucursal);
                if (!resExistencia.EsValido)
                {
                    return resExistencia;
                }
                //Validar precios
                var validacionPrecios = await ValidarPrecios(
                    detalle,
                    carrito.IDCliente,
                    carrito.IDSucursal,
                    carrito.FormaEntrega ?? "Recogido",
                    carrito.Total ?? 0,
                    request.DistanciaEnvio,
                    request.DescuentoExtra
                );
                if (!validacionPrecios.EsValido)
                    return validacionPrecios;

                //Validar credito
                var validacionCredito = await ValidarCredito(
                    carrito.IDCliente,
                    carrito.Total ?? 0,
                    carrito.TipoPago ?? "Contado");
                if (!validacionCredito.EsValido)
                {
                    return validacionCredito;
                }
                //Si todo esta correcto:
                return Ok("Validacion correcta");
            }
            catch (Exception ex)
            {
                return Error($"Error: {ex.Message}\n\n{ex.StackTrace}");
            }
        }
        private ValidarVentaResponse Ok(string msg = "") => 
            new ValidarVentaResponse { EsValido = true, Mensaje = msg };

        private ValidarVentaResponse Error(string msg) =>
            new ValidarVentaResponse { EsValido = false, Mensaje = msg };

        private async Task<ValidarVentaResponse> ValidarExistencias(List<CarritoDetalle> detalle, string nombreSucursal)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                foreach (var item in detalle)
                {
                    string columna = $"Existencia{nombreSucursal}";
                    string Query = $@"SELECT [{columna}] FROM PRODUCTOS WHERE PID = @PID";
                    using var cmd = new SqlCommand(Query, conn);
                    cmd.Parameters.AddWithValue("@PID", item.IDProducto);
                    var result = await cmd.ExecuteScalarAsync();
                    decimal existencia = result != DBNull.Value ? Convert.ToDecimal(result) : 0;
                    if (item.Cantidad > existencia)
                    {
                        return Error($"Sin existencia suficiente para {item.NombreProducto}");
                    }
                }
                return Ok();
            }
            catch (Exception ex)
            {
                return Error("Error validando existencias: " + ex.Message);
            }
        }

        private async Task<GenerarVentaResponse> ValidarExistenciasVenta(List<CarritoDetalle> detalle, string nombreSucursal)
        {
            try
            {
                foreach (var item in detalle)
                {
                    string columna = $"Existencia{nombreSucursal}";

                    var sql = $@"
                SELECT CAST([{columna}] AS DECIMAL(18,2)) AS VALUE 
                FROM PRODUCTOS
                WHERE PID = @PID";

                    decimal? existencia = await _context.Database
                        .SqlQueryRaw<decimal?>(
                            sql,
                            new SqlParameter("@PID", item.IDProducto))
                        .FirstOrDefaultAsync();

                    decimal stockActual = existencia ?? 0;

                    if (item.Cantidad > stockActual)
                    {
                        return ErrorGenerarVenta(
                            $"Sin existencia suficiente para {item.NombreProducto}");
                    }
                }

                return OkGenerarVenta();
            }
            catch (Exception ex)
            {
                return ErrorGenerarVenta(
                    "Error validando existencias: " + ex.Message);
            }
        }

        private string ObtenerColumnaExistencia(string nombreSucursal)
        {
            if (string.IsNullOrWhiteSpace(nombreSucursal))
            {
                throw new Exception("Sucursal invalida");
            }
            var limpio = nombreSucursal.Trim().ToUpper().Replace(" ", "");
            return $"Existencia{limpio}";
        }

        private async Task<decimal> ObtenerFactorSucursal(int idSucursal)
        {
            var factor = await _context.Sucursales.Where(s => s.IDSUCURSAL == idSucursal).Select(s => s.FACTORG).FirstOrDefaultAsync();
            return factor ?? 1;
        }

        private async Task<decimal> ObtenerFactorClienteDesc(int IDCliente)
        {
            //Si es publico general
            if (IDCliente == 1)
            {
                return 0;
            }
            decimal totalCompraAnterior = 0;
            DateTime FechaReferencia = DateTime.Now.AddMonths(-1);
            int mes = FechaReferencia.Month;
            int anio = FechaReferencia.Year;
            // Obtener monto del mes anterior
            var compraAnterior = await _context.TotalCompraMesAnterior.FirstOrDefaultAsync(x => x.IDCLIENTE == IDCliente && x.MES == mes && x.ANIO == anio);
            if (compraAnterior != null)
            {
                totalCompraAnterior = compraAnterior.MONTOTOTAL;
            }
            // Obtener descuento correspondiente
            var descuentos = await _context.DescuentoCliente.OrderByDescending(x => x.CantidadInicial).ToListAsync();

            foreach (var desc in descuentos)
            {
                bool aplica = false;
                decimal cantidadInicial = Convert.ToDecimal(desc.CantidadInicial);
                if (desc.CantidadFinal == "+")
                {
                    aplica = totalCompraAnterior >= cantidadInicial;
                }
                else
                {
                    decimal cantidadFinal = Convert.ToDecimal(desc.CantidadFinal);

                    aplica = totalCompraAnterior >= cantidadInicial && totalCompraAnterior < cantidadFinal;
                }
                if (aplica)
                {
                    return Convert.ToDecimal(desc.PorcentajeD);
                }
            }
            return 0;
        }

        private decimal CalcularPrecioFinal(decimal tRecogido, decimal factorG, decimal fcd, string formaEntrega, decimal subtototal, decimal distanciaEnvio, decimal descuentoExtra)
        {
            decimal precio = (tRecogido * factorG) * (1 - fcd);
            if (formaEntrega.Equals("Enviado", StringComparison.OrdinalIgnoreCase))
            {
                decimal FleteFactor = CalcularFleteFactor(subtototal, distanciaEnvio);
                precio *= FleteFactor;
            }
            //Descuento extra
            if (descuentoExtra > 0)
            {
                precio *= (1 - (descuentoExtra / 100));
            }
            //Redondeo
            if (precio < 10)
            {
                return precio;
            }
            return Math.Ceiling(precio);
        }

        private decimal CalcularFleteFactor(decimal subtotal, decimal distancia)
        {
            decimal KMP = 10;
            decimal MSP = 5000;
            decimal FactorDistancia = 1;
            decimal CKM = 1;

            decimal flete = 0;

            if (distancia > KMP)
            {
                if (subtotal <= MSP)
                    flete = ((distancia * FactorDistancia) * 2) * CKM;
                else
                    flete = (((distancia - KMP) * FactorDistancia) * 2) * CKM;
            }
            else if (subtotal <= MSP)
            {
                flete = ((distancia * FactorDistancia) * 2) * CKM;
            }

            if (flete != 0 && subtotal != 0)
            {
                flete = (flete / subtotal) + 1;
            }

            return flete == 0 ? 1 : flete;
        }

        private async Task<ValidarVentaResponse> ValidarPrecios(List<CarritoDetalle> detalle, int idCliente, int idSucursal, string formaEntrega, decimal subtotal, decimal distanciaEnvio, decimal descuentoExtra)
        {
            //Obtener factores
            decimal fcd = await ObtenerFactorClienteDesc(idCliente);
            decimal factorG = await ObtenerFactorSucursal(idSucursal);
            //IDs de los productos del carrito
            var idsProductos = detalle.Select(x => x.IDProducto).Distinct().ToList();
            //Consultar precios base del producto
            var productos = await _context.Productos.Where(p => idsProductos.Contains(p.PID))
                .Select(p => new
                {
                    p.PID,
                    p.TRECOGIDO
                })
                .ToDictionaryAsync(x => x.PID, x => x.TRECOGIDO);

            //Validamos precios
            foreach (var item in detalle)
            {
                if (!productos.ContainsKey(item.IDProducto))
                {
                    return Error($"Producto no encontrado: {item.NombreProducto}");
                }
                decimal tRecogido = productos[item.IDProducto];

                decimal precioMInimo = CalcularPrecioFinal(
                    tRecogido,
                    factorG,
                    fcd,
                    formaEntrega,
                    subtotal,
                    distanciaEnvio,
                    descuentoExtra);

                if (item.PrecioUnitario < precioMInimo)
                {
                    return new ValidarVentaResponse
                    {
                        EsValido = false,
                        RequiereAutorizacion = true,
                        Mensaje = $"El producto {item.NombreProducto} tiene un precio menor al permitido."
                    };
                }
            }
            return Ok("Precios válidos");
        }

        public async Task<ValidarVentaResponse> ValidarCredito(int idCliente, decimal totalVenta, string tipoVenta)
        {
            try
            {
                if (tipoVenta != "Crédito")
                {
                    return new ValidarVentaResponse { EsValido = true, Mensaje = "", RequiereAutorizacion = false };
                }

                var credito = await _context.CreditoCliente.AsNoTracking().FirstOrDefaultAsync(x => x.IDCLIENTE == idCliente);
                if (credito == null)
                {
                    return new ValidarVentaResponse { EsValido = false, Mensaje = "El cliente no tiene un crédito configurado.", RequiereAutorizacion = false };
                }
                //Validar autorizacion
                if (credito.Estatus?.ToUpper() != "AUTORIZADO")
                {
                    return new ValidarVentaResponse { EsValido = false, Mensaje =  "Crédito no autorizado", RequiereAutorizacion = false };
                }

                //Obtener saldo utilizado
                decimal saldoUilizado = await _context.Ventas
                    .Where(v => 
                    v.VenIDCLIENTE == idCliente && 
                    v.VenTipoVenta == "Crédito" &&
                    (v.VENEstatusCredito == "PENDIENTE" || v.VENEstatusCredito == "VENCIDO" || v.VENEstatusCredito == "VENCIDO DEMORADO"))
                    .SumAsync(v => (decimal?)v.VenImportePendiente) ?? 0;

                //Calcular el saldo disponible

                decimal disponible = credito.MontoCredito - saldoUilizado;
                if (disponible <= 0)
                {
                    return new ValidarVentaResponse { EsValido = false, Mensaje = "El cliente no tiene credito disponible."};
                }
                if (totalVenta > disponible)
                {
                    return new ValidarVentaResponse { EsValido = false, Mensaje = $"Credito insuficiente. Disponible: {disponible:C}"};
                }

                return new ValidarVentaResponse {EsValido = true, Mensaje = "Crédito validado correctamente." };
            }
            catch (Exception ex)
            {
                return new ValidarVentaResponse { EsValido = false, Mensaje = "Error validando crédito: " + ex.Message };
            }
        }

        private async Task<int> GenerarFolioAsync(string Sucursal)
        {
            var ultimoFolio = await _context.Ventas
                .Where(v => v.VenSUCURSAL == Sucursal && v.VenFOLIO != null).MaxAsync(v => (int?)v.VenFOLIO);
            int nuevoFolio = (ultimoFolio ?? 1000000) + 1;
            return nuevoFolio;
        }

        public async Task<GenerarVentaResponse> GenerarVentaAsync(GenerarVentaRequest request)
        {
            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            try
            {
                //Consultamos los datos del carrito
                var carrito = await _context.Carrito.FirstOrDefaultAsync(x => x.IDCarrito == request.IdCarrito);

                if (carrito == null)
                {
                    return ErrorGenerarVenta("Carrito no encontrado");
                }
                if (carrito.Estado != "ABIERTO")
                {
                    return ErrorGenerarVenta("El carrito ya fue procesado o cerrado");
                }
                //Obtenemos los productos del carrito
                var productos = await _context.CarritoDetalle.Where(x => x.IDCarrito == carrito.IDCarrito).ToListAsync();
                if (!productos.Any())
                {
                    return ErrorGenerarVenta("El carrito no tiene productos");
                }
                
                //Obtener nombre de la sucursal
                var nombreSucursal = await _sucursalService.ObtenerNombreSucursal(carrito.IDSucursal);
                //Guardamos el nombre del cliente
                string nombreCliente = await _clienteService.ObtenerNombreCliente(carrito.IDCliente);
                //Validamos existencias
                var validacionExistencia = await ValidarExistenciasVenta(productos, nombreSucursal);
                if (!validacionExistencia.EsCorrecto)
                {
                    return ErrorGenerarVenta(validacionExistencia.Mensaje);
                }

                //Calcular total carrito
                carrito.Total = productos.Sum(x => x.Subtotal);
                await _context.SaveChangesAsync();

                //Obtener el nuevo folio
                int folio = await GenerarFolioAsync(nombreSucursal);

                var venta = await CrearVentaAsync(request, carrito, folio, nombreSucursal, nombreCliente);

                await GuardarDetalleVentaAsync(venta, carrito, productos);

                await DescontarInventarioAsync(productos, nombreSucursal, carrito);

                await RegistrarMovimientoInventarioAsync(productos, nombreSucursal, carrito, request, folio);

                await RegistrarKardexClienteAsync(carrito, folio, nombreSucursal, request);

                //SE CAMBIA EL ESTATUS DEL CARRITO A 'CERRADO'
                carrito.Estado = "CERRADO";
                await _context.SaveChangesAsync();
                carrito.FolioVenta = folio;
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return new GenerarVentaResponse()
                {
                    EsCorrecto = true,
                    Folio = folio,
                    Mensaje = "Venta generada correctamente"
                };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ErrorGenerarVenta(ex.Message);
            }
        }

        private GenerarVentaResponse OkGenerarVenta()
        {
            return new GenerarVentaResponse
            {
                EsCorrecto = true
            };
        }

        private GenerarVentaResponse ErrorGenerarVenta(string mensaje)
        {
            return new GenerarVentaResponse
            {
                EsCorrecto = false,
                Mensaje = mensaje
            };
        }

        private async Task<Venta> CrearVentaAsync(GenerarVentaRequest request, Carrito carrito, int folio, string sucursal, string nombreCliente)
        {
            //Crear la venta
            var venta = new Venta
            {
                VenFOLIO = folio,
                VenSUCURSAL = sucursal,
                VenFECHA = DateTime.Now,
                VenCLIENTE = nombreCliente,
                VenIDCLIENTE = carrito.IDCliente,
                VenIMPORTE = carrito.Total,
                VenImportePendiente = carrito.Total,
                VenFormaEntrega = carrito.FormaEntrega,
                VenTipoVenta = carrito.TipoPago,
                VenVENDEDOR = request.NombreEmpleado,
                VenIDEmpleado = request.IdEmpleado,
                VenMetodoPago = "Pendiente",
                VENSTATUS = "Por pagar",
                VenTipoDocumento = "VENTA NORMAL",
                VenSucursalInventario = sucursal,
                Estatus = "p",
                EstatusEntrega = "Pendiente",
                EstatusAutorizacionEntregaSinPago = "Pendiente",
                VenCOMENTARIO = carrito.Observacion,
                DISTANCIAENVIO = request.DistanciaEnvio,
                VenFechaEntrega = request.FechaEntrega,
                VenTipoInventario = carrito.TipoInventario
            };

            _context.Ventas.Add(venta);

            await _context.SaveChangesAsync();

            return venta;
        }

        private async Task GuardarDetalleVentaAsync(Venta venta, Carrito carrito, List<CarritoDetalle> productos)
        {
            foreach (var item in productos)
            {
                var detalle = new VentaNoAplicada
                {
                    Folio = venta.VenFOLIO ?? 0,
                    SUCURSALFOLIO = venta.VenSUCURSAL ?? "",
                    PID = item.IDProducto,
                    CANTIDAD = item.Cantidad,
                    PDESCRIPCION = item.NombreProducto,
                    IMPORTE = item.Subtotal,
                    IDCLIENTE = carrito.IDCliente,
                    Fecha = DateTime.Now,
                    CANTIDADPENDIENTE = item.Cantidad,
                    PRECIOUNITARIO = item.PrecioUnitario,
                    KGPESO = item.KgPeso,
                    CantidadAFacturar = item.Cantidad,
                    ObservacionProducto = "",
                    TipoVenta = item.TipoPrecio,
                    TipoAlmacen = item.TipoAlmacen,
                    TIPOPRODUCTO = carrito.TipoInventario
                };
                await _context.VentasNoAplicadas.AddAsync(detalle);
            }
            await _context.SaveChangesAsync();
        }

        private async Task DescontarInventarioAsync(List<CarritoDetalle> detalle, string nombreSucursal, Carrito carrito)
        {
            string sucursalLimpia = nombreSucursal.Replace(" ", "");
            string columna = $"Existencia{sucursalLimpia}";

            string tabla = carrito.TipoInventario == "PRINCIPAL"
                ? "PRODUCTOS"
                : "PRODUCTOSDAÑADOS";

            foreach (var item in detalle)
            {
                string sql = $@"UPDATE {tabla} SET [{columna}] = ISNULL([{columna}],0) - @Cantidad WHERE PID = @PID";

                int filas = await _context.Database.ExecuteSqlRawAsync(
                    sql,
                    new SqlParameter("@Cantidad", item.Cantidad),
                    new SqlParameter("@PID", item.IDProducto));

                if (filas == 0)
                {
                    throw new Exception(
                        $"No se pudo descontar inventario del producto {item.IDProducto}");
                }
            }
        }

        private async Task RegistrarKardexClienteAsync(Carrito carrito, int folio, string nombreSucursal, GenerarVentaRequest request)
        {
            var connection = (SqlConnection)_context.Database.GetDbConnection();

            var transaction = (SqlTransaction?)_context.Database.CurrentTransaction?.GetDbTransaction();

            using var cmd = new SqlCommand("SP_KardexCliente", connection, transaction);
            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("@NombreMovimiento", $"CARGO POR VENTA GENERADA EN SUCURSAL {nombreSucursal} CON EL FOLIO {folio}");
            cmd.Parameters.AddWithValue("@Movimiento", "CARGO POR VENTA");
            cmd.Parameters.AddWithValue("@IDCliente", carrito.IDCliente);
            cmd.Parameters.AddWithValue("@IDEmpleado", request.IdEmpleado);
            cmd.Parameters.AddWithValue("@Sucursal", nombreSucursal);
            cmd.Parameters.AddWithValue("@SucursalOrigen", nombreSucursal);
            cmd.Parameters.AddWithValue("@FolioReferencia", folio);
            cmd.Parameters.AddWithValue("@Cargo", carrito.Total);
            cmd.Parameters.AddWithValue("@Abono", 0);
            cmd.Parameters.AddWithValue("@TipoDeMovimiento", 1);
            cmd.Parameters.AddWithValue("@FolioTransferencia", 0);
            await cmd.ExecuteNonQueryAsync();
        }

        private async Task RegistrarMovimientoInventarioAsync(List<CarritoDetalle> productos, string nombreSucursal, Carrito carrito, GenerarVentaRequest request, int folio)
        {
            var connection = _context.Database.GetDbConnection();
            var transaction = _context.Database.CurrentTransaction;
            int ultimoId = await _context.MovimientoInventario.MaxAsync(x => (int?)x.IDMovimiento) ?? 0;
            int idMovimiento = ultimoId + 1;
            foreach (var item in productos)
            {
                decimal existenciaGlobal = await ObtenerExistenciaGlobal(item.IDProducto, transaction!.GetDbTransaction());
                string movimiento = carrito.TipoInventario == "PRINCIPAL" ? "SALIDA POR VENTA" : "SALIDA POR VENTA DAÑADA";

                string nombreMovimiento = $"SALIDA POR VENTA GENERADA EN {nombreSucursal}";
                string Query = $@"INSERT INTO MovimientoInventario(IDMovimiento,Cantidad,PID,PDESCRIPCION,TipoMovimiento,NombreMovimiento,UsuarioMovimiento,IDEmpleado,SucursalMovimiento,FechaMovimiento,FolioReferencia,Movimiento,Existencia,INVENTARIO,FechaMovimientoFIJA)
                VALUES(@IDMovimiento,@Cantidad,@PID,@PDESCRIPCION,@TipoMovimiento,@NombreMovimiento,@UsuarioMovimiento,@IDEmpleado,@SucursalMovimiento,@FechaMovimiento,@FolioReferencia,
                @Movimiento,
                (
                    SELECT TOP 1 [Existencia{nombreSucursal}]
                    FROM PRODUCTOS
                    WHERE PID = @PID
                ),
                @INVENTARIO,
                GETDATE()
                )";
                using var cmd = connection.CreateCommand();
                cmd.CommandText = Query;
                cmd.Transaction = transaction?.GetDbTransaction();
                cmd.Parameters.Add(new SqlParameter("@IDMovimiento", idMovimiento));
                cmd.Parameters.Add(new SqlParameter("@Cantidad", item.Cantidad));
                cmd.Parameters.Add(new SqlParameter("@PID", item.IDProducto));
                cmd.Parameters.Add(new SqlParameter("@PDESCRIPCION", item.NombreProducto));
                cmd.Parameters.Add(new SqlParameter("@TipoMovimiento", "Salida"));
                cmd.Parameters.Add(new SqlParameter("@NombreMovimiento", nombreMovimiento));
                cmd.Parameters.Add(new SqlParameter("@UsuarioMovimiento", request.NombreEmpleado));
                cmd.Parameters.Add(new SqlParameter("@IDEmpleado", request.IdEmpleado));
                cmd.Parameters.Add(new SqlParameter("@SucursalMovimiento", nombreSucursal));
                cmd.Parameters.Add(new SqlParameter("@FechaMovimiento", DateTime.Now));
                cmd.Parameters.Add(new SqlParameter("@FolioReferencia", folio));
                cmd.Parameters.Add(new SqlParameter("@Movimiento", movimiento));
                cmd.Parameters.Add(new SqlParameter("@INVENTARIO", 1));
                cmd.Parameters.Add(new SqlParameter("@FechaMovimientoFIJA", DateTime.Now));
                cmd.Parameters.Add(new SqlParameter("@EXISTENCIAGLOBAL", existenciaGlobal));
                await cmd.ExecuteNonQueryAsync();
            }

        }

        private async Task<decimal> ObtenerExistenciaGlobal(int IDProducto, DbTransaction transaction)
        {
            try
            {
                var connection = _context.Database.GetDbConnection();
                //Obtenemos los nombres de las sucursales
                List<string> Sucursales = await _context.Sucursales.Select(x => x.NOMBRE).ToListAsync();
                Console.WriteLine("===== SUCURSALES =====");

                foreach (var s in Sucursales)
                {
                    Console.WriteLine(s);
                }
                if (!Sucursales.Any())
                {
                    Console.WriteLine("NO HAY SUCURSALES");
                    return 0;
                }
                string sumaExistencias = string.Join(" + ", Sucursales.Select(x => $"ISNULL([Existencia{x}],0)"));
                string Query = $@"SELECT ({sumaExistencias}) FROM PRODUCTOS WHERE PID = @PID";
                Console.WriteLine("===== QUERY =====");
                Console.WriteLine(Query);
                using var cmd = connection.CreateCommand();
                cmd.CommandText = Query;
                cmd.Transaction = transaction;
                cmd.Parameters.Add(new SqlParameter("@PID", IDProducto));
                var resultado = await cmd.ExecuteScalarAsync();
                Console.WriteLine("===== RESULTADO =====");
                Console.WriteLine(resultado == null ? "NULL" : resultado.ToString());
                return resultado != DBNull.Value && resultado != null ? Convert.ToDecimal(resultado) : 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("===== ERROR EXISTENCIA GLOBAL =====");
                Console.WriteLine(ex.Message);

                return 0;
            }
            
        }
    }
}
