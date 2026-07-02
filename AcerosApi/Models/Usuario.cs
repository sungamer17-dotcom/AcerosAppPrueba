namespace AcerosApi.Models
{
    public class Usuario
    {
        public int Id { get; set; }
        public string UserName { get; set; } = default!;
        public string Puesto { get; set; } = default!;
        public string Password { get; set; } = default!;
        public string SucursalUsuario { get; set; }
        public string? FotoUsuario { get; set; }
    }
}
