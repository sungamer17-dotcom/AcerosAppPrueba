namespace AcerosApi.Models.Response
{
    public class ValidarVentaResponse
    {
        public bool EsValido { get; set; }
        public string Mensaje { get; set; }
        public bool RequiereAutorizacion { get; set; }
    }
}
