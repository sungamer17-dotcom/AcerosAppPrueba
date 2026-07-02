namespace AcerosApi.Models.Request
{
    public class ValidarVentaRequest
    {
        public int IdCarrito { get; set; }
        public string NombreSucursal { get; set; }
        public decimal DistanciaEnvio { get; set; }
        public decimal DescuentoExtra { get; set; }
    }
}
