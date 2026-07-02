using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AcerosApi.Models
{
    [Table("PRODUCTOSDAÑADOS")]
    public class ProductoDanado
    {
        [Key]
        public int PIDDAÑADO { get; set; }

        public int PID { get; set; }

        public string? PDESCRIPCION { get; set; }

        public decimal? TCOSTO { get; set; }

        public decimal? KGPESO { get; set; }
    }
}
