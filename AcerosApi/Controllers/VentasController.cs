using AcerosApi.Data;
using AcerosApi.Models.Request;
using AcerosApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AcerosApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VentasController : Controller
    {
        private readonly DbHelper _db;
        private readonly VentaService _ventaservice;

        public VentasController(DbHelper db, VentaService ventaservice)
        {
            _db = db;
            _ventaservice = ventaservice;
        }

        [HttpPost("validar")]
        public async Task<IActionResult> ValidarVenta([FromBody] ValidarVentaRequest request)
        {
            var resultado = await _ventaservice.ValidarVenta(request);
            if (!resultado.EsValido)
            {
                return BadRequest(resultado);
            }
            return Ok(resultado);
        }

        [HttpPost("GenerarVenta")]
        public async Task<IActionResult> GenerarVenta(
        [FromBody] GenerarVentaRequest request)
        {
            var response = await _ventaservice.GenerarVentaAsync(request);

            if (!response.EsCorrecto)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
    }
}
