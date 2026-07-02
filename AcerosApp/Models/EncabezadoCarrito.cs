using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AcerosApp.Models
{
    public class EncabezadoCarrito
    {
        public bool existe { get; set; }
        public int idCliente { get; set; }
        public string nombreCliente { get; set; }
        public string tipoPago { get; set; }
        public string formaEntrega { get; set; }
        public string tipoInventario { get; set; }
        public DateTime? fechaEnvio { get; set; }
    }
}
