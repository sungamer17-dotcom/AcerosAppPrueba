using AcerosApi.Data;
using Microsoft.EntityFrameworkCore;

namespace AcerosApi.Services
{
    public class SucursalService
    {
        private readonly AcerosDbContext _context;

        public SucursalService(AcerosDbContext context)
        {
            _context = context;
        }

        public async Task<string> ObtenerNombreSucursal(int idSucursal)
        {
            var sucursal = await _context.Sucursales.AsNoTracking().FirstOrDefaultAsync(x => x.IDSUCURSAL == idSucursal);
            return sucursal?.NOMBRE ?? string.Empty;
        }
    }
}
