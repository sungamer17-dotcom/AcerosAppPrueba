using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AcerosApi.Models
{
    [Table("Carrito")]
    public class Carrito
    {
        [Key]
        public int IDCarrito { get; set; }

        public int IDEmpleado { get; set; }
        public int IDCliente { get; set; }
        public int IDSucursal { get; set; }

        public DateTime FechaCreacion { get; set; }
        public string Estado { get; set; }

        public decimal? Total { get; set; }
        public string? Observacion { get; set; }

        public string? TipoDocumento { get; set; }

        [Column("FormaDeEntrega")]
        public string? FormaEntrega { get; set; }
        public string? TipoPago { get; set; }

        public string TipoInventario { get; set; }
        public DateTime? FechaEnvio { get; set; }
        public int? FolioVenta { get; set; }
    }
}
