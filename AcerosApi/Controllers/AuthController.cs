using AcerosApi.Data;
using Azure;

//using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AcerosApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly DbHelper _db;
        public AuthController(DbHelper db)
        {
            _db = db;
        }

        public record LoginDto(string UserName, string Password);

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            try 
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                using var cmd = new SqlCommand("SELECT IDEMPLEADO, NOMBRE, PUESTO, SUCURSAL, NombreGafete, imgEmpleado FROM EMPLEADOS WHERE USUARIO=@user AND CLAVE=@pass", conn);
                cmd.Parameters.Add("@user", SqlDbType.NVarChar).Value = dto.UserName;
                cmd.Parameters.Add("@pass", SqlDbType.NVarChar).Value = dto.Password;

                using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    string imagenBase64 = null;
                    if (reader["imgEmpleado"] != DBNull.Value)
                    {
                        byte[] bytes = (byte[])reader["imgEmpleado"];
                        if (bytes != null && bytes.Length > 0)
                        {
                            imagenBase64 = Convert.ToBase64String(bytes);
                        }
                    }
                    return Ok(new
                    {
                        Id = reader["IDEMPLEADO"],
                        Usuario = reader["NOMBRE"],
                        Puesto = reader["PUESTO"],
                        Sucursal = reader["SUCURSAL"],
                        Gafete = reader["NombreGafete"],
                        Foto = imagenBase64
                    });
                }

                return Unauthorized(new { message = "Credenciales inválidas" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en Login: {ex}");
                return StatusCode(500, new { message = ex.Message });
            }
            
        }
    }
}
