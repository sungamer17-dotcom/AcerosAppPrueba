using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AcerosApi.Models
{
    [Table("PRODUCTOS")]
    public class Producto
    {
        [Key]
        public int PID { get; set; }

        public string? PDESCRIPCION { get; set; }

        public decimal TCOSTO { get; set; }
        public decimal TRECOGIDO { get; set; }
        public decimal TMEMBRESIA { get; set; }
        public decimal TPUBLICO { get; set; }
    }
}
