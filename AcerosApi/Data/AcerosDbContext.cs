using AcerosApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AcerosApi.Data
{
    public class AcerosDbContext : DbContext
    {
        public AcerosDbContext(DbContextOptions<AcerosDbContext> options)
            : base(options)
        {
        }

        public DbSet<Carrito> Carrito { get; set; }
        public DbSet<CarritoDetalle> CarritoDetalle { get; set; }
        public DbSet<Producto> Productos { get; set; }
        public DbSet<ProductoDanado> ProductosDanados { get; set; }
        public DbSet<Sucursal> Sucursales { get; set; }
        public DbSet<TotalCompraMesAnterior> TotalCompraMesAnterior { get; set; }
        public DbSet<DescuentoCliente> DescuentoCliente { get; set; }
        public DbSet<CreditoCliente> CreditoCliente { get; set; }
        public DbSet<Venta> Ventas { get; set; }
        public DbSet<RCliente> RClientes { get; set; }
        public DbSet<VentaNoAplicada> VentasNoAplicadas { get; set; }
        public DbSet<MovimientoInventario> MovimientoInventario { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<CreditoCliente>().HasNoKey();
            modelBuilder.Entity<TotalCompraMesAnterior>().HasNoKey();
            modelBuilder.Entity<VentaNoAplicada>(entity =>
            {
                entity.ToTable("VENTASNOAPLICADAS");

                entity.HasKey(e => new
                {
                    e.Folio,
                    e.SUCURSALFOLIO
                });
                entity.Property(e => e.SUCURSALFOLIO).HasMaxLength(50);
            });
            modelBuilder.Entity<ProductoDanado>().HasKey(x => x.PIDDAÑADO);
            modelBuilder.Entity<MovimientoInventario>(entity =>
            {
                entity.ToTable("MovimientoInventario");

                entity.HasKey(e => e.IDMovimiento);
            });
        }
    }
}
