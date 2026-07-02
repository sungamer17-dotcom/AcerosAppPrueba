using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AcerosApp.Models.Ventas
{
    public class GenerarVentaResponse
    {
        public bool EsCorrecto { get; set; }

        public string Mensaje { get; set; } = string.Empty;

        public int Folio { get; set; }
    }
}
