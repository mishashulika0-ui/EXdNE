using Microsoft.Data.SqlClient;
using System.Data;
using Dapper;

namespace EXdNE.Data
{
    public class DataContext
    {
        private readonly string _connectionString;

        public DataContext()
        {
            _connectionString = @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=D:\repos\EXdNE\EXdNE\BookstoreDB.mdf;Integrated Security=True";
        }

        public IDbConnection CreateConnection()
        {
            return new SqlConnection(_connectionString);
        }
    }
}