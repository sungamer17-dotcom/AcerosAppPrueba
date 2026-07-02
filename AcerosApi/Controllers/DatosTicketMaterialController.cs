using AcerosApi.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace AcerosApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DatosTicketMaterialController : ControllerBase
    {
        private readonly DbHelper _db;
        public DatosTicketMaterialController(DbHelper db)
        {
            _db = db;
        }
        public record DatosTicketMaterialDto(string Folio,int TransfID,string SucursalOrigen,string SucursalDestino,string TotalKilos,DateTime TransFecha,string TransfNombreUsuario,string TotalDePiezas,string TransfRutComentario,int Almacen);
        [HttpGet("TicketTransferencia")]
        public async Task<IActionResult> GetDatosTicket(string nombre, int almacen)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                DatosTicketMaterialDto datos = null;

                string query = @"SELECT TOP (1) 
                'FOLIO: ' + T.TransfTipo + SUBSTRING(T.SucursalOrigen,1,3) + '=' + CAST(T.TransfID AS VARCHAR(5)) AS FOLIO,
                T.TransfID,
                T.SucursalOrigen,
                T.SucursalDestino,
                FORMAT(
                (
                    SELECT SUM(T2.CantidadATransferir * P2.KGPESO)
                    FROM TRANSFERENCIAS T2
                    INNER JOIN PRODUCTOS P2
                        ON T2.TransfIDProducto = P2.PID
                    WHERE T2.TransfTipo + SUBSTRING(T2.SucursalOrigen,1,3) + '=' + CAST(T2.TransfID AS VARCHAR(5)) = @NOMBRE
                    AND T2.Almacen = @Almacen
                ),'N2') AS TotalKilos,
                T.TransFecha,
                T.TransfNombreUsuario,
                CAST(
                (
                    SELECT SUM(CantidadATransferir)
                    FROM TRANSFERENCIAS T2
                    WHERE T2.TransfTipo + SUBSTRING(T2.SucursalOrigen,1,3) + '=' + CAST(T2.TransfID AS VARCHAR(5)) = @NOMBRE
                    AND T2.Almacen = T.Almacen
                ) AS VARCHAR(MAX)) + ' Piezas' AS TotalDePiezas,
                T.TransfRutComentario,
                T.Almacen
                FROM TRANSFERENCIAS T
                INNER JOIN SUCURSALES S
                    ON T.SucursalOrigen = S.NOMBRE
                INNER JOIN Empresa E
                    ON E.EmpresaID = S.EmpresaID
                WHERE T.TransfTipo + SUBSTRING(T.SucursalOrigen,1,3) + '=' + CAST(T.TransfID AS VARCHAR(5)) = @NOMBRE
                AND T.Almacen = @Almacen";

                using var cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@NOMBRE", nombre);
                cmd.Parameters.AddWithValue("@Almacen", almacen);

                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    datos = new DatosTicketMaterialDto(
                        reader["FOLIO"].ToString(),
                        Convert.ToInt32(reader["TransfID"]),
                        reader["SucursalOrigen"].ToString(),
                        reader["SucursalDestino"].ToString(),
                        reader["TotalKilos"].ToString(),
                        Convert.ToDateTime(reader["TransFecha"]),
                        reader["TransfNombreUsuario"].ToString(),
                        reader["TotalDePiezas"].ToString(),
                        reader["TransfRutComentario"].ToString(),
                        Convert.ToInt32(reader["Almacen"])
                    );
                }
                return Ok(datos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
    }
}
