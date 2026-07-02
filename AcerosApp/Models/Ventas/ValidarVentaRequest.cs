using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AcerosApp.Models.Ventas
{
    public class ValidarVentaRequest
    {
        public int IdCarrito { get; set; }

        public string NombreSucursal { get; set; }

        public decimal DistanciaEnvio { get; set; }

        public decimal DescuentoExtra {get; set;}
    }
}
