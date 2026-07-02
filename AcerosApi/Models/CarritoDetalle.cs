using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AcerosApi.Models
{
    [Table("CarritoDetalle")]
    public class CarritoDetalle
    {
        [Key]
        public int IDDetalle { get; set; }
        
        public int IDCarrito { get; set; }
        public int IDProducto { get; set; }

        public string NombreProducto { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal PrecioOriginal { get; set; }
        public decimal? Descuento { get; set; }
        public decimal Subtotal { get; set; }
        public DateTime? FechaAgregado { get; set; }
        public decimal KgPeso { get; set; }
        public string? TipoPrecio { get; set; }
        public int TipoAlmacen { get; set; }
    }
}
