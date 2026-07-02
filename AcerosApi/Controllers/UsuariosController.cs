using AcerosApi.Data;
//using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AcerosApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsuariosController : ControllerBase
    {
        private readonly DbHelper _db;
        public UsuariosController(DbHelper db)
        {
            _db = db;
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetUsuario(int id)
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand("SELECT Id, Nombre, Puesto FROM Usuarios WHERE Id=@id", conn);
            cmd.Parameters.AddWithValue("@id", id);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return Ok(new
                {
                    id = reader.GetInt32(0),
                    usuario = reader.GetString(1),
                    puesto = reader.GetString(2)
                });
            }

            return NotFound();
        }
    }
}
