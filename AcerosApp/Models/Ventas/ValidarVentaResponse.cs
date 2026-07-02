using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AcerosApp.Models.Ventas
{
    public class ValidarVentaResponse
    {
        public bool EsValido { get; set; }
        
        public bool RequiereAutorizacion { get; set; }

        public string Mensaje { get; set; }
    }
}
