using Dapper;
using EXdNE.Data;
using EXdNE.Data.Entities;
using EXdNE.Entities;
using EXdNE.Services;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EXdNE
{
    public class Program
    {
        static string connectionString = @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=D:\repos\EXdNE\EXdNE\BookstoreDB.mdf;Integrated Security=True;";
        static Guid? currentUserId = null;
        static string? currentUserRole = null;
        static DataContext? dataContext;
        static AuthService? authService;
        static BookService? bookService;
        static SearchService? searchService;

        public static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            dataContext = new DataContext();
            authService = new AuthService(dataContext);
            bookService = new BookService(dataContext, authService);
            searchService = new SearchService(dataContext);

            while (true)
            {
                if (currentUserId == null)
                {
                    ShowAuthMenu();
                }
                else
                {
                    ShowMainMenu();
                }
            }
        }

        static void ShowAuthMenu()
        {
            Console.WriteLine("1. Увійти");
            Console.WriteLine("2. Зареєструватися");
            Console.Write("Вибір: ");

            var choice = Console.ReadLine();

            switch (choice)
            {
                case "1": Login(); break;
                case "2": Register(); break;
            }
        }

        static void Login()
        {
            Console.Write("Логін: ");
            var username = Console.ReadLine();
            Console.Write("Пароль: ");
            var password = Console.ReadLine();

            if (authService.Login(username ?? "", password ?? ""))
            {
                currentUserId = authService.CurrentUser?.Id;
                currentUserRole = authService.CurrentUser?.Role;
                Console.WriteLine("Вхід успішний");
            }
            else
            {
                Console.WriteLine("Невірний логін або пароль");
            }
        }

        static void Register()
        {
            Console.Write("Логін: ");
            var username = Console.ReadLine();
            Console.Write("Пароль: ");
            var password = Console.ReadLine();

            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var existingUser = connection.QueryFirstOrDefault("SELECT * FROM users WHERE Username = @Username",
                    new { Username = username });

                if (existingUser != null)
                {
                    Console.WriteLine("Користувач з таким логіном вже існує");
                }
                else
                {
                    connection.Execute(
                        "INSERT INTO users(Id, Username, Password, Role) VALUES(@Id, @Username, @Password, @Role)",
                        new { Id = Guid.NewGuid(), Username = username, Password = password, Role = "User" });

                    Console.WriteLine("Реєстрація успішна");
                }
            }
        }

        static void ShowMainMenu()
        {
            Console.WriteLine($"Користувач: {currentUserRole}");
            Console.WriteLine("1. Всі книги");
            Console.WriteLine("2. Пошук книг");
            Console.WriteLine("3. Новинки");
            Console.WriteLine("4. Найпопулярніші книги");
            Console.WriteLine("5. Найпопулярніші автори");
            Console.WriteLine("6. Найпопулярніші жанри");
            Console.WriteLine("7. Додати книгу");
            Console.WriteLine("8. Редагувати книгу");
            Console.WriteLine("9. Видалити книгу");
            Console.WriteLine("10. Продати книгу");
            Console.WriteLine("11. Списати книгу");
            Console.WriteLine("12. Статистика");
            Console.WriteLine("13. Користувачі");
            Console.WriteLine("14. Акції");
            Console.WriteLine("15. Резервації");
            Console.WriteLine("16. Вийти");
            Console.Write("Вибір: ");

            var choice = Console.ReadLine();

            switch (choice)
            {
                case "1": ShowAllBooks(); break;
                case "2": SearchBooks(); break;
                case "3": ShowNewArrivals(); break;
                case "4": ShowPopularBooks(); break;
                case "5": ShowPopularAuthors(); break;
                case "6": ShowPopularGenres(); break;
                case "7": AddBook(); break;
                case "8": EditBook(); break;
                case "9": DeleteBook(); break;
                case "10": SellBook(); break;
                case "11": WriteOffBook(); break;
                case "12": ShowStatistics(); break;
                case "13": ShowUsers(); break;
                case "14": ShowPromotionsMenu(); break;
                case "15": ShowReservationsMenu(); break;
                case "16": Logout(); break;
                default: Console.WriteLine("Невірний вибір"); break;
            }
        }

        static void Logout()
        {
            currentUserId = null;
            currentUserRole = null;
            authService.Logout();
        }

        static void ShowAllBooks()
        {
            Console.Clear();
            var books = bookService.GetAllBooks();

            Console.WriteLine("ВСІ КНИГИ");

            if (books.Count == 0)
            {
                Console.WriteLine("Немає книг");
            }
            else
            {
                foreach (var book in books)
                {
                    decimal price = book.SellingPrice;

                    using (IDbConnection connection = new SqlConnection(connectionString))
                    {
                        var promotion = connection.QueryFirstOrDefault(@"
                            SELECT * FROM promotions 
                            WHERE (BookId = @BookId OR Genre = @Genre) 
                            AND IsActive = 1 
                            AND StartDate <= GETDATE() 
                            AND EndDate >= GETDATE()",
                            new { BookId = book.Id, Genre = book.Genre });

                        if (promotion != null)
                        {
                            price = book.SellingPrice * (100 - promotion.DiscountPercentage) / 100;
                        }
                    }

                    Console.WriteLine($"ID: {book.Id}");
                    Console.WriteLine($"Назва: {book.Title}");
                    Console.WriteLine($"Автор: {book.AuthorName}");
                    Console.WriteLine($"Жанр: {book.Genre}");
                    Console.WriteLine($"Ціна: {price} грн");
                    Console.WriteLine($"В наявності: {book.StockQuantity}");
                    Console.WriteLine("---");
                }
            }
        }

        static void SearchBooks()
        {
            Console.Clear();
            Console.WriteLine("1. За назвою");
            Console.WriteLine("2. За автором");
            Console.WriteLine("3. За жанром");
            Console.Write("Вибір: ");

            var choice = Console.ReadLine();
            Console.Write("Текст для пошуку: ");
            var searchText = Console.ReadLine();

            List<Book> results = new List<Book>();

            switch (choice)
            {
                case "1": results = searchService.SearchByTitle(searchText); break;
                case "2": results = searchService.SearchByAuthor(searchText); break;
                case "3": results = searchService.SearchByGenre(searchText); break;
                default: Console.WriteLine("Невірний вибір"); return;
            }

            Console.WriteLine($"Знайдено книг: {results.Count}");

            foreach (var book in results)
            {
                Console.WriteLine($"ID: {book.Id}");
                Console.WriteLine($"Назва: {book.Title}");
                Console.WriteLine($"Автор: {book.AuthorName}");
                Console.WriteLine($"Жанр: {book.Genre}");
                Console.WriteLine($"Ціна: {book.SellingPrice} грн");
                Console.WriteLine($"В наявності: {book.StockQuantity}");
                Console.WriteLine("---");
            }
        }

        static void ShowNewArrivals()
        {
            Console.Clear();
            Console.WriteLine("1. День");
            Console.WriteLine("2. Тиждень");
            Console.WriteLine("3. Місяць");
            Console.WriteLine("4. Рік");
            Console.Write("Виберіть період: ");
            var period = Console.ReadLine();

            DateTime fromDate = DateTime.Now;
            switch (period)
            {
                case "1": fromDate = DateTime.Now.AddDays(-1); break;
                case "2": fromDate = DateTime.Now.AddDays(-7); break;
                case "3": fromDate = DateTime.Now.AddMonths(-1); break;
                case "4": fromDate = DateTime.Now.AddYears(-1); break;
                default: fromDate = DateTime.Now.AddMonths(-1); break;
            }

            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var books = connection.Query(
                    "SELECT * FROM books WHERE CreatedAt >= @FromDate ORDER BY CreatedAt DESC",
                    new { FromDate = fromDate }).ToList();

                Console.WriteLine($"НОВИНКИ з {fromDate:dd.MM.yyyy}");

                foreach (var book in books)
                {
                    Console.WriteLine($"{book.Title} - {book.AuthorName} - {book.CreatedAt:dd.MM.yyyy}");
                }
            }
        }

        static void ShowPopularBooks()
        {
            Console.Clear();
            Console.WriteLine("1. День");
            Console.WriteLine("2. Тиждень");
            Console.WriteLine("3. Місяць");
            Console.WriteLine("4. Рік");
            Console.Write("Виберіть період: ");
            var period = Console.ReadLine();

            DateTime fromDate = DateTime.Now;
            string periodName = "";
            switch (period)
            {
                case "1": fromDate = DateTime.Now.AddDays(-1); periodName = "ДЕНЬ"; break;
                case "2": fromDate = DateTime.Now.AddDays(-7); periodName = "ТИЖДЕНЬ"; break;
                case "3": fromDate = DateTime.Now.AddMonths(-1); periodName = "МІСЯЦЬ"; break;
                case "4": fromDate = DateTime.Now.AddYears(-1); periodName = "РІК"; break;
                default: fromDate = DateTime.Now.AddMonths(-1); periodName = "МІСЯЦЬ"; break;
            }

            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var popularBooks = connection.Query(@"
                    SELECT TOP 10 
                        b.Title, 
                        b.AuthorName,
                        ISNULL(SUM(s.Quantity), 0) as TotalSold
                    FROM books b
                    LEFT JOIN sales s ON b.Id = s.BookId AND s.SaleDate >= @FromDate
                    GROUP BY b.Title, b.AuthorName
                    ORDER BY TotalSold DESC",
                    new { FromDate = fromDate }).ToList();

                Console.WriteLine($"ПОПУЛЯРНІ КНИГИ ЗА {periodName}");

                int i = 1;
                foreach (var book in popularBooks)
                {
                    if (book.TotalSold > 0)
                    {
                        Console.WriteLine($"{i++}. {book.Title} - {book.AuthorName} - продано {book.TotalSold}");
                    }
                }
            }
        }

        static void ShowPopularAuthors()
        {
            Console.Clear();
            Console.WriteLine("1. День");
            Console.WriteLine("2. Тиждень");
            Console.WriteLine("3. Місяць");
            Console.WriteLine("4. Рік");
            Console.Write("Виберіть період: ");
            var period = Console.ReadLine();

            DateTime fromDate = DateTime.Now;
            string periodName = "";
            switch (period)
            {
                case "1": fromDate = DateTime.Now.AddDays(-1); periodName = "ДЕНЬ"; break;
                case "2": fromDate = DateTime.Now.AddDays(-7); periodName = "ТИЖДЕНЬ"; break;
                case "3": fromDate = DateTime.Now.AddMonths(-1); periodName = "МІСЯЦЬ"; break;
                case "4": fromDate = DateTime.Now.AddYears(-1); periodName = "РІК"; break;
                default: fromDate = DateTime.Now.AddMonths(-1); periodName = "МІСЯЦЬ"; break;
            }

            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var popularAuthors = connection.Query(@"
                    SELECT TOP 10 
                        b.AuthorName,
                        COUNT(DISTINCT b.Id) as BooksCount,
                        ISNULL(SUM(s.Quantity), 0) as TotalSold
                    FROM books b
                    LEFT JOIN sales s ON b.Id = s.BookId AND s.SaleDate >= @FromDate
                    GROUP BY b.AuthorName
                    ORDER BY TotalSold DESC",
                    new { FromDate = fromDate }).ToList();

                Console.WriteLine($"ПОПУЛЯРНІ АВТОРИ ЗА {periodName}");

                int i = 1;
                foreach (var author in popularAuthors)
                {
                    if (author.TotalSold > 0)
                    {
                        Console.WriteLine($"{i++}. {author.AuthorName} - продано {author.TotalSold} книг");
                    }
                }
            }
        }

        static void ShowPopularGenres()
        {
            Console.Clear();
            Console.WriteLine("1. День");
            Console.WriteLine("2. Тиждень");
            Console.WriteLine("3. Місяць");
            Console.WriteLine("4. Рік");
            Console.Write("Виберіть період: ");
            var period = Console.ReadLine();

            DateTime fromDate = DateTime.Now;
            string periodName = "";
            switch (period)
            {
                case "1": fromDate = DateTime.Now.AddDays(-1); periodName = "ДЕНЬ"; break;
                case "2": fromDate = DateTime.Now.AddDays(-7); periodName = "ТИЖДЕНЬ"; break;
                case "3": fromDate = DateTime.Now.AddMonths(-1); periodName = "МІСЯЦЬ"; break;
                case "4": fromDate = DateTime.Now.AddYears(-1); periodName = "РІК"; break;
                default: fromDate = DateTime.Now.AddMonths(-1); periodName = "МІСЯЦЬ"; break;
            }

            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var popularGenres = connection.Query(@"
                    SELECT TOP 10 
                        b.Genre,
                        COUNT(DISTINCT b.Id) as BooksCount,
                        ISNULL(SUM(s.Quantity), 0) as TotalSold
                    FROM books b
                    LEFT JOIN sales s ON b.Id = s.BookId AND s.SaleDate >= @FromDate
                    GROUP BY b.Genre
                    ORDER BY TotalSold DESC",
                    new { FromDate = fromDate }).ToList();

                Console.WriteLine($"ПОПУЛЯРНІ ЖАНРИ ЗА {periodName}");

                int i = 1;
                foreach (var genre in popularGenres)
                {
                    if (genre.TotalSold > 0)
                    {
                        Console.WriteLine($"{i++}. {genre.Genre} - продано {genre.TotalSold} книг");
                    }
                }
            }
        }

        static void AddBook()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Доступ заборонено");
                return;
            }

            Console.Clear();
            Console.Write("Назва: ");
            var title = Console.ReadLine();
            Console.Write("Автор: ");
            var author = Console.ReadLine();
            Console.Write("Видавництво: ");
            var publisher = Console.ReadLine();
            Console.Write("Сторінок: ");
            int.TryParse(Console.ReadLine(), out int pageCount);
            Console.Write("Жанр: ");
            var genre = Console.ReadLine();
            Console.Write("Рік: ");
            int.TryParse(Console.ReadLine(), out int year);
            Console.Write("Собівартість: ");
            decimal.TryParse(Console.ReadLine(), out decimal cost);
            Console.Write("Ціна: ");
            decimal.TryParse(Console.ReadLine(), out decimal price);
            Console.Write("Кількість: ");
            int.TryParse(Console.ReadLine(), out int quantity);

            var book = new Book
            {
                Title = title,
                AuthorName = author,
                PublisherName = publisher,
                PageCount = pageCount,
                Genre = genre,
                PublicationYear = year,
                CostPrice = cost,
                SellingPrice = price,
                IsSequel = false,
                StockQuantity = quantity
            };

            try
            {
                bookService.AddBook(book);
                Console.WriteLine("Книгу додано");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка: {ex.Message}");
            }
        }

        static void EditBook()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Доступ заборонено");
                return;
            }

            ShowAllBooks();
            Console.Write("ID книги: ");
            if (Guid.TryParse(Console.ReadLine(), out Guid id))
            {
                var book = bookService.GetBookById(id);
                if (book == null)
                {
                    Console.WriteLine("Книгу не знайдено");
                }
                else
                {
                    Console.WriteLine($"Редагування: {book.Title}");
                    Console.Write($"Нова назва: ");
                    var title = Console.ReadLine();
                    if (!string.IsNullOrWhiteSpace(title)) book.Title = title;

                    Console.Write($"Нова ціна ({book.SellingPrice}): ");
                    var priceStr = Console.ReadLine();
                    if (decimal.TryParse(priceStr, out decimal newPrice)) book.SellingPrice = newPrice;

                    try
                    {
                        bookService.UpdateBook(book);
                        Console.WriteLine("Книгу оновлено");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Помилка: {ex.Message}");
                    }
                }
            }
        }

        static void DeleteBook()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Доступ заборонено");
                return;
            }

            ShowAllBooks();
            Console.Write("ID книги: ");
            if (Guid.TryParse(Console.ReadLine(), out Guid id))
            {
                try
                {
                    bookService.DeleteBook(id);
                    Console.WriteLine("Книгу видалено");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Помилка: {ex.Message}");
                }
            }
        }

        static void SellBook()
        {
            ShowAllBooks();
            Console.Write("ID книги: ");
            if (Guid.TryParse(Console.ReadLine(), out Guid id))
            {
                Console.Write("Кількість: ");
                if (int.TryParse(Console.ReadLine(), out int quantity))
                {
                    try
                    {
                        bookService.SellBook(id, quantity);
                        Console.WriteLine($"Продано {quantity} шт.");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Помилка: {ex.Message}");
                    }
                }
            }
        }

        static void WriteOffBook()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Доступ заборонено");
                return;
            }

            ShowAllBooks();
            Console.Write("ID книги: ");
            if (Guid.TryParse(Console.ReadLine(), out Guid id))
            {
                Console.Write("Кількість: ");
                if (int.TryParse(Console.ReadLine(), out int quantity))
                {
                    try
                    {
                        bookService.WriteOffBook(id, quantity);
                        Console.WriteLine($"Списано {quantity} шт.");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Помилка: {ex.Message}");
                    }
                }
            }
        }

        static void ShowStatistics()
        {
            Console.Clear();
            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                Console.WriteLine("СТАТИСТИКА");

                var totalBooks = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM books");
                Console.WriteLine($"Всього книг: {totalBooks}");

                var totalStock = connection.ExecuteScalar<int>("SELECT ISNULL(SUM(StockQuantity), 0) FROM books");
                Console.WriteLine($"Книг на складі: {totalStock}");

                var totalValue = connection.ExecuteScalar<decimal>("SELECT ISNULL(SUM(StockQuantity * SellingPrice), 0) FROM books");
                Console.WriteLine($"Загальна вартість: {totalValue} грн");

                var totalSales = connection.ExecuteScalar<int>("SELECT ISNULL(SUM(Quantity), 0) FROM sales");
                Console.WriteLine($"Продано всього: {totalSales}");

                var totalReservations = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM reservations WHERE IsPickedUp = 0 AND ExpiryDate >= GETDATE()");
                Console.WriteLine($"Активних резервацій: {totalReservations}");

                var activePromotions = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM promotions WHERE IsActive = 1 AND EndDate >= GETDATE()");
                Console.WriteLine($"Активних акцій: {activePromotions}");

                Console.WriteLine("\nКількість за жанрами:");
                var genreStats = connection.Query("SELECT Genre, COUNT(*) as Count FROM books GROUP BY Genre").ToList();
                foreach (var stat in genreStats)
                {
                    Console.WriteLine($"  {stat.Genre}: {stat.Count}");
                }

                var avgPrice = connection.ExecuteScalar<decimal>("SELECT ISNULL(AVG(SellingPrice), 0) FROM books");
                Console.WriteLine($"Середня ціна: {Math.Round(avgPrice, 2)} грн");
            }
        }

        static void ShowUsers()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Доступ заборонено");
                return;
            }

            Console.Clear();
            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var users = connection.Query("SELECT * FROM users").ToList();
                Console.WriteLine("КОРИСТУВАЧІ");

                foreach (var user in users)
                {
                    Console.WriteLine($"{user.Username} - {user.Role}");
                }
            }
        }

        static void ShowPromotionsMenu()
        {
            Console.Clear();
            Console.WriteLine("1. Акція на книгу");
            Console.WriteLine("2. Акція на жанр");
            Console.WriteLine("3. Список акцій");
            Console.WriteLine("4. Деактивувати акцію");
            Console.WriteLine("0. Назад");
            Console.Write("Вибір: ");

            var choice = Console.ReadLine();

            switch (choice)
            {
                case "1": AddBookPromotion(); break;
                case "2": AddGenrePromotion(); break;
                case "3": ShowActivePromotions(); break;
                case "4": DeactivatePromotion(); break;
                case "0": return;
            }
        }

        static void AddBookPromotion()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Доступ заборонено");
                return;
            }

            ShowAllBooks();
            Console.Write("ID книги: ");
            if (!Guid.TryParse(Console.ReadLine(), out Guid bookId))
            {
                Console.WriteLine("Невірний ID");
                return;
            }

            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var book = connection.QueryFirstOrDefault("SELECT * FROM books WHERE Id = @Id", new { Id = bookId });
                if (book == null)
                {
                    Console.WriteLine("Книгу не знайдено");
                    return;
                }

                Console.Write("Знижка %: ");
                if (!int.TryParse(Console.ReadLine(), out int discount) || discount < 1 || discount > 99)
                {
                    Console.WriteLine("Невірний відсоток");
                    return;
                }

                Console.Write("Днів: ");
                if (!int.TryParse(Console.ReadLine(), out int days) || days < 1)
                {
                    Console.WriteLine("Невірно");
                    return;
                }

                var promotion = new Promotion
                {
                    Id = Guid.NewGuid(),
                    Name = $"Знижка {discount}% на книгу '{book.Title}'",
                    DiscountPercentage = discount,
                    StartDate = DateTime.Now,
                    EndDate = DateTime.Now.AddDays(days),
                    BookId = bookId,
                    IsActive = true
                };

                connection.Execute(@"
                    INSERT INTO promotions (Id, Name, DiscountPercentage, StartDate, EndDate, BookId, IsActive)
                    VALUES (@Id, @Name, @DiscountPercentage, @StartDate, @EndDate, @BookId, @IsActive)",
                    promotion);

                Console.WriteLine($"Акцію додано");
            }
        }

        static void AddGenrePromotion()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Доступ заборонено");
                return;
            }

            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var genres = connection.Query("SELECT DISTINCT Genre FROM books").ToList();
                foreach (var g in genres)
                {
                    Console.WriteLine(g.Genre);
                }
            }

            Console.Write("Назва жанру: ");
            var genreName = Console.ReadLine();

            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var books = connection.Query("SELECT * FROM books WHERE Genre = @Genre", new { Genre = genreName }).ToList();

                if (books.Count == 0)
                {
                    Console.WriteLine("Книг не знайдено");
                    return;
                }

                Console.Write("Знижка %: ");
                if (!int.TryParse(Console.ReadLine(), out int discount) || discount < 1 || discount > 99)
                {
                    Console.WriteLine("Невірний відсоток");
                    return;
                }

                Console.Write("Днів: ");
                if (!int.TryParse(Console.ReadLine(), out int days) || days < 1)
                {
                    Console.WriteLine("Невірно");
                    return;
                }

                var promotion = new Promotion
                {
                    Id = Guid.NewGuid(),
                    Name = $"Знижка {discount}% на жанр '{genreName}'",
                    DiscountPercentage = discount,
                    StartDate = DateTime.Now,
                    EndDate = DateTime.Now.AddDays(days),
                    Genre = genreName,
                    IsActive = true
                };

                connection.Execute(@"
                    INSERT INTO promotions (Id, Name, DiscountPercentage, StartDate, EndDate, Genre, IsActive)
                    VALUES (@Id, @Name, @DiscountPercentage, @StartDate, @EndDate, @Genre, @IsActive)",
                    promotion);

                Console.WriteLine($"Акцію додано");
            }
        }

        static void ShowActivePromotions()
        {
            Console.Clear();
            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var promotions = connection.Query(@"
                    SELECT p.*, b.Title as BookTitle 
                    FROM promotions p
                    LEFT JOIN books b ON p.BookId = b.Id
                    WHERE p.IsActive = 1 AND p.EndDate >= GETDATE()
                    ORDER BY p.EndDate").ToList();

                Console.WriteLine("АКТИВНІ АКЦІЇ");

                foreach (var p in promotions)
                {
                    Console.WriteLine($"{p.Name} - {p.DiscountPercentage}% до {p.EndDate:dd.MM.yyyy} ID:{p.Id}");
                }
            }
        }

        static void DeactivatePromotion()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Доступ заборонено");
                return;
            }

            ShowActivePromotions();
            Console.Write("ID акції: ");
            if (!Guid.TryParse(Console.ReadLine(), out Guid promotionId))
            {
                Console.WriteLine("Невірний ID");
                return;
            }

            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var result = connection.Execute(
                    "UPDATE promotions SET IsActive = 0 WHERE Id = @Id",
                    new { Id = promotionId });

                if (result > 0)
                    Console.WriteLine("Акцію деактивовано");
                else
                    Console.WriteLine("Акцію не знайдено");
            }
        }

        static void ShowReservationsMenu()
        {
            Console.Clear();
            Console.WriteLine("1. Зарезервувати книгу");
            Console.WriteLine("2. Забрати резерв");
            Console.WriteLine("3. Список резервацій");
            Console.WriteLine("0. Назад");
            Console.Write("Вибір: ");

            var choice = Console.ReadLine();

            switch (choice)
            {
                case "1": ReserveBook(); break;
                case "2": PickupReservation(); break;
                case "3": ShowActiveReservations(); break;
                case "0": return;
            }
        }

        static void ReserveBook()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Тільки адмін");
                return;
            }

            ShowAllBooks();
            Console.Write("ID книги: ");
            if (!Guid.TryParse(Console.ReadLine(), out Guid bookId))
            {
                Console.WriteLine("Невірний ID");
                return;
            }

            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var book = connection.QueryFirstOrDefault("SELECT * FROM books WHERE Id = @Id", new { Id = bookId });
                if (book == null)
                {
                    Console.WriteLine("Книгу не знайдено");
                    return;
                }

                Console.Write("Логін користувача: ");
                var username = Console.ReadLine();

                var user = connection.QueryFirstOrDefault("SELECT * FROM users WHERE Username = @Username", new { Username = username });
                if (user == null)
                {
                    Console.WriteLine("Користувача не знайдено");
                    return;
                }

                Console.Write("Ім'я покупця: ");
                var customerName = Console.ReadLine();

                Console.Write("Кількість: ");
                if (!int.TryParse(Console.ReadLine(), out int quantity) || quantity < 1)
                {
                    Console.WriteLine("Невірна кількість");
                    return;
                }

                if (book.StockQuantity < quantity)
                {
                    Console.WriteLine("Недостатньо книг");
                    return;
                }

                var reservation = new Reservation
                {
                    Id = Guid.NewGuid(),
                    BookId = bookId,
                    CustomerName = customerName,
                    Quantity = quantity,
                    ReservationDate = DateTime.Now,
                    ExpiryDate = DateTime.Now.AddDays(3),
                    IsPickedUp = false,
                    UserId = user.Id
                };

                connection.Execute(@"
                    INSERT INTO reservations (Id, BookId, CustomerName, Quantity, ReservationDate, ExpiryDate, IsPickedUp, UserId)
                    VALUES (@Id, @BookId, @CustomerName, @Quantity, @ReservationDate, @ExpiryDate, @IsPickedUp, @UserId)",
                    reservation);

                Console.WriteLine($"Книгу зарезервовано");
            }
        }

        static void PickupReservation()
        {
            ShowActiveReservations();
            Console.Write("ID резервації: ");
            if (!Guid.TryParse(Console.ReadLine(), out Guid reservationId))
            {
                Console.WriteLine("Невірний ID");
                return;
            }

            using (IDbConnection connection = new SqlConnection(connectionString))
            using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    var reservation = connection.QueryFirstOrDefault(@"
                        SELECT r.*, b.Title, b.StockQuantity 
                        FROM reservations r
                        JOIN books b ON r.BookId = b.Id
                        WHERE r.Id = @Id AND r.IsPickedUp = 0 AND r.ExpiryDate >= GETDATE()",
                        new { Id = reservationId }, transaction);

                    if (reservation == null)
                    {
                        Console.WriteLine("Резервацію не знайдено");
                        return;
                    }

                    if (reservation.StockQuantity < reservation.Quantity)
                    {
                        Console.WriteLine("Недостатньо книг");
                        return;
                    }

                    connection.Execute(
                        "UPDATE reservations SET IsPickedUp = 1 WHERE Id = @Id",
                        new { Id = reservationId }, transaction);

                    connection.Execute(
                        "UPDATE books SET StockQuantity = StockQuantity - @Quantity WHERE Id = @BookId",
                        new { Quantity = reservation.Quantity, BookId = reservation.BookId }, transaction);

                    connection.Execute(@"
                        INSERT INTO sales (Id, BookId, Quantity, SaleDate, UserId)
                        VALUES (NEWID(), @BookId, @Quantity, GETDATE(), @UserId)",
                        new { BookId = reservation.BookId, Quantity = reservation.Quantity, UserId = currentUserId }, transaction);

                    transaction.Commit();
                    Console.WriteLine("Книгу видано");
                }
                catch
                {
                    transaction.Rollback();
                    Console.WriteLine("Помилка");
                }
            }
        }

        static void ShowActiveReservations()
        {
            Console.Clear();
            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var reservations = connection.Query(@"
                    SELECT r.*, b.Title as BookTitle 
                    FROM reservations r
                    JOIN books b ON r.BookId = b.Id
                    WHERE r.IsPickedUp = 0 AND r.ExpiryDate >= GETDATE()
                    ORDER BY r.ExpiryDate", new { }).ToList();

                Console.WriteLine("АКТИВНІ РЕЗЕРВАЦІЇ");

                foreach (var r in reservations)
                {
                    Console.WriteLine($"ID:{r.Id} {r.BookTitle} - {r.CustomerName} - {r.Quantity} шт. до {r.ExpiryDate:dd.MM.yyyy}");
                }
            }
        }
    }
}