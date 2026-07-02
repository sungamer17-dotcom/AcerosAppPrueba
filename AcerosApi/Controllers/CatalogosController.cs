using AcerosApi.Data;
using AcerosApi.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.ChangeTracking.Internal;
using System.Data;

namespace AcerosApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CatalogosController : ControllerBase
    {
        private readonly DbHelper _db;

        public CatalogosController(DbHelper db)
        {
            _db = db;
        }

        public record SucursalDto(int IdSucursal, string Nombre);
        // ===== SUCURSALES =====
        [HttpGet("sucursales")]
        public async Task<IActionResult> GetSucursales()
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                var sucursales = new List<SucursalDto>();

                using var cmd = new SqlCommand(
                    @"SELECT IDSUCURSAL, NOMBRE
              FROM SUCURSALES
              WHERE IDSUCURSAL NOT IN (54,56)
              ORDER BY NOMBRE", conn);

                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    sucursales.Add(new SucursalDto(
                        Convert.ToInt32(reader["IDSUCURSAL"]),
                        reader["NOMBRE"].ToString()
                    ));
                }

                return Ok(sucursales);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetSucursales: {ex}");
                return StatusCode(500, new { message = "Error al obtener sucursales" });
            }
        }
        // SUCURSALES CON PERMISO
        [HttpGet("sucursales-empleado/{idEmpleado}")]
        public async Task<IActionResult> SucursalesEmpleado(int idEmpleado)
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                var sucursales = new List<SucursalDto>();

                using var cmd = new SqlCommand(
                    @"SELECT DISTINCT F.Sucursal, S.IDSUCURSAL 
              FROM FuncionesPuestos F 
              INNER JOIN SUCURSALES S ON F.Sucursal = S.NOMBRE 
              WHERE F.IDEMPLEADO = @IDEMPLEADO", conn);

                cmd.Parameters.AddWithValue("@IDEMPLEADO", idEmpleado);

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    sucursales.Add(new SucursalDto(
                        Convert.ToInt32(reader["IDSUCURSAL"]),
                        reader["Sucursal"].ToString()
                    ));
                }
                return Ok(sucursales);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en SucursalesEmpleado: {ex}");
                return StatusCode(500, new { message = "Error al obtener sucursales" });
            }
        }
    }
}
