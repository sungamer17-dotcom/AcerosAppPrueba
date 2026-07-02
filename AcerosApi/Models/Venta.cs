using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AcerosApi.Models
{
    [Table("VENTAS")]
    public class Venta
    {
        [Key]
        public int VenFolioIncremental { get; set; }

        public int? VenFOLIO { get; set; }

        public string? VenSUCURSAL { get; set; }

        public DateTime VenFECHA { get; set; }

        public string? VenCLIENTE { get; set; }

        public int? VenIDCLIENTE { get; set; }

        public string? VenFormaEntrega { get; set; }

        public string? VenTipoVenta { get; set; }

        public string? VENEstatusCredito { get; set; }

        public decimal? VenImportePendiente { get; set; }

        public decimal? VenIMPORTE { get; set; }

        public string? VenVENDEDOR { get; set; }

        public int VenIDEmpleado { get; set; }

        public string? VenMetodoPago { get; set; }

        public string? VENSTATUS { get; set; }

        public string? VenTipoDocumento { get; set; }

        public string? VenSucursalInventario { get; set; }

        public string? Estatus { get; set; }

        public string? EstatusEntrega { get; set; }

        public string ? EstatusAutorizacionEntregaSinPago { get; set; }

        public string? VenCOMENTARIO { get; set; }

        public decimal DISTANCIAENVIO { get; set; }

        public DateTime? VenFechaEntrega { get; set; }

        public string? VenTipoInventario { get; set; }
    }
}
