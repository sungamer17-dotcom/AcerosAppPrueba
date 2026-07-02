using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AcerosApi.Models
{
    [Table("SUCURSALES")]
    public class Sucursal
    {
        [Key]
        public int IDSUCURSAL { get; set; }

        public string? NOMBRE { get; set; }
        public decimal? FACTORG { get; set; }
    }
}
