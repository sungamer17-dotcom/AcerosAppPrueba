using AcerosApi.Data;
using AcerosApi.Models;
using AcerosApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace AcerosApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CarritoController : Controller
    {
        private readonly DbHelper _db;
        private readonly VentaService _ventaService;

        public CarritoController(DbHelper db, VentaService ventaService)
        {
            _db = db;
            _ventaService = ventaService;
        }
        [HttpPost("crear")]
        public async Task<IActionResult> CrearCarrito([FromBody] CrearCarritoDto dto)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                int idCarrito;

                //Buscar si ya existe carrito abierto
                var buscarCmd = new SqlCommand(@"SELECT TOP 1 IDCarrito FROM Carrito WHERE IDEmpleado = @IDEmpleado AND IDSucursal = @IDSucursal AND Estado = 'ABIERTO' ORDER BY FechaCreacion DESC", conn);

                buscarCmd.Parameters.AddWithValue("@IDEmpleado", dto.IdEmpleado);
                buscarCmd.Parameters.AddWithValue("@IDSucursal", dto.IdSucursal);
                var result = await buscarCmd.ExecuteScalarAsync();

                if (result != null)
                {
                    idCarrito = Convert.ToInt32(result);
                }
                else
                {
                    //Crear carrito nuevo
                    var crearCmd = new SqlCommand(@"
            INSERT INTO Carrito
            (
                IDEmpleado,
                IDCliente,
                IDSucursal,
                Estado,
                FechaCreacion,
                Total,
                TipoDocumento,
                FormaDeEntrega,
                TipoPago
            )
            VALUES
            (
                @IdEmpleado,
                @IdCliente,
                @IdSucursal,
                'ABIERTO',
                GETDATE(),
                0,
                'VENTA',
                'Recogido',
                'Contado'
            );

            SELECT SCOPE_IDENTITY();
            ", conn);

                    crearCmd.Parameters.AddWithValue("@IdEmpleado", dto.IdEmpleado);
                    crearCmd.Parameters.AddWithValue("@IdCliente", dto.IdCliente);
                    crearCmd.Parameters.AddWithValue("@IdSucursal", dto.IdSucursal);

                    idCarrito = Convert.ToInt32(await crearCmd.ExecuteScalarAsync());
                }

                return Ok(idCarrito);
            }
            catch (Exception ex)
            {
                //Console.WriteLine(ex);
                Console.WriteLine(ex.ToString());
                return StatusCode(500, "Error al crear carrito");
            }
        }

        [HttpGet("conteo/{idEmpleado}/{idSucursal}")]
        public async Task<IActionResult> ObtenerConteoCarrito(int idEmpleado, int idSucursal)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                using var consulta = new SqlCommand(@"
            SELECT C.IDCarrito, 
            (SELECT COUNT(*) FROM CarritoDetalle CD WHERE CD.IDCarrito = C.IDCarrito) as TotalItems,
            C.IDCLiente, R.Rnombre, C.FormaDeEntrega
            FROM Carrito C INNER JOIN RClientes R ON C.IDCliente = R.Id WHERE C.IDEmpleado = @IDEmpleado AND C.IDSucursal = @IDSucursal AND C.Estado = 'ABIERTO'", conn);
                consulta.Parameters.AddWithValue("@IDEmpleado", idEmpleado);
                consulta.Parameters.AddWithValue("@IDSucursal", idSucursal);
                using var reader = await consulta.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    return Ok(new
                    {
                        idCarrito = Convert.ToInt32(reader["IDCarrito"]),
                        conteo = Convert.ToInt32(reader["TotalItems"]),
                        idCliente = Convert.ToInt32(reader["IDCLiente"]),
                        nombreCliente = reader["Rnombre"].ToString(),
                        formaEntrega = reader["FormaDeEntrega"]
                    });
                }
                // Si no hay carrito abierto, devolvemos ceros.
                return Ok(new
                {
                    idCarrito = 0,
                    conteo = 0,
                    idCliente = 1,
                    nombreCliente = "PUBLICO GENERAL",
                    formaEntrega = "RECOGIDO"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [HttpPost("agregar-producto")]
        public async Task<IActionResult> AgregarProducto([FromBody] AgregarProductoDto dto)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();
                using var transaction = conn.BeginTransaction();

                string nombreSucursal = "";
                string sqlSucursal = "SELECT NOMBRE FROM Sucursales WHERE IDSUCURSAL = @IDSUCURSAL";
                using (var cmdSucursal = new SqlCommand(sqlSucursal, conn, transaction))
                {
                    cmdSucursal.Parameters.AddWithValue("@IDSUCURSAL", dto.IdSucursal);
                    var nombreResultado = await cmdSucursal.ExecuteScalarAsync();

                    if (nombreResultado == null || nombreResultado == DBNull.Value)
                    {
                        transaction.Rollback();
                        return BadRequest(new { message = "La sucursal especificada no existe en el sistema." });
                    }
                    nombreSucursal = nombreResultado.ToString();
                }
                string sucursalLimpia = nombreSucursal.Trim();
                string columnaExistencia = $"Existencia{sucursalLimpia}";

                int idCarrito;

                //Buscar carrito abierto
                var buscarCmd = new SqlCommand(@"
        SELECT TOP 1 IDCarrito
        FROM Carrito
        WHERE IDEmpleado = @IDEmpleado
        AND IDSucursal = @IDSucursal
        AND Estado = 'ABIERTO'", conn, transaction);

                buscarCmd.Parameters.AddWithValue("@IDEmpleado", dto.IdEmpleado);
                buscarCmd.Parameters.AddWithValue("@IDSucursal", dto.IdSucursal);
                var result = await buscarCmd.ExecuteScalarAsync();

                if (result != null)
                {
                    idCarrito = Convert.ToInt32(result);
                }
                else
                {
                    //Se crea un carrito
                    var crearCmd = new SqlCommand(@"INSERT INTO Carrito (IDEmpleado,IDCliente,IDSucursal,Estado,FechaCreacion,Total,TipoDocumento,FormaDeEntrega,TipoPago)
            VALUES
            (@IdEmpleado,1,@IdSucursal,'ABIERTO',GETDATE(),0,'VENTA','Recogido','Contado');
            SELECT SCOPE_IDENTITY();
            ", conn, transaction);

                    crearCmd.Parameters.AddWithValue("@IdEmpleado", dto.IdEmpleado);
                    crearCmd.Parameters.AddWithValue("@IdSucursal", dto.IdSucursal);

                    idCarrito = Convert.ToInt32(await crearCmd.ExecuteScalarAsync());
                }

                // Revisar si el producto ya existe en el carrito
                int idDetalle = 0;
                int cantidadActual = 0;
                bool existe = false;

                var existeCmd = new SqlCommand(@"
        SELECT IDDetalle, Cantidad
        FROM CarritoDetalle
        WHERE IDCarrito = @IDCarrito
        AND IDProducto = @IDProducto", conn, transaction);

                existeCmd.Parameters.AddWithValue("@IDCarrito", idCarrito);
                existeCmd.Parameters.AddWithValue("@IDProducto", dto.IdProducto);

                using (var reader = await existeCmd.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        idDetalle = Convert.ToInt32(reader["IDDetalle"]);
                        cantidadActual = Convert.ToInt32(reader["Cantidad"]);
                        existe = true;
                    }
                }
                // Validamos la existencia
                decimal kgpeso = 0;
                string tipoAlmacen = "1";
                decimal existenciaDisponible = 0;

                string queryProducto = $"SELECT KGPESO, TipoAlmacen, [{columnaExistencia}] AS Existencia FROM PRODUCTOS WHERE PID = @PID";
                var productocmd = new SqlCommand(queryProducto, conn, transaction);
                productocmd.Parameters.AddWithValue("@PID", dto.IdProducto);
                try
                {
                    using (var reader = await productocmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            kgpeso = reader["KGPESO"] != DBNull.Value ? Convert.ToDecimal(reader["KGPESO"]) : 0;
                            tipoAlmacen = reader["TipoAlmacen"]?.ToString() ?? "1";
                            existenciaDisponible = reader["Existencia"] != DBNull.Value ? Convert.ToInt32(reader["Existencia"]) : 0;
                        }
                        else
                        {
                            transaction.Rollback();
                            return BadRequest(new { message = "El producto no existe en el catálogo." });
                        }
                    }
                }
                catch (SqlException)
                {
                    transaction.Rollback();
                    return BadRequest(new { message = $"Error de configuración: La columna '{columnaExistencia}' no existe en la tabla PRODUCTOS." });
                }
                //Comprobamos el stock disponible con la nueva cantidad requerida
                int cantidadTotalRequerida = cantidadActual + dto.Cantidad;
                if (cantidadTotalRequerida > existenciaDisponible)
                {
                    transaction.Rollback();
                    return BadRequest(new
                    {
                        message = $"Inventario insuficiente en sucursal '{nombreSucursal}'. Stock: {existenciaDisponible} pzas. " +
                                  $"Ya tienes {cantidadActual} en el carrito e intentas añadir {dto.Cantidad} más."
                    });
                }

                if (existe)
                {
                    int NuevaCantidad = cantidadActual + dto.Cantidad;
                    decimal NuevoSubtotal = NuevaCantidad * dto.Precio;
                    //Actualizar cantidad
                    var updateCmd = new SqlCommand(@"UPDATE CarritoDetalle SET Cantidad = @Cantidad, Subtotal = @Subtotal WHERE IDDetalle = @IDDetalle", conn, transaction);

                    updateCmd.Parameters.AddWithValue("@Cantidad", NuevaCantidad);
                    updateCmd.Parameters.AddWithValue("@Subtotal", NuevoSubtotal);
                    updateCmd.Parameters.AddWithValue("@IDDetalle", idDetalle);

                    await updateCmd.ExecuteNonQueryAsync();
                }
                else
                {
                    //Insertar producto nuevo
                    var insertCmd = new SqlCommand(@"
            INSERT INTO CarritoDetalle
            (
                IDCarrito,
                IDProducto,
                NombreProducto,
                Cantidad,
                PrecioUnitario,
                PrecioOriginal,
                Subtotal,
                KgPeso,
                TipoPrecio,
                TipoAlmacen
            )
            VALUES
            (
                @IDCarrito,
                @IDProducto,
                @NombreProducto,
                @Cantidad,
                @PrecioUnitario,
                @PrecioOriginal,
                @Subtotal,
                @KgPeso,
                @TipoPrecio,
                @TipoAlmacen
            )", conn, transaction);

                    insertCmd.Parameters.AddWithValue("@IDCarrito", idCarrito);
                    insertCmd.Parameters.AddWithValue("@IDProducto", dto.IdProducto);
                    insertCmd.Parameters.AddWithValue("@NombreProducto", dto.NombreProducto);
                    insertCmd.Parameters.AddWithValue("@Cantidad", dto.Cantidad);
                    insertCmd.Parameters.AddWithValue("@PrecioUnitario", dto.Precio);
                    insertCmd.Parameters.AddWithValue("@PrecioOriginal", dto.Precio);
                    insertCmd.Parameters.AddWithValue("@Subtotal", dto.Cantidad * dto.Precio);
                    insertCmd.Parameters.AddWithValue("@KgPeso", kgpeso);
                    insertCmd.Parameters.AddWithValue("@TipoPrecio", "NORMAL");
                    insertCmd.Parameters.AddWithValue("@TipoAlmacen", tipoAlmacen);
                    await insertCmd.ExecuteNonQueryAsync();
                }
                transaction.Commit();
                return Ok(new { message = "Producto agregado." });
            }
            catch (Exception ex)
            {
                // PEGA EL CÓDIGO AQUÍ:
                Console.WriteLine("================ ERROR CRÍTICO ================");
                Console.WriteLine($"MENSAJE: {ex.Message}");
                Console.WriteLine($"STACK: {ex.StackTrace}");
                if (ex.InnerException != null)
                    Console.WriteLine($"INNER: {ex.InnerException.Message}");
                Console.WriteLine("===============================================");

                return StatusCode(500, ex.Message);
            }
        }

        [HttpGet("detalle/{idCarrito}")]
        public async Task<IActionResult> GetCarritoDetalle(int idCarrito)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();
                string sql = @"SELECT cd.IDDetalle, cd.IDCarrito, cd.Cantidad, cd.PrecioUnitario, (cd.Cantidad * cd.PrecioUnitario) AS Subtotal, 
                p.PID,
                p.PDESCRIPCION AS ProductoNombre,
                p.Imagen AS ProductoImagen,
                c.IDSucursal,
                c.IDCliente,
                r.Rnombre AS ClienteNombre,
                c.TipoPago,
                c.FormaDeEntrega,
                c.TipoInventario,
                c.FechaEnvio
                FROM CarritoDetalle cd
                INNER JOIN PRODUCTOS p ON cd.IDProducto = p.PID
                INNER JOIN Carrito c ON cd.IDCarrito = c.IDCarrito
                LEFT JOIN RClientes r ON c.IDCliente = r.Id
                WHERE c.IDCarrito = @IDCarrito  
                  AND c.Estado = 'ABIERTO'";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@IDCarrito", idCarrito);

                var listaProductos = new List<object>();
                string Cliente = "";
                string TipoPago = "";
                string TipoEntrega = "";
                string TipoInventario = "";
                decimal TotalCarrito = 0;

                DateTime? FechaEnvio = null;

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    // Datos del Encabezado del carrito lo tomamos de la primera fila
                    Cliente = reader["ClienteNombre"] != DBNull.Value ? reader["ClienteNombre"].ToString() : "PUBLICO GENERAL";
                    TipoPago = reader["TipoPago"] != DBNull.Value ? reader["TipoPago"].ToString() : "";
                    TipoEntrega = reader["FormaDeEntrega"] != DBNull.Value ? reader["FormaDeEntrega"].ToString() : "";
                    TipoInventario = reader["TipoInventario"] != DBNull.Value ? reader["TipoInventario"].ToString() : "";
                    if (reader["FechaEnvio"] != DBNull.Value)
                    {
                        FechaEnvio = Convert.ToDateTime(reader["FechaEnvio"]);
                    }
                    else
                    {
                        FechaEnvio = DateTime.Now; // Valor por defecto si es nulo.
                    }
                    var subtotal = Convert.ToDecimal(reader["Subtotal"]);
                    TotalCarrito += subtotal;
                    // Agregamos los productos a la lista
                    listaProductos.Add(new
                    {
                        IdDetalle = reader["IDDetalle"],
                        Cantidad = reader["Cantidad"],
                        Precio = reader["PrecioUnitario"],
                        Total = subtotal,
                        Producto = new
                        {
                            Id = reader["PID"],
                            Descripcion = reader["ProductoNombre"],
                            Imagen = reader["ProductoImagen"]
                        }
                    });
                }
                if (listaProductos.Count == 0)
                {
                    return Ok(new
                    {
                        existe = false
                    });
                }
                return Ok(new
                {
                    existe = true,
                    nombreCliente = Cliente,
                    tipoPago = TipoPago,
                    formaEntrega = TipoEntrega,
                    tipoInventario = TipoInventario,
                    totalCarrito = TotalCarrito,

                    productos = listaProductos
                });
            }
            catch (Exception ex)
            {
                // Esto te dirá exactamente qué columna o tabla falta
                return StatusCode(500, $"Error: {ex.Message} | Stack: {ex.StackTrace}");
            }
        }

        public class ActualizarCarritoRequest
        {
            public int IDCarrito { get; set; }
            public int IDCliente { get; set; }
            public int IDSucursal { get; set; }
            public string? FormaEntrega { get; set; }
            public string? TipoPago { get; set; }
            public string? TipoInventario { get; set; }
            public DateTime? FechaEnvio { get; set; }
        }

        [HttpPut("actualizar")]
        public async Task<IActionResult> ActualizarCarrito([FromBody] ActualizarCarritoRequest request)
        {
            var (isValid, message) = await _ventaService.ValidarEstadoCarritoAsync(request.IDCarrito);
            if (!isValid)
            {
                return BadRequest(new { message = message });
            }
            using var conn = _db.GetConnection();
            await conn.OpenAsync();
            using var transaction = conn.BeginTransaction(); // Utilizamos transaccion
            try
            {
                //Actualizamos los datos del carrito(Cliente, Forma de Entrega y Tipo De Pago)
                string QueryActualizar = @"UPDATE Carrito SET IDCliente = @IDCliente, FormaDeEntrega = ISNULL(@FormaEntrega, FormaDeEntrega), TipoPago = ISNULL(@TipoPago, TipoPago), TipoInventario = ISNULL(@TipoInventario, TipoInventario), FechaEnvio = ISNULL(@FechaEnvio, FechaEnvio) WHERE IDCarrito = @IDCarrito";
                using var cmdActualizar = new SqlCommand(QueryActualizar, conn, transaction);
                cmdActualizar.Parameters.AddWithValue("@IDCliente", request.IDCliente);
                cmdActualizar.Parameters.AddWithValue("@FormaEntrega", (object?)request.FormaEntrega ?? DBNull.Value);
                cmdActualizar.Parameters.AddWithValue("@TipoPago", (object?)request.TipoPago ?? DBNull.Value);
                cmdActualizar.Parameters.AddWithValue("@TipoInventario", (object?)request.TipoInventario ?? DBNull.Value);
                cmdActualizar.Parameters.AddWithValue("@FechaEnvio", (object)request.FechaEnvio ?? DBNull.Value);
                cmdActualizar.Parameters.AddWithValue("@IDCarrito", request.IDCarrito);
                await cmdActualizar.ExecuteNonQueryAsync();

                //Obtenemos el factor de descuento del cliente
                decimal FCD = await ObtenerFactorClienteDesc(request.IDCliente, conn, transaction);
                //Obtenemos el factor ganancia de la sucursal
                decimal FactorG = await ObtenerFactorG(request.IDSucursal, conn, transaction);

                var detalles = new List<(int idRenglon, decimal TRecogido, int cantidad)>();
                string SqlDetalles = "SELECT CD.IDDetalle, CD.IDProducto, CD.Cantidad, P.TRECOGIDO FROM CarritoDetalle CD INNER JOIN PRODUCTOS P ON CD.IDProducto = P.PID WHERE CD.IDCarrito = @IDCarrito";
                using (var cmdDetalles = new SqlCommand(SqlDetalles, conn, transaction))
                {
                    cmdDetalles.Parameters.AddWithValue("@IDCarrito", request.IDCarrito);
                    using (var reader = await cmdDetalles.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            detalles.Add((
                                Convert.ToInt32(reader["IDDetalle"]),
                                Convert.ToDecimal(reader["TRECOGIDO"]),
                                Convert.ToInt32(reader["Cantidad"])
                                ));
                        }
                    }
                }

                foreach (var item in detalles)
                {
                    decimal nuevoPrecioUnitario = CalcularPrecioFinal(item.TRecogido, FactorG, FCD);
                    decimal nuevoTotalRenglon = nuevoPrecioUnitario * item.cantidad;

                    string QueryUpdate = "UPDATE CarritoDetalle SET PrecioUnitario = @Precio, Subtotal = @Subtotal WHERE IDDetalle = @ID";
                    using var cmdActualizarProductos = new SqlCommand(QueryUpdate, conn, transaction);
                    cmdActualizarProductos.Parameters.AddWithValue("@Precio", nuevoPrecioUnitario);
                    cmdActualizarProductos.Parameters.AddWithValue("@Subtotal", nuevoTotalRenglon);
                    cmdActualizarProductos.Parameters.AddWithValue("@ID", item.idRenglon);
                    await cmdActualizarProductos.ExecuteNonQueryAsync();
                }

                transaction.Commit(); // Confirmamos los cambios
                return Ok(new { message = "Carrito y precios actualizados correctamente." });
            }
            catch (Exception ex)
            {
                transaction.Rollback(); // Si algo falla, no se cambia nada
                return StatusCode(500, new { message = $"Error en BD: {ex.Message} -> {ex.InnerException?.Message}" });
            }
        }

        private decimal CalcularPrecioFinal(decimal tRecogido, decimal factorG, decimal fcd)
        {
            decimal precioBruto = (tRecogido * factorG) * (1 - fcd);

            if (precioBruto < 10)
                return precioBruto;

            return Math.Ceiling(precioBruto);
        }

        private async Task<decimal> ObtenerFactorG(int idSucursal, SqlConnection conn, SqlTransaction transaction = null)
        {
            string Query = "SELECT ISNULL(FACTORG, 0) FROM SUCURSALES WHERE IDSUCURSAL = @IDSucursal";
            using var cmd = new SqlCommand(Query, conn, transaction);
            cmd.Parameters.AddWithValue("@IDSucursal", idSucursal);
            var result = await cmd.ExecuteScalarAsync();

            return result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 1.0m;
        }

        private async Task<decimal> ObtenerFactorClienteDesc(int idCliente, SqlConnection conn, SqlTransaction transaction)
        {
            if (idCliente == 1)
            {
                return 0;
            }
            decimal FCD = 0;
            decimal TotalCompraAnterior = 0;
            DateTime fechaReferencia = DateTime.Now.AddMonths(-1);
            int mesAnterior = fechaReferencia.Month;
            int yearReferencia = fechaReferencia.Year;
            try
            {
                // 1. Obtener monto del mes anterior
                string sqlMonto = "SELECT ISNULL(MONTOTOTAL, 0) FROM TOTALDECOMPRAMESESANTERIORES WHERE IDCLIENTE = @id AND MES = @mes AND AÑO = @anio";
                using var cmd1 = new SqlCommand(sqlMonto, conn, transaction);
                cmd1.Parameters.AddWithValue("@id", idCliente);
                cmd1.Parameters.AddWithValue("@mes", mesAnterior);
                cmd1.Parameters.AddWithValue("@anio", yearReferencia);
                var montoResultado = await cmd1.ExecuteScalarAsync();
                TotalCompraAnterior = montoResultado != DBNull.Value ? Convert.ToDecimal(montoResultado) : 0;
                // 2. Obtener el porcentaje de la tabla de escalas
                string sqlDesc = "SELECT TOP 1 PORCENTAJED FROM DESCUENTOCLIENTE WHERE @total >= CantidadInicial AND (@total < CantidadFinal OR CantidadFinal = '+') ORDER BY CantidadInicial DESC";
                using var cmd2 = new SqlCommand(sqlDesc, conn, transaction);
                cmd2.Parameters.AddWithValue("@total", TotalCompraAnterior);
                var descResultado = await cmd2.ExecuteScalarAsync();
                FCD = descResultado != null && descResultado != DBNull.Value ? Convert.ToDecimal(descResultado) : 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ObtenerFactorClienteDesc {ex.Message}");
                return 0;
            }

            return FCD;
        }

        [HttpDelete("eliminar-producto/{idDetalle}")]
        public async Task<IActionResult> EliminarProducto(int idDetalle)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                var ObtenerIDCarrito = new SqlCommand("SELECT IDCarrito FROM CarritoDetalle WHERE IDDetalle = @IDDetalle", conn);
                ObtenerIDCarrito.Parameters.AddWithValue("@IDDetalle", idDetalle);
                var idCarritoObj = await ObtenerIDCarrito.ExecuteScalarAsync();
                if (idCarritoObj == null) return NotFound("Producto no encontrado");
                int IDCarrito = Convert.ToInt32(idCarritoObj);

                var BorrarProducto = new SqlCommand("DELETE FROM CarritoDetalle WHERE IDDetalle = @IDDetalle", conn);
                BorrarProducto.Parameters.AddWithValue("@IDDetalle", idDetalle);
                await BorrarProducto.ExecuteNonQueryAsync();

                //Verificar si quedan productos en el carrito
                var ConsultarProductos = new SqlCommand("SELECT COUNT(*) FROM CarritoDetalle WHERE IDCarrito = @IDCarrito", conn);
                ConsultarProductos.Parameters.AddWithValue("@IDCarrito", IDCarrito);
                int restantes = (int)await ConsultarProductos.ExecuteScalarAsync();
                // Si no quedan productos, se borra el carrito
                if (restantes == 0)
                {
                    var BorrarCarrito = new SqlCommand("DELETE FROM Carrito WHERE IDCarrito = @IDCarrito", conn);
                    BorrarCarrito.Parameters.AddWithValue("@IDCarrito", IDCarrito);
                    await BorrarCarrito.ExecuteNonQueryAsync();
                    return Ok("Producto eliminado y carrito eliminado por estar vacío.");
                }
                return Ok("Producto eliminado.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return StatusCode(500, "Error al eliminar producto");
            }
        }

        [HttpDelete("vaciar/{idCarrito}")]
        public async Task<IActionResult> VaciarCarrito(int idCarrito)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();
                using var transaction = conn.BeginTransaction();
                try
                {
                    var BorrarDetalle = new SqlCommand("DELETE FROM CarritoDetalle WHERE IDCarrito = @IDCarrito", conn, transaction);
                    BorrarDetalle.Parameters.AddWithValue("@IDCarrito", idCarrito);
                    await BorrarDetalle.ExecuteNonQueryAsync();

                    var BorrarCarrito = new SqlCommand("DELETE FROM Carrito WHERE IDCarrito = @IDCarrito", conn, transaction);
                    BorrarCarrito.Parameters.AddWithValue("@IDCarrito", idCarrito);
                    int filasAfectadas = await BorrarCarrito.ExecuteNonQueryAsync();

                    if (filasAfectadas == 0)
                    {
                        await transaction.RollbackAsync();
                        return NotFound("No se encontró el carrito especificado.");
                    }

                    await transaction.CommitAsync();
                    return Ok("Carrito eliminado correctamente.");
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    throw ex;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return StatusCode(500, "Error interno al vaciar el carrito.");
            }
        }

        [HttpGet("validar-credito")]
        public async Task<IActionResult> ValidarCreditoCliente([FromQuery] int idCliente, [FromQuery] decimal totalCarrito, string tipoVenta)
        {
            try
            {
                var resultado = await _ventaService.ValidarCredito(idCliente, totalCarrito, tipoVenta);
                if (!resultado.EsValido)
                {
                    return BadRequest(new { message = resultado.Mensaje });
                }
                return Ok(new { message = resultado.Mensaje });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al validar crédito: {ex.Message}");
            }
        }

        [HttpGet("encabezado/{idCarrito}")]
        public async Task<IActionResult> GetEncabezadoCarrito(int idCarrito)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                string sql = @"
        SELECT
            c.IDCarrito,
            c.IDCliente,
            ISNULL(r.RNombre, 'PUBLICO GENERAL') AS ClienteNombre,
            ISNULL(c.TipoPago, '') AS TipoPago,
            ISNULL(c.FormaDeEntrega, '') AS FormaDeEntrega,
            ISNULL(c.TipoInventario, '') AS TipoInventario,
            c.FechaEnvio
        FROM Carrito c
        LEFT JOIN RClientes r ON c.IDCliente = r.Id
        WHERE c.IDCarrito = @IDCarrito
          AND c.Estado = 'ABIERTO'";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@IDCarrito", idCarrito);

                using var reader = await cmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    return Ok(new
                    {
                        existe = false
                    });
                }

                return Ok(new
                {
                    existe = true,
                    idCliente = Convert.ToInt32(reader["IDCliente"]),
                    nombreCliente = reader["ClienteNombre"].ToString(),
                    tipoPago = reader["TipoPago"].ToString(),
                    formaEntrega = reader["FormaDeEntrega"].ToString(),
                    tipoInventario = reader["TipoInventario"].ToString(),
                    fechaEnvio = reader["FechaEnvio"] != DBNull.Value
                        ? Convert.ToDateTime(reader["FechaEnvio"])
                        : (DateTime?)null
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }
    }
}
