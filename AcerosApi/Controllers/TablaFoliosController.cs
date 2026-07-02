using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using AcerosApi.Data;

namespace AcerosApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TablaFoliosController : ControllerBase
    {
        private readonly DbHelper _db;

        public TablaFoliosController(DbHelper db)
        {
            _db = db;
        }
        public record BusquedaVentasRecogidasDto(string Folio, string Cliente, string Fecha, string Sucursal, string Tipo, string FolioIncremental, string OC, string EstatusEntrega);
        public record BusquedaOrdenesCompraDto(string Folio, string Proveedor, string Fecha);
        public record BusquedaTransferenciasDto(string Folio, string Sucursal, string Fecha, string Estatus);

        [HttpGet("ventas-recogidas")]
        public async Task<IActionResult> GetVentasRecogidas(string sucursal,int tipoAlmacen)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                var ventas = new List<BusquedaVentasRecogidasDto>();

                string columnaAlmacen = tipoAlmacen == 1 ? "Almacen1" : "Almacen2";

                string query = $@"SELECT DISTINCT VenCliente,VenFOLIO,VenFecha,VenSucursal,VenFolioIncremental,VenTipoVenta,
                                   CASE WHEN ORDENCORTE.EstatusCorte = 'Cancelado' THEN NULL ELSE ORDENCORTE.FOLIOVENTA END AS OC,
                                   VENTAS.ESTATUSENTREGA FROM VENTAS 
                                   LEFT JOIN ORDENCORTE ON ORDENCORTE.SUCURSALVENTA = VENTAS.VenSucursal AND ORDENCORTE.FOLIOVENTA = VENTAS.VenFOLIO 
                                   WHERE VenSucursal = @Sucursal AND (VenSTATUS = 'Por firmar' AND VenSTATUS != 'Cuenta con prepago' OR (VENTAS.EstatusEntrega IN ('Pendiente','Entrega Parcial'))) 
                                   AND VenFormaEntrega = 'Recogido' AND (VENIMPORTEPENDIENTE = 0.00 OR (VENTIPOVENTA = 'Crédito' AND VenSUCURSAL = @Sucursal AND VENIMPORTEPENDIENTE > 0.00)) 
                                   AND VenTipoDocumento NOT IN ('SURTIDO COMPLETAMENTE','SURTIDO PARCIALMENTE','PENDIENTE DE SURTIR')  
                                   AND VENTAS.EstatusEntrega NOT IN ('CANCELADO','PARCIAL','Entregado','CANCELADO PARCIAL') AND {columnaAlmacen} IN ('SI','PARCIAL') ORDER BY VenFOLIO DESC";
                using var cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Sucursal", sucursal);

                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    ventas.Add(new BusquedaVentasRecogidasDto(
                       reader["VenFOLIO"].ToString(),
                       reader["VenCLIENTE"].ToString(),
                       Convert.ToDateTime(reader["VenFECHA"]).ToString("dd/MM/yyyy"),
                       reader["VenSucursal"].ToString(),
                       reader["VenTipoVenta"].ToString(),
                       reader["VenFolioIncremental"].ToString(),
                       reader["OC"].ToString(),
                       reader["ESTATUSENTREGA"].ToString()
                   ));
                }

                return Ok(ventas);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex}");
                return StatusCode(500,new { message = "Error al obtener ventas recogidas" });
            }
        }

        [HttpGet("ordenes-compra")]
        public async Task<IActionResult> GetOrdenesCompra(string sucursal,int tipoAlmacen)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                var ordenes = new List<BusquedaOrdenesCompraDto>();

                string consulta1 = @"
                SELECT DISTINCT C.OCFOLIO, OCPROVEDOR, OCFE
                FROM ORDENCOMPRA O
                INNER JOIN dbo.OCPEDIDO C ON O.OCFOLIO = C.OCFOLIO
                INNER JOIN dbo.PRODUCTOS P ON C.OCPID = P.PID
                WHERE OCTD = @Sucursal
                AND O.OCSTATUS IN ('Colocada','Recibida Parcial')
                AND NOMBRERUTA IS NOT NULL
                AND (O.OCSTATUSLOGISTICA = 'R' OR O.OCSTATUSLOGISTICA = 'e')
                AND O.OCFORMAPEDIDO = 'Recogido'
                AND FechaEntrega IS NULL
                AND C.TipoAlmacen = @TipoAlmacen";

                using (var cmd1 = new SqlCommand(consulta1, conn))
                {
                    cmd1.Parameters.AddWithValue("@Sucursal", sucursal);
                    cmd1.Parameters.AddWithValue("@TipoAlmacen", tipoAlmacen);

                    using var reader1 = await cmd1.ExecuteReaderAsync();

                    while (await reader1.ReadAsync())
                    {
                        ordenes.Add(new BusquedaOrdenesCompraDto(
                            reader1["OCFOLIO"].ToString(),
                            reader1["OCPROVEDOR"].ToString(),
                            Convert.ToDateTime(reader1["OCFE"]).ToString("dd/MM/yyyy")
                        ));
                    }
                }

                string consulta2 = @"
                SELECT DISTINCT C.OCFOLIO, OCPROVEDOR, OCFE
                FROM ORDENCOMPRA O
                INNER JOIN dbo.OCPEDIDO C ON O.OCFOLIO = C.OCFOLIO
                INNER JOIN dbo.PRODUCTOS P ON C.OCPID = P.PID
                WHERE OCTD = @Sucursal
                AND O.OCSTATUS IN ('Colocada','Recibida Parcial')
                AND O.NOMBRERUTA IS NULL
                AND O.OCFORMAPEDIDO = 'Entregado Por Proveedor'
                AND FechaEntrega IS NULL
                AND C.TipoAlmacen = @TipoAlmacen";

                using (var cmd2 = new SqlCommand(consulta2, conn))
                {
                    cmd2.Parameters.AddWithValue("@Sucursal", sucursal);
                    cmd2.Parameters.AddWithValue("@TipoAlmacen", tipoAlmacen);

                    using var reader2 = await cmd2.ExecuteReaderAsync();

                    while (await reader2.ReadAsync())
                    {
                        ordenes.Add(new BusquedaOrdenesCompraDto(
                            reader2["OCFOLIO"].ToString(),
                            reader2["OCPROVEDOR"].ToString(),
                            Convert.ToDateTime(reader2["OCFE"]).ToString("dd/MM/yyyy")
                        ));
                    }
                }

                return Ok(ordenes);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetOrdenesCompra: {ex}");

                return StatusCode(500,
                    new { message = "Error al obtener órdenes de compra" });
            }
        }
        [HttpGet("transferencias")]
        public async Task<IActionResult> GetTransferencias(string sucursal,int tipoAlmacen)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                var transferencias = new List<BusquedaTransferenciasDto>();

                using var cmd = new SqlCommand(@"SELECT DISTINCT TransfID,SucursalOrigen,TransFecha,TransfRutStatus
                FROM TRANSFERENCIAS
                WHERE SucursalDestino = @Sucursal
                AND TransfRutStatus IN ('R','T')
                AND TransFolioReferencia IS NULL
                AND Almacen = @TipoAlmacen
                ORDER BY TransfID DESC", conn);

                cmd.Parameters.AddWithValue("@Sucursal", sucursal);
                cmd.Parameters.AddWithValue("@TipoAlmacen", tipoAlmacen);

                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    transferencias.Add(new BusquedaTransferenciasDto(
                        reader["TransfID"].ToString(),
                        reader["SucursalOrigen"].ToString(),
                        Convert.ToDateTime(reader["TransFecha"]).ToString("dd/MM/yyyy"),
                        reader["TransfRutStatus"].ToString()
                    ));
                }

                return Ok(transferencias);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetTransferencias: {ex}");

                return StatusCode(500, new { message = "Error al obtener transferencias" });
            }
        }
    }
}
