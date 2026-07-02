using AcerosApi.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data.Common;
namespace AcerosApi.Services
{
    public class TransferenciasService
    {
        private readonly AcerosDbContext _context;
        private readonly DbHelper _db;

        public TransferenciasService(AcerosDbContext context, DbHelper db)
        {
            _context = context;
            _db = db;
        }
        public async Task<int> CargarFolioKardexAsync(DbTransaction transaction)
        {
            var connection = _context.Database.GetDbConnection();

            using var cmd = connection.CreateCommand();

            cmd.Transaction = transaction;
            cmd.CommandText = @"SELECT ISNULL(MAX(IDMovimiento),1000000)+1 FROM MovimientoInventario";

            object resultado = await cmd.ExecuteScalarAsync();

            return Convert.ToInt32(resultado);
        }

        public async Task RegistrarMovimientoInventarioAsync(int idMovimiento, decimal cantidad, int pid, string descripcion, string tipoMovimiento, string nombreMovimiento, string usuarioMovimiento, int idEmpleado, string sucursal, int folioReferencia, string movimiento, int inventario, DbTransaction transaction)
        {
            var connection = _context.Database.GetDbConnection();

            decimal existenciaGlobal =
                await ExistenciaGlobal(pid, transaction);

            string query = $@"INSERT INTO MovimientoInventario(IDMovimiento,Cantidad, PID,PDESCRIPCION,TipoMovimiento,NombreMovimiento,
                UsuarioMovimiento,IDEmpleado,SucursalMovimiento,FechaMovimiento,FolioReferencia,Movimiento,Existencia,INVENTARIO,FechaMovimientoFIJA,EXISTENCIAGLOBAL)
                VALUES(@IDMovimiento,@Cantidad,@PID,@PDESCRIPCION,@TipoMovimiento,@NombreMovimiento,@UsuarioMovimiento,@IDEmpleado,
                @SucursalMovimiento,GETDATE(),@FolioReferencia,@Movimiento,
                (
                    SELECT TOP 1 Existencia{sucursal}
                    FROM PRODUCTOS
                    WHERE PID=@PID
                ),
                @INVENTARIO,
                GETDATE(),
                @EXISTENCIAGLOBAL)";
            using var cmd = connection.CreateCommand();

            cmd.Transaction = transaction;
            cmd.CommandText = query;
            cmd.Parameters.Add(new SqlParameter("@IDMovimiento", idMovimiento));
            cmd.Parameters.Add(new SqlParameter("@Cantidad", cantidad));
            cmd.Parameters.Add(new SqlParameter("@PID", pid));
            cmd.Parameters.Add(new SqlParameter("@PDESCRIPCION", descripcion));
            cmd.Parameters.Add(new SqlParameter("@TipoMovimiento", tipoMovimiento));
            cmd.Parameters.Add(new SqlParameter("@NombreMovimiento", nombreMovimiento));
            cmd.Parameters.Add(new SqlParameter("@UsuarioMovimiento", usuarioMovimiento));
            cmd.Parameters.Add(new SqlParameter("@IDEmpleado", idEmpleado));
            cmd.Parameters.Add(new SqlParameter("@SucursalMovimiento", sucursal));
            cmd.Parameters.Add(new SqlParameter("@FolioReferencia", folioReferencia));
            cmd.Parameters.Add(new SqlParameter("@Movimiento", movimiento));
            cmd.Parameters.Add(new SqlParameter("@INVENTARIO", inventario));
            cmd.Parameters.Add(new SqlParameter("@EXISTENCIAGLOBAL", existenciaGlobal));
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<decimal> ExistenciaGlobal(int pid, DbTransaction transaction)
        {
            var connection = _context.Database.GetDbConnection();

            List<string> sucursales = new();

            using (var cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = "SELECT NOMBRE FROM SUCURSALES";
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    sucursales.Add(reader.GetString(0));
                }
            }

            string Existencia = string.Join(" + ", sucursales.Select(x => $"ISNULL(Existencia{x},0)"));

            using var cmdExistencia = connection.CreateCommand();

            cmdExistencia.Transaction = transaction;
            cmdExistencia.CommandText =$"SELECT ({Existencia}) FROM PRODUCTOS WHERE PID=@PID";

            cmdExistencia.Parameters.Add(new SqlParameter("@PID", pid));

            object resultado = await cmdExistencia.ExecuteScalarAsync();

            if (resultado == null || resultado == DBNull.Value)
                return 0;

            return Convert.ToDecimal(resultado);
        }
    }
}
