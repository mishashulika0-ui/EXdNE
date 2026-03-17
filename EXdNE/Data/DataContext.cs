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

        public void InitializeDatabase()
        {
            using var connection = CreateConnection();
            connection.Open();

            connection.Execute(@"
                CREATE TABLE users
                (
                    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
                    Username NVARCHAR(100) NOT NULL UNIQUE,
                    Password NVARCHAR(255) NOT NULL,
                    Role NVARCHAR(50) NOT NULL DEFAULT 'User'
                );");

            connection.Execute(@"
                CREATE TABLE books
                (
                    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
                    Title NVARCHAR(500) NOT NULL,
                    AuthorName NVARCHAR(255) NOT NULL,
                    PublisherName NVARCHAR(255) NOT NULL,
                    PageCount INT NOT NULL,
                    Genre NVARCHAR(100) NOT NULL,
                    PublicationYear INT NOT NULL,
                    CostPrice DECIMAL(18,2) NOT NULL,
                    SellingPrice DECIMAL(18,2) NOT NULL,
                    IsSequel BIT NOT NULL DEFAULT 0,
                    SequelToBookId UNIQUEIDENTIFIER NULL,
                    StockQuantity INT NOT NULL DEFAULT 0,
                    CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
                );");

            connection.Execute(@"
                CREATE TABLE sales
                (
                    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
                    BookId UNIQUEIDENTIFIER NOT NULL,
                    Quantity INT NOT NULL,
                    SaleDate DATETIME NOT NULL DEFAULT GETDATE(),
                    UserId UNIQUEIDENTIFIER NULL,
                    FOREIGN KEY (BookId) REFERENCES books(Id),
                    FOREIGN KEY (UserId) REFERENCES users(Id)
                );");

            connection.Execute(@"
                CREATE TABLE reservations
                (
                    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
                    BookId UNIQUEIDENTIFIER NOT NULL,
                    CustomerName NVARCHAR(255) NOT NULL,
                    Quantity INT NOT NULL,
                    ReservationDate DATETIME NOT NULL DEFAULT GETDATE(),
                    ExpiryDate DATETIME NOT NULL,
                    IsPickedUp BIT NOT NULL DEFAULT 0,
                    UserId UNIQUEIDENTIFIER NOT NULL,
                    FOREIGN KEY (BookId) REFERENCES books(Id),
                    FOREIGN KEY (UserId) REFERENCES users(Id)
                );");

            connection.Execute(@"
                CREATE TABLE promotions
                (
                    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
                    Name NVARCHAR(255) NOT NULL,
                    DiscountPercentage INT NOT NULL,
                    StartDate DATETIME NOT NULL,
                    EndDate DATETIME NOT NULL,
                    BookId UNIQUEIDENTIFIER NULL,
                    Genre NVARCHAR(100) NULL,
                    IsActive BIT NOT NULL DEFAULT 1,
                    FOREIGN KEY (BookId) REFERENCES books(Id)
                );");
        }
    }
}