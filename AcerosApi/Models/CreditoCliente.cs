namespace AcerosApi.Models
{
    public class CreditoCliente
    {
        public int IDCLIENTE { get; set; }

        public string Estatus { get; set; }

        public int DiasCredito { get; set; }

        public decimal MontoCredito { get; set; }
    }
}
