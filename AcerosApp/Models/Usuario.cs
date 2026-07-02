using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AcerosApp.Models
{
    public class Usuario
    {
        public int Id { get; set; }
        public string UsuarioNombre { get; set; }
        public string Puesto { get; set; }
        public string SucursalUsuario { get; set; }
        public int IdSucursal { get; set; }
        public string NombreGafete { get; set; }
        public string FotoUsuario { get; set; }
    }
}
