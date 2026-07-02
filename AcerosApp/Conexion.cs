using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using AcerosApp.Views;
using Microsoft.Data.SqlClient;

namespace AcerosApp
{
    class Conexion
    {
        //SqlConnection cnn;
        static string Base = "BDACEROSCYMAPAC_OPERACIONES_ACTUALIZADO";
        public static SqlConnection Obtnerconexion()
        {
            //SqlConnection Conn = new SqlConnection("Data Source=LAPTOP-P3HFEQ0P\\SQLEXPRESS;Initial Catalog=RClientes;Integrated Security=True");
            SqlConnection Conn = new SqlConnection($"Data Source=192.168.100.122;Initial Catalog={Base};Persist Security Info=True;User ID=sa;Password=123;MultipleActiveResultSets=true; Encrypt=True;TrustServerCertificate=True;");

            //BASE DE DATOS DE OPERACIONES
            //SqlConnection Conn = new SqlConnection($"Data Source={Login.IPPUBLICA()};Initial Catalog={Base};Persist Security Info=True;User ID=sa;Password=123;MultipleActiveResultSets=true");

            return Conn;
        }

        public static string fechaServidor(int parametro)
        {
            string fecha = "";
            string query = "";
            switch (parametro)
            {
                //Devuelve solo la fecha
                case 0:
                    query = "SELECT CONVERT(VARCHAR, GETDATE(), 103) AS DATE";
                    break;
                //Devuelve la fecha y hora
                case 1:
                    query = "SELECT GETDATE() AS DATE";
                    break;
                case 2:
                    query = "select    dateadd(day, datediff(day, 0, getdate())-1, 0) + '23:50'";
                    break;
                case 3:
                    query = "select    dateadd(day, datediff(day, 0, getdate()), 0) + '23:59'";
                    break;
                case 4:
                    query = "select GETDATE()";
                    break;
                default:
                    break;
            }
            using (SqlConnection con = Conexion.Obtnerconexion())
            {
                con.Open();
                SqlCommand cmd = new SqlCommand(query, con);
                fecha = cmd.ExecuteScalar().ToString() ?? string.Empty;
                con.Close();
            }
            return fecha;
        }

        public static bool VerificarSuspencion(int IDEmpleado)
        {
            bool NombreEpleado = false;
            using (SqlConnection cn = Conexion.Obtnerconexion())
            {
                SqlCommand comando = new SqlCommand("SELECT TOP 1 Suspendido FROM EMPLEADOS WHERE IDEMPLEADO =@IDEMPLEADO", cn);
                comando.Parameters.Clear();
                comando.Parameters.AddWithValue("@IDEMPLEADO", IDEmpleado);
                cn.Open();
                SqlDataReader leer = comando.ExecuteReader();
                if (leer.Read() == true)
                {
                    NombreEpleado = Convert.ToBoolean(leer["Suspendido"]);
                }
                leer.Close();
                cn.Close();
                return NombreEpleado;
            }
        }
    }
}
