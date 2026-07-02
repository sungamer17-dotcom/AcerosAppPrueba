using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AcerosApi.Models
{
    [Table("DESCUENTOCLIENTE")]
    public class DescuentoCliente
    {
        [Key]
        public int ID { get; set; }

        [Column("CANTIDADINICIAL")]
        public string CantidadInicial { get; set; }

        [Column("CANTIDADFINAL")]
        public string CantidadFinal { get; set; }

        [Column("PORCENTAJED")]
        public string PorcentajeD { get; set; }
    }
}
