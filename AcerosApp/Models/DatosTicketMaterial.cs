using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AcerosApp.Models
{
    public class DatosTicketMaterial
    {
        public string Folio { get; set; }

        public int TransfID { get; set; }

        public string SucursalOrigen { get; set; }

        public string SucursalDestino { get; set; }

        public string TotalKilos { get; set; }

        public DateTime TransFecha { get; set; }

        public string TransfNombreUsuario { get; set; }

        public string TotalDePiezas { get; set; }

        public string TransfRutComentario { get; set; }

        public int Almacen { get; set; }
    }
}
