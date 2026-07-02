using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AcerosApi.Models
{
    [Table("TOTALDECOMPRAMESESANTERIORES")]
    public class TotalCompraMesAnterior
    {
        public int IDCLIENTE { get; set; }

        public int MES { get; set; }

        [Column("AÑO")]
        public int ANIO { get; set; } // Evitamos problemas con la Ñ

        public decimal MONTOTOTAL { get; set; }
    }
}
