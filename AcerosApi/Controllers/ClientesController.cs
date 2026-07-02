using AcerosApi.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace AcerosApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ClientesController : Controller
    {
        private readonly DbHelper _db;
        public ClientesController(DbHelper db)
        {
            _db = db;
        }

        [HttpGet("buscar")]
        public async Task<IActionResult> BuscarClientes([FromQuery] string filtro)
        {
            try
            {
                // Validar que el filtro no venga vacio
                if (string.IsNullOrWhiteSpace(filtro))
                {
                    return Ok(new List<object>());
                }
                using var conn = _db.GetConnection();
                await conn.OpenAsync();
                string query = @"SELECT TOP 20 Id, Rnombre FROM RClientes WHERE Rnombre LIKE @Filtro ORDER BY Rnombre ASC";
                using var cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Filtro", $"%{filtro}%");

                var clientes = new List<object>();

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    clientes.Add(new
                    {
                        Id = reader["Id"],
                        Nombre = reader["Rnombre"].ToString().Trim()
                    });
                }
                return Ok(clientes);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error en el servidor: {ex.Message}");
            }
        }
    }
}
