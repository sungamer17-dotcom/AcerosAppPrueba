using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AcerosApp.Models
{
    public class BusquedaVentasRecogidas
    {
        public string Folio { get; set; }
        public string Cliente { get; set; }
        public string Fecha { get; set; }
        public string Sucursal { get; set; }
        public string Tipo { get; set; }
        public string FolioIncremental { get; set; }
        public string OrdenCorte { get; set; }
        public string EstatusEntrega {  get; set; }
    }
}
