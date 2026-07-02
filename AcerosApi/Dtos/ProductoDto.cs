namespace AcerosApi.Dtos
{
    public class ProductoDto
    {
        public int Id { get; set; }
        public string Descripcion { get; set; }
        public decimal Precio { get; set; }
        public decimal TRecogido { get; set; }
        public decimal FactorG { get; set; }
        public int Existencia { get; set; }
        public string Imagen { get; set; } // Base 64
        public string Categoria { get; set; }
        public decimal Peso { get; set; }
        public string Marca { get; set; }
    }
}
