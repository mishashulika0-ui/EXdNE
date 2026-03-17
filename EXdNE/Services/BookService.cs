using Dapper;
using EXdNE.Data;
using EXdNE.Entities;

namespace EXdNE.Services
{
    public class BookService
    {
        private readonly DataContext _context;
        private readonly AuthService _authService;

        public BookService(DataContext context, AuthService authService)
        {
            _context = context;
            _authService = authService;
        }

        public List<Book> GetAllBooks()
        {
            using var connection = _context.CreateConnection();
            return connection.Query<Book>("SELECT * FROM books").ToList();
        }

        public Book? GetBookById(Guid id)
        {
            using var connection = _context.CreateConnection();
            return connection.QueryFirstOrDefault<Book>("SELECT * FROM books WHERE Id = @Id", new { Id = id });
        }

        public void AddBook(Book book)
        {
            if (!_authService.IsAdmin())
                throw new Exception("Тільки адміністратор може додавати книги");

            using var connection = _context.CreateConnection();

            book.Id = Guid.NewGuid();

            connection.Execute(@"
                INSERT INTO books (Id, Title, AuthorName, PublisherName, PageCount, Genre, 
                                  PublicationYear, CostPrice, SellingPrice, IsSequel, 
                                  SequelToBookId, StockQuantity)
                VALUES (@Id, @Title, @AuthorName, @PublisherName, @PageCount, @Genre,
                       @PublicationYear, @CostPrice, @SellingPrice, @IsSequel,
                       @SequelToBookId, @StockQuantity)",
                book);
        }

        public void UpdateBook(Book book)
        {
            if (!_authService.IsAdmin())
                throw new Exception("Тільки адміністратор може редагувати книги");

            using var connection = _context.CreateConnection();

            connection.Execute(@"
                UPDATE books SET 
                    Title = @Title,
                    AuthorName = @AuthorName,
                    PublisherName = @PublisherName,
                    PageCount = @PageCount,
                    Genre = @Genre,
                    PublicationYear = @PublicationYear,
                    CostPrice = @CostPrice,
                    SellingPrice = @SellingPrice,
                    IsSequel = @IsSequel,
                    SequelToBookId = @SequelToBookId,
                    StockQuantity = @StockQuantity
                WHERE Id = @Id",
                book);
        }

        public void DeleteBook(Guid id)
        {
            if (!_authService.IsAdmin())
                throw new Exception("Тільки адміністратор може видаляти книги");

            using var connection = _context.CreateConnection();
            connection.Execute("DELETE FROM books WHERE Id = @Id", new { Id = id });
        }

        public void SellBook(Guid bookId, int quantity)
        {
            if (!_authService.IsAuthenticated())
                throw new Exception("Необхідно увійти в систему");

            using var connection = _context.CreateConnection();

            var book = GetBookById(bookId);
            if (book == null) throw new Exception("Книга не знайдена");
            if (book.StockQuantity < quantity) throw new Exception("Недостатньо книг на складі");

            connection.Execute(
                "UPDATE books SET StockQuantity = StockQuantity - @Quantity WHERE Id = @Id",
                new { Quantity = quantity, Id = bookId });
        }

        public void WriteOffBook(Guid bookId, int quantity)
        {
            if (!_authService.IsAdmin())
                throw new Exception("Тільки адміністратор може списувати книги");

            using var connection = _context.CreateConnection();

            var book = GetBookById(bookId);
            if (book == null) throw new Exception("Книга не знайдена");
            if (book.StockQuantity < quantity) throw new Exception("Недостатньо книг для списання");

            connection.Execute(
                "UPDATE books SET StockQuantity = StockQuantity - @Quantity WHERE Id = @Id",
                new { Quantity = quantity, Id = bookId });
        }
    }
}