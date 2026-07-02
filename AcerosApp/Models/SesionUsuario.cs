using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
//using Windows.UI.Shell;

namespace AcerosApp.Models
{
    public static class SesionUsuario
    {
        public static string Usuario { get; set; }
        public static string PuestoUsuario { get; set; }
        public static int IDUsuario { get; set; }
        public static int IDSucursal { get; set; }
        public static string NombreSucursal { get; set; }
        public static string NombreGafete { get; set; }
        public static int IDCarrito { get; set; }
        public static int IDClienteCarrito { get; set; }
        public static string NombreCliente { get; set; }
        public static string FormaEntregaCarrito { get; set; }
        public static string FotoUsuario { get; set; }

        public static void LimpiarSesion()
        {
            IDUsuario = 0;
            Usuario = null;
            PuestoUsuario = null;
            IDSucursal = 0;
            NombreSucursal = null;
            NombreGafete = null;
            IDCarrito = 0;
            IDClienteCarrito = 0;
            NombreCliente = null;
            FormaEntregaCarrito = null;
            FotoUsuario = null;
        }

        public static bool SesionActiva => IDUsuario > 0;
    }
}
