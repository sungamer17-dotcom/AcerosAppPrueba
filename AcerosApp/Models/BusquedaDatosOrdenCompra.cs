using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AcerosApp.Models
{
    public class BusquedaDatosOrdenCompra
    {
        public string Descripcion { get; set; }
        public string Codigo { get; set; }
        public string Marca { get; set; }
        public string CantidadSolicitada { get; set; }
        public string CantidadRecibida { get; set; } = "0.00";
        public string CantidadPaquete { get; set; }
        public string PiezaPaquete { get; set; }
        public string CostoPorPieza { get; set; }
        public string IDProducto { get; set; }
        public string PFamilia { get; set; }
        public string Subproductos { get; set; }
        public bool ManejaSubproductos {get; set; }
        public string? CantidadSubproductos { get; set; }
    }
}
