using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AcerosApp.Models
{
    public class CarritoRespuesta
    {
        public bool existe { get; set; }
        public string nombreCliente { get; set; }
        public string tipoPago { get; set; }
        public string formaEntrega { get; set; }
        public string tipoInventario { get; set; }
        public decimal totalCarrito { get; set; }
        public DateTime? fechaEnvio { get; set; }
        public List<CarritoItem> productos { get; set; }
    }

    public class CarritoItem
    {
        public int idDetalle { get; set; }
        public int cantidad { get; set; }
        public decimal precio { get; set; }
        public decimal total { get; set; }
        public Producto Producto { get; set; }
    }
}
