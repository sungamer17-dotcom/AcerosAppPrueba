using AcerosApi.Data;
using AcerosApi.Dtos;
using AcerosApi.Helper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AcerosApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductosController : Controller
    {
        private readonly DbHelper _db;

        public ProductosController(DbHelper db)
        {
            _db = db;
        }
        // ===== PRODUCTOS =====
        [HttpGet("busqueda")]
        public async Task<IActionResult> BuscarProductosLigero([FromQuery] string nombre)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                var productos = new List<object>();

                using var cmd = new SqlCommand(@"SELECT TOP 20 PID, PDESCRIPCION FROM PRODUCTOS WHERE PDESCRIPCION LIKE '%' + @NOMBRE + '%' ORDER BY PDESCRIPCION", conn);

                cmd.Parameters.Add("@NOMBRE", SqlDbType.NVarChar).Value = nombre;

                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    productos.Add(new
                    {
                        Id = Convert.ToInt32(reader["PID"]),
                        Descripcion = reader["PDESCRIPCION"].ToString()
                    });
                }

                return Ok(productos);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return StatusCode(500);
            }
        }
        [HttpGet]
        public async Task<IActionResult> BuscarProductos([FromQuery] string nombreProducto, [FromQuery] int idSucursal, [FromQuery] string nombreSucursal, [FromQuery] int idCliente)
        {
            try
            {
                int contador = 0;
                decimal FCD = await ObtenerFactorClienteDesc(idCliente);
                using var conn = _db.GetConnection();
                await conn.OpenAsync();
                var productos = new List<ProductoDto>();
                using var cmd = new SqlCommand($@"SELECT P.PID, P.PDESCRIPCION, P.TRECOGIDO, S.FACTORG, P.Existencia" + nombreSucursal + " AS EXISTENCIA, P.Imagen FROM PRODUCTOS P INNER JOIN SUCURSALES S ON S.IDSUCURSAL = @IDSUCURSAL WHERE P.PDESCRIPCION LIKE '%' +@NOMBREPRODUCTO+ '%'", conn);
                cmd.Parameters.Add("@NOMBREPRODUCTO", SqlDbType.NVarChar).Value = nombreProducto;
                cmd.Parameters.Add("@IDSUCURSAL", SqlDbType.Int).Value = idSucursal;
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    string imagenBase64 = null;

                    if (!reader.IsDBNull(reader.GetOrdinal("Imagen")))
                    {
                        try
                        {
                            byte[] bytes = (byte[])reader["Imagen"];
                            imagenBase64 = ImageHelper.CrearMiniaturaBase64(bytes);
                        }
                        catch
                        {
                            imagenBase64 = null;
                        }
                    }
                    // Se capturan los valores y calculamos el precio final(RECOGIDO)
                    decimal TRECOGIDO = Convert.ToDecimal(reader["TRECOGIDO"]);
                    decimal FACTORG = Convert.ToDecimal(reader["FACTORG"]);
                    decimal PrecioBruto = (TRECOGIDO * FACTORG) * (1 - FCD);
                    decimal PrecioRedondeado;
                    if (PrecioBruto < 10)
                    {
                        PrecioRedondeado = PrecioBruto; // Si es menor a 10 se queda con el precio final(con o sin decimales)
                    }
                    else
                    {
                        PrecioRedondeado = Math.Ceiling(PrecioBruto);
                    }
                    productos.Add(new ProductoDto
                    {
                        Id = Convert.ToInt32(reader["PID"]),
                        Descripcion = reader["PDESCRIPCION"].ToString(),
                        Precio = PrecioRedondeado,
                        Existencia = Convert.ToInt32(reader["EXISTENCIA"]),
                        Imagen = imagenBase64

                    });
                    contador++;
                }
                return Ok(productos);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en BuscarProductos: {ex}");
                return StatusCode(500, "Error al buscar productos");
            }
        }

        [HttpGet("populares")]
        public async Task<IActionResult> ObtenerProductosPopulares([FromQuery] int idSucursal, [FromQuery] string nombreSucursal, [FromQuery] int idCliente)
        {
            try
            {
                decimal FCD = await ObtenerFactorClienteDesc(idCliente);
                using var conn = _db.GetConnection();
                await conn.OpenAsync();
                var productos = new List<ProductoDto>();
                string Query = $@"
                SELECT TOP 20 
                P.PID, P.PDESCRIPCION, P.TRECOGIDO, S.FACTORG, P.Existencia{nombreSucursal} AS EXISTENCIA, 
                MAX(CAST(P.Imagen AS VARBINARY(MAX))) AS Imagen, SUM(V.CANTIDAD) as TotalVendido FROM VENTASNOAPLICADAS V INNER JOIN PRODUCTOS P 
                ON V.PID = P.PID INNER JOIN SUCURSALES S ON S.IDSUCURSAL = @IDSUCURSAL WHERE V.FECHAENTREGA IS NOT NULL AND V.Fecha >= DATEADD(day, -30, GETDATE()) 
                GROUP BY P.PID, P.PDESCRIPCION, P.TRECOGIDO, S.FACTORG, P.Existencia{nombreSucursal} ORDER BY TotalVendido DESC";
                using var cmd = new SqlCommand(Query, conn);
                cmd.Parameters.Add("@IDSUCURSAL", SqlDbType.Int).Value = idSucursal;

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    string imagenBase64 = null;
                    if (!reader.IsDBNull(reader.GetOrdinal("Imagen")))
                    {
                        try
                        {
                            byte[] bytes = (byte[])reader["Imagen"];
                            imagenBase64 = ImageHelper.CrearMiniaturaBase64(bytes);
                        }
                        catch 
                        {
                            imagenBase64 = null;
                        }
                    }
                    // Se capturan los valores y calculamos el precio final(RECOGIDO)
                    decimal TRECOGIDO = Convert.ToDecimal(reader["TRECOGIDO"]);
                    decimal FACTORG = Convert.ToDecimal(reader["FACTORG"]);
                    decimal PrecioBruto = (TRECOGIDO * FACTORG) * (1 - FCD);
                    decimal PrecioRedondeado;
                    if (PrecioBruto < 10)
                    {
                        PrecioRedondeado = PrecioBruto; // Si es menor a 10 se queda con el precio final(con o sin decimales)
                    }
                    else
                    {
                        PrecioRedondeado = Math.Ceiling(PrecioBruto);
                    }
                    productos.Add(new ProductoDto
                    {
                        Id = Convert.ToInt32(reader["PID"]),
                        Descripcion = reader["PDESCRIPCION"].ToString(),
                        Precio = PrecioRedondeado,
                        Existencia = Convert.ToInt32(reader["EXISTENCIA"]),
                        Imagen = imagenBase64
                    });
                }
                return Ok(productos);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en BuscarProductos: {ex}");
                return StatusCode(500, "Error al obtener productos");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> ObtenerProductoPorID(int id, [FromQuery] int idSucursal, [FromQuery] string nombreSucursal, [FromQuery] int idCliente)
        {
            try
            {
                decimal FCD = await ObtenerFactorClienteDesc(idCliente);
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                ProductoDto producto = null;

                // Usamos P.PID = @PID para búsqueda exacta
                string query = $@"SELECT P.PID, P.PDESCRIPCION, P.TRECOGIDO, S.FACTORG, 
                          P.Existencia{nombreSucursal} AS EXISTENCIA, P.PCATEGORIA, P.KGPESO, P.PMARCA,P.Imagen 
                          FROM PRODUCTOS P 
                          INNER JOIN SUCURSALES S ON S.IDSUCURSAL = @IDSUCURSAL 
                          WHERE P.PID = @PID";

                using var cmd = new SqlCommand(query, conn);
                cmd.Parameters.Add("@PID", SqlDbType.Int).Value = id;
                cmd.Parameters.Add("@IDSUCURSAL", SqlDbType.Int).Value = idSucursal;

                using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    string imagenBase64 = null;
                    if (!reader.IsDBNull(reader.GetOrdinal("Imagen")))
                    {
                        byte[] bytes = (byte[])reader["Imagen"];
                        if (bytes != null && bytes.Length > 1)
                        {
                            imagenBase64 = Convert.ToBase64String(bytes);
                        }
                    }
                    decimal TRECOGIDO = Convert.ToDecimal(reader["TRECOGIDO"]);
                    decimal FACTORG = Convert.ToDecimal(reader["FACTORG"]);

                    // Calculamos el precio final con la formula(RECOGIDO)
                    decimal PrecioBruto = (TRECOGIDO * FACTORG) * (1 - FCD);
                    decimal PrecioRedondeado;
                    if (PrecioBruto < 10)
                    {
                        PrecioRedondeado = PrecioBruto; // Si es menor a 10 se queda con el precio final(con o sin decimales)
                    }
                    else
                    {
                        PrecioRedondeado = Math.Ceiling(PrecioBruto);
                    }
                    producto = new ProductoDto
                    {
                        Id = Convert.ToInt32(reader["PID"]),
                        Descripcion = reader["PDESCRIPCION"].ToString(),
                        Precio = PrecioRedondeado,
                        TRecogido = TRECOGIDO,
                        FactorG = FACTORG,
                        Existencia = Convert.ToInt32(reader["EXISTENCIA"]),
                        Categoria = reader["PCATEGORIA"].ToString(),
                        Peso = Convert.ToDecimal(reader["KGPESO"]),
                        Marca = reader["PMARCA"].ToString(),
                        Imagen = imagenBase64
                    };
                }

                if (producto == null)
                    return NotFound($"No se encontró el producto con ID {id}");

                return Ok(producto);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ObtenerProductoPorId: {ex}");
                return StatusCode(500, "Error al obtener el producto");
            }
        }

        private async Task<decimal> ObtenerFactorClienteDesc(int idCliente)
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
                using var conn = _db.GetConnection();
                await conn.OpenAsync();
                // 1. Obtener monto del mes anterior
                string sqlMonto = "SELECT ISNULL(MONTOTOTAL, 0) FROM TOTALDECOMPRAMESESANTERIORES WHERE IDCLIENTE = @id AND MES = @mes AND AÑO = @anio";
                using var cmd1 = new SqlCommand(sqlMonto, conn);
                cmd1.Parameters.AddWithValue("@id", idCliente);
                cmd1.Parameters.AddWithValue("@mes", mesAnterior);
                cmd1.Parameters.AddWithValue("@anio", yearReferencia);
                var montoResultado = await cmd1.ExecuteScalarAsync();
                TotalCompraAnterior = montoResultado != DBNull.Value ? Convert.ToDecimal(montoResultado) : 0;
                // 2. Obtener el porcentaje de la tabla de escalas
                string sqlDesc = "SELECT TOP 1 PORCENTAJED FROM DESCUENTOCLIENTE WHERE @total >= CantidadInicial AND (@total < CantidadFinal OR CantidadFinal = '+') ORDER BY CantidadInicial DESC";
                using var cmd2 = new SqlCommand(sqlDesc, conn);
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
    }
}
