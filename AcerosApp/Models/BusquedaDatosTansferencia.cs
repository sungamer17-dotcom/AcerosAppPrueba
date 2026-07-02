using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AcerosApp.Models
{
    public class BusquedaDatosTansferencia
    {
        public string ID { get; set; }
        public string ProductoDescripcion { get; set; }
        public string CantidadTransferida { get; set; }
        public string CantidadTotal { get; set; }
        public string TSUB {  get; set; }
        public string Almacen { get; set; }
    }
}
