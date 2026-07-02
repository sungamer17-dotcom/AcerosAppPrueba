using AcerosApi.Data;
using Microsoft.EntityFrameworkCore;

namespace AcerosApi.Services
{
    public class ClienteService
    {
        private readonly AcerosDbContext _context;

        public ClienteService(AcerosDbContext context)
        {
            _context = context;
        }

        public async Task<string> ObtenerNombreCliente(int idCliente)
        {
            var cliente = await _context.RClientes
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == idCliente);

            return cliente?.Rnombre ?? string.Empty;
        }
    }
}
