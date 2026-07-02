namespace AcerosApi.Models
{
    public class VentaNoAplicada
    {
        public int Folio { get; set; }

        public string SUCURSALFOLIO { get; set; } = string.Empty;

        public int? PID { get; set; }

        public decimal? CANTIDAD { get; set; }

        public string? PDESCRIPCION { get; set; }

        public decimal? IMPORTE { get; set; }

        public int? IDCLIENTE { get; set; }

        public DateTime? Fecha { get; set; }

        public decimal? CANTIDADPENDIENTE { get; set; }

        public decimal? PRECIOUNITARIO { get; set; }

        public decimal? TCOSTO { get; set; }

        public decimal? KGPESO { get; set; }

        public decimal? CantidadAFacturar { get; set; }

        public string? ObservacionProducto { get; set; }

        public decimal? CancelacionPosible { get; set; }

        public decimal? UtilidadNetaProd { get; set; }

        public string? TipoVenta { get; set; }

        public int? IDPAQ { get; set; }

        public int? TipoAlmacen { get; set; }

        public string? Entrega { get; set; }

        public string? TIPOPRODUCTO { get; set; }

        public int? SUBID { get; set; }

        public decimal? CANTSUB { get; set; }

        public decimal? NUMPIEZASUB { get; set; }
    }
}
