namespace AcerosApi.Models
{
    public class AgregarProductoDto
    {
        public int IdEmpleado { get; set; }
        public int IdSucursal { get; set; }
        public int IdProducto { get; set; }
        public string NombreProducto { get; set; }
        public int Cantidad { get; set; }
        public decimal Precio { get; set; }
    }
}
