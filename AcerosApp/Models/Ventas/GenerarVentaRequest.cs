using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AcerosApp.Models.Ventas
{
    public class GenerarVentaRequest
    {
        public int IdCarrito { get; set; }

        public int IdEmpleado { get; set; }

        public string NombreEmpleado { get; set; } = string.Empty;

        public string TipoVenta { get; set; } = string.Empty;

        public string TipoEntrega { get; set; } = string.Empty;

        public decimal DistanciaEnvio { get; set; }

        public decimal DescuentoExtra { get; set; }

        public string Comentarios { get; set; } = string.Empty;

        public DateTime? FechaEntrega { get; set; }
    }
}
