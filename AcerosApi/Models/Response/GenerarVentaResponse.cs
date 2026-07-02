namespace AcerosApi.Models.Response
{
    public class GenerarVentaResponse
    {
        public bool EsCorrecto { get; set; }

        public string Mensaje { get; set; } = string.Empty;

        public int Folio { get; set; }

        public bool RequiereAutorizacion { get; set; }
    }
}
