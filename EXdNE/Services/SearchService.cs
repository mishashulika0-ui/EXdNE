using Dapper;
using EXdNE.Data;
using EXdNE.Entities;

namespace EXdNE.Services
{
    public class SearchService
    {
        private readonly DataContext _context;

        public SearchService(DataContext context)
        {
            _context = context;
        }

        public List<Book> SearchByTitle(string title)
        {
            using var connection = _context.CreateConnection();
            return connection.Query<Book>(
                "SELECT * FROM books WHERE Title LIKE @Title",
                new { Title = $"%{title}%" }).ToList();
        }

        public List<Book> SearchByAuthor(string authorName)
        {
            using var connection = _context.CreateConnection();
            return connection.Query<Book>(
                "SELECT * FROM books WHERE AuthorName LIKE @AuthorName",
                new { AuthorName = $"%{authorName}%" }).ToList();
        }

        public List<Book> SearchByGenre(string genre)
        {
            using var connection = _context.CreateConnection();
            return connection.Query<Book>(
                "SELECT * FROM books WHERE Genre LIKE @Genre",
                new { Genre = $"%{genre}%" }).ToList();
        }
    }
}