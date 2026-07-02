using Microsoft.Data.SqlClient;

namespace AcerosApi.Data
{
    public class DbHelper
    {
        private readonly string _connectionString;
        public DbHelper(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")!;
            Console.WriteLine($"ConnectionString cargada: {_connectionString}");
        }

        public SqlConnection GetConnection()
        {
            return new SqlConnection(_connectionString);
        }
    }
}
