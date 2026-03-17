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
            Console.WriteLine("КНИГАРНЯ");
            Console.WriteLine("1. Увійти");
            Console.WriteLine("2. Зареєструватися");
            Console.WriteLine("3. Вийти");
            Console.Write("Ваш вибір: ");

            var choice = Console.ReadLine();

            switch (choice)
            {
                case "1": Login(); break;
                case "2": Register(); break;
                case "3": Environment.Exit(0); break;
            }
        }

        static void Login()
        {
            Console.WriteLine("ВХІД");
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
            Console.WriteLine("РЕЄСТРАЦІЯ");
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

                    Console.WriteLine("Реєстрація успішна Тепер ви можете увійти");
                }
            }
        }

        static void ShowMainMenu()
        {
            Console.WriteLine($"КНИГАРНЯ - Користувач: {currentUserRole}");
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
            Console.WriteLine("11. Сисати книгу");
            Console.WriteLine("12. Статистика");
            Console.WriteLine("13. Користувачі");
            Console.WriteLine("14. Акції");
            Console.WriteLine("15. Резервації");
            Console.WriteLine("16. Вийти");
            Console.Write("Ваш вибір: ");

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
                case "11": OffBook(); break;
                case "12": ShowStatistics(); break;
                case "13": ShowUsers(); break;
                case "14": ShowPromotionsMenu(); break;
                case "15": ShowReservationsMenu(); break;
                case "16": Logout(); break;
                default:
                    Console.WriteLine("Невірний вибір");
                    break;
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
            Console.WriteLine("==================");

            if (books.Count == 0)
            {
                Console.WriteLine("В базі даних немає книг");
            }
            else
            {
                foreach (var book in books)
                {
                    decimal price = book.SellingPrice;
                    string promotionInfo = "";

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
                            promotionInfo = $" (Акція: -{promotion.DiscountPercentage}%)";
                        }
                    }

                    Console.WriteLine($"ID: {book.Id}");
                    Console.WriteLine($"Назва: {book.Title}");
                    Console.WriteLine($"Автор: {book.AuthorName}");
                    Console.WriteLine($"Жанр: {book.Genre}");
                    Console.WriteLine($"Ціна: {price} грн{promotionInfo}");
                    Console.WriteLine($"В наявності: {book.StockQuantity}");
                    Console.WriteLine("-------------------");
                }
            }
        }

        static void SearchBooks()
        {
            Console.Clear();
            Console.WriteLine("ПОШУК КНИГ");
            Console.WriteLine("1. За назвою");
            Console.WriteLine("2. За автором");
            Console.WriteLine("3. За жанром");
            Console.Write("Ваш вибір: ");

            var choice = Console.ReadLine();
            Console.Write("Введіть текст для пошуку: ");
            var searchText = Console.ReadLine();

            List<Book> results = new List<Book>();

            switch (choice)
            {
                case "1":
                    results = searchService.SearchByTitle(searchText);
                    Console.WriteLine($"\nПошук за назвою: '{searchText}'");
                    break;
                case "2":
                    results = searchService.SearchByAuthor(searchText);
                    Console.WriteLine($"\nПошук за автором: '{searchText}'");
                    break;
                case "3":
                    results = searchService.SearchByGenre(searchText);
                    Console.WriteLine($"\nПошук за жанром: '{searchText}'");
                    break;
                default:
                    Console.WriteLine("Невірний вибір");
                    return;
            }

            Console.WriteLine($"Знайдено книг: {results.Count}");
            Console.WriteLine("==================");

            if (results.Count == 0)
            {
                Console.WriteLine("Нічого не знайдено");
            }
            else
            {
                foreach (var book in results)
                {
                    Console.WriteLine($"ID: {book.Id}");
                    Console.WriteLine($"Назва: {book.Title}");
                    Console.WriteLine($"Автор: {book.AuthorName}");
                    Console.WriteLine($"Жанр: {book.Genre}");
                    Console.WriteLine($"Ціна: {book.SellingPrice} грн");
                    Console.WriteLine($"В наявності: {book.StockQuantity}");
                    Console.WriteLine("-------------------");
                }
            }
        }

        static void ShowNewArrivals()
        {
            Console.Clear();
            Console.Write("Виберіть період \n1. День\n2. Тиждень\n3. Місяць\n4. Рік): ");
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

                Console.Clear();
                Console.WriteLine($"НОВИНКИ (з {fromDate:dd.MM.yyyy})");
                Console.WriteLine("==================");

                if (books.Count == 0)
                {
                    Console.WriteLine("Новинок не знайдено за цей період");
                }
                else
                {
                    foreach (var book in books)
                    {
                        Console.WriteLine($"Назва: {book.Title}");
                        Console.WriteLine($"Автор: {book.AuthorName}");
                        Console.WriteLine($"Дата додавання: {book.CreatedAt:dd.MM.yyyy}");
                        Console.WriteLine("-------------------");
                    }
                }
            }
        }

        static void ShowPopularBooks()
        {
            Console.Clear();
            Console.Write("Виберіть період (1-день, 2-тиждень, 3-місяць, 4-рік): ");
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

                Console.Clear();
                Console.WriteLine($"НАЙПОПУЛЯРНІШІ КНИГИ ЗА {periodName}");
                Console.WriteLine("==================");

                if (popularBooks.Count == 0)
                {
                    Console.WriteLine("Немає даних про продажі за цей період");
                }
                else
                {
                    int i = 1;
                    foreach (var book in popularBooks)
                    {
                        if (book.TotalSold > 0)
                        {
                            Console.WriteLine($"{i++}. {book.Title} - {book.AuthorName}");
                            Console.WriteLine($"   Продано: {book.TotalSold} шт.");
                            Console.WriteLine("-------------------");
                        }
                    }
                }
            }
        }

        static void ShowPopularAuthors()
        {
            Console.Clear();
            Console.Write("Виберіть період (1-день, 2-тиждень, 3-місяць, 4-рік): ");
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

                Console.Clear();
                Console.WriteLine($"НАЙПОПУЛЯРНІШІ АВТОРИ ЗА {periodName}");
                Console.WriteLine("==================");

                if (popularAuthors.Count == 0)
                {
                    Console.WriteLine("Немає даних про продажі за цей період");
                }
                else
                {
                    int i = 1;
                    foreach (var author in popularAuthors)
                    {
                        if (author.TotalSold > 0)
                        {
                            Console.WriteLine($"{i++}. {author.AuthorName}");
                            Console.WriteLine($"   Продано книг: {author.TotalSold} шт.");
                            Console.WriteLine($"   Різних книг: {author.BooksCount}");
                            Console.WriteLine("-------------------");
                        }
                    }
                }
            }
        }

        static void ShowPopularGenres()
        {
            Console.Clear();
            Console.Write("Виберіть період (1-день, 2-тиждень, 3-місяць, 4-рік): ");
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

                Console.Clear();
                Console.WriteLine($"НАЙПОПУЛЯРНІШІ ЖАНРИ ЗА {periodName}");
                Console.WriteLine("==================");

                if (popularGenres.Count == 0)
                {
                    Console.WriteLine("Немає даних про продажі за цей період");
                }
                else
                {
                    int i = 1;
                    foreach (var genre in popularGenres)
                    {
                        if (genre.TotalSold > 0)
                        {
                            Console.WriteLine($"{i++}. {genre.Genre}");
                            Console.WriteLine($"   Продано книг: {genre.TotalSold} шт.");
                            Console.WriteLine($"   Різних книг: {genre.BooksCount}");
                            Console.WriteLine("-------------------");
                        }
                    }
                }
            }
        }

        static void AddBook()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Доступ заборонено! Потрібні права адміністратора");
                return;
            }

            Console.Clear();
            Console.WriteLine("ДОДАВАННЯ КНИГИ");

            Console.Write("Назва: ");
            var title = Console.ReadLine();

            Console.Write("Автор: ");
            var author = Console.ReadLine();

            Console.Write("Видавництво: ");
            var publisher = Console.ReadLine();

            Console.Write("Кількість сторінок: ");
            int.TryParse(Console.ReadLine(), out int pageCount);

            Console.Write("Жанр: ");
            var genre = Console.ReadLine();

            Console.Write("Рік видання: ");
            int.TryParse(Console.ReadLine(), out int year);

            Console.Write("Собівартість: ");
            decimal.TryParse(Console.ReadLine(), out decimal cost);

            Console.Write("Ціна продажу: ");
            decimal.TryParse(Console.ReadLine(), out decimal price);

            Console.Write("Кількість на складі: ");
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
                Console.WriteLine("Доступ заборонено! Потрібні права адміністратора");
                return;
            }

            Console.Clear();
            ShowAllBooks();

            Console.Write("Введіть ID книги для редагування: ");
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
                    Console.Write($"Нова назва (залиште порожнім щоб не змінювати): ");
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
                Console.WriteLine("Доступ заборонено! Потрібні права адміністратора");
                return;
            }

            Console.Clear();
            ShowAllBooks();

            Console.Write("Введіть ID книги для видалення: ");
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
            Console.Clear();
            ShowAllBooks();

            Console.Write("Введіть ID книги для продажу: ");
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

        static void OffBook()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Доступ заборонено! Потрібні права адміністратора");
                return;
            }

            Console.Clear();
            ShowAllBooks();

            Console.Write("Введіть ID книги для списання: ");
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
                Console.WriteLine("==================");

                var totalBooks = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM books");
                Console.WriteLine($"Всього книг: {totalBooks}");

                var totalStock = connection.ExecuteScalar<int>("SELECT ISNULL(SUM(StockQuantity), 0) FROM books");
                Console.WriteLine($"Всього книг на складі: {totalStock} шт");

                var totalValue = connection.ExecuteScalar<decimal>("SELECT ISNULL(SUM(StockQuantity * SellingPrice), 0) FROM books");
                Console.WriteLine($"Загальна вартість: {totalValue} грн");

                var totalSales = connection.ExecuteScalar<int>("SELECT ISNULL(SUM(Quantity), 0) FROM sales");
                Console.WriteLine($"Всього продано: {totalSales} шт");

                var totalReservations = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM reservations WHERE IsPickedUp = 0 AND ExpiryDate >= GETDATE()");
                Console.WriteLine($"Активних резервацій: {totalReservations}");

                var activePromotions = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM promotions WHERE IsActive = 1 AND EndDate >= GETDATE()");
                Console.WriteLine($"Активних акцій: {activePromotions}");

                Console.WriteLine("\nКількість за жанрами:");
                var genreStats = connection.Query("SELECT Genre, COUNT(*) as Count FROM books GROUP BY Genre").ToList();
                foreach (var stat in genreStats)
                {
                    Console.WriteLine($"  {stat.Genre}: {stat.Count} книг");
                }

                var avgPrice = connection.ExecuteScalar<decimal>("SELECT ISNULL(AVG(SellingPrice), 0) FROM books");
                Console.WriteLine($"\nСередня ціна книги: {Math.Round(avgPrice, 2)} грн");
            }
        }

        static void ShowUsers()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Доступ заборонено! Потрібні права адміністратора");
                return;
            }

            Console.Clear();
            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var users = connection.Query("SELECT * FROM users").ToList();

                Console.WriteLine("КОРИСТУВАЧІ");
                Console.WriteLine("==================");

                if (users.Count == 0)
                {
                    Console.WriteLine("В базі даних немає користувачів");
                }
                else
                {
                    foreach (var user in users)
                    {
                        Console.WriteLine($"Логін: {user.Username}");
                        Console.WriteLine($"Роль: {user.Role}");
                        Console.WriteLine("-------------------");
                    }
                }
            }
        }

        static void ShowPromotionsMenu()
        {
            Console.Clear();
            Console.WriteLine("АКЦІЇ");
            Console.WriteLine("1. Додати акцію на книгу");
            Console.WriteLine("2. Додати акцію на жанр");
            Console.WriteLine("3. Список активних акцій");
            Console.WriteLine("4. Деактивувати акцію");
            Console.WriteLine("0. Назад");
            Console.Write("Ваш вибір: ");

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
                Console.WriteLine("Доступ заборонено! Потрібні права адміністратора");
                return;
            }

            Console.Clear();
            ShowAllBooks();

            Console.Write("Введіть ID книги: ");
            if (!Guid.TryParse(Console.ReadLine(), out Guid bookId))
            {
                Console.WriteLine("Невірний ID!");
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

                Console.Write("Відсоток знижки: ");
                if (!int.TryParse(Console.ReadLine(), out int discount) || discount < 1 || discount > 99)
                {
                    Console.WriteLine("Невірний відсоток! (1-99)");
                    return;
                }

                Console.Write("Кількість днів акції: ");
                if (!int.TryParse(Console.ReadLine(), out int days) || days < 1)
                {
                    Console.WriteLine("Невірна кількість днів");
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

                Console.WriteLine($"Акцію додано! Нова ціна: {book.SellingPrice * (100 - discount) / 100} грн");
                Console.WriteLine($"Дійсна до: {promotion.EndDate:dd.MM.yyyy}");
            }
        }

        static void AddGenrePromotion()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Доступ заборонено! Потрібні права адміністратора");
                return;
            }

            Console.Clear();
            Console.WriteLine("ЖАНРИ:");
            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var genres = connection.Query("SELECT DISTINCT Genre FROM books").ToList();
                foreach (var g in genres)
                {
                    Console.WriteLine($"- {g.Genre}");
                }
            }

            Console.Write("Введіть назву жанру: ");
            var genreName = Console.ReadLine();

            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var books = connection.Query("SELECT * FROM books WHERE Genre = @Genre", new { Genre = genreName }).ToList();

                if (books.Count == 0)
                {
                    Console.WriteLine("Книг цього жанру не знайдено");
                    return;
                }

                Console.Write("Відсоток знижки: ");
                if (!int.TryParse(Console.ReadLine(), out int discount) || discount < 1 || discount > 99)
                {
                    Console.WriteLine("Невірний відсоток! (1-99)");
                    return;
                }

                Console.Write("Кількість днів акції: ");
                if (!int.TryParse(Console.ReadLine(), out int days) || days < 1)
                {
                    Console.WriteLine("Невірна кількість днів");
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

                Console.WriteLine($"Акцію додано на жанр '{genreName}'! Знижка {discount}% на {books.Count} книг");
                Console.WriteLine($"Дійсна до: {promotion.EndDate:dd.MM.yyyy}");
            }
        }

        static void ShowActivePromotions()
        {
            Console.Clear();
            using (IDbConnection connection = new SqlConnection(connectionString))
            {
                var promotions = connection.Query(@"
                    SELECT p.*, 
                           b.Title as BookTitle 
                    FROM promotions p
                    LEFT JOIN books b ON p.BookId = b.Id
                    WHERE p.IsActive = 1 AND p.EndDate >= GETDATE()
                    ORDER BY p.EndDate").ToList();

                Console.WriteLine("АКТИВНІ АКЦІЇ");
                Console.WriteLine("==================");

                if (promotions.Count == 0)
                {
                    Console.WriteLine("Немає активних акцій");
                }
                else
                {
                    foreach (var p in promotions)
                    {
                        Console.WriteLine($"Назва: {p.Name}");
                        Console.WriteLine($"Знижка: {p.DiscountPercentage}%");
                        if (p.BookTitle != null)
                            Console.WriteLine($"Книга: {p.BookTitle}");
                        if (p.Genre != null)
                            Console.WriteLine($"Жанр: {p.Genre}");
                        Console.WriteLine($"Дійсна до: {p.EndDate:dd.MM.yyyy}");
                        Console.WriteLine($"ID: {p.Id}");
                        Console.WriteLine("-------------------");
                    }
                }
            }
        }

        static void DeactivatePromotion()
        {
            if (currentUserRole != "Admin")
            {
                Console.WriteLine("Доступ заборонено! Потрібні права адміністратора");
                return;
            }

            ShowActivePromotions();

            Console.Write("Введіть ID акції для деактивації: ");
            if (!Guid.TryParse(Console.ReadLine(), out Guid promotionId))
            {
                Console.WriteLine("Невірний ID!");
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
            Console.WriteLine("РЕЗЕРВАЦІЇ");
            Console.WriteLine("1. Зарезервувати книгу");
            Console.WriteLine("2. Забрати резерв");
            Console.WriteLine("3. Список активних резервацій");
            Console.WriteLine("0. Назад");
            Console.Write("Ваш вибір: ");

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
                Console.WriteLine("Тільки адмін може створювати резервації");
                return;
            }

            Console.Clear();
            ShowAllBooks();

            Console.Write("Введіть ID книги для резерву: ");
            if (!Guid.TryParse(Console.ReadLine(), out Guid bookId))
            {
                Console.WriteLine("Невірний ID!");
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

                Console.Write("Введіть логін користувача: ");
                var username = Console.ReadLine();

                var user = connection.QueryFirstOrDefault("SELECT * FROM users WHERE Username = @Username", new { Username = username });
                if (user == null)
                {
                    Console.WriteLine("Користувача з таким логіном не знайдено");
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
                    Console.WriteLine("Недостатньо книг на складі");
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

                Console.WriteLine($"Книгу '{book.Title}' зарезервовано для {customerName} в кількості {quantity} шт");
                Console.WriteLine($"Резерв дійсний до: {reservation.ExpiryDate:dd.MM.yyyy}");
            }
        }

        static void PickupReservation()
        {
            Console.Clear();
            ShowActiveReservations();

            Console.Write("Введіть ID резервації для видачі: ");
            if (!Guid.TryParse(Console.ReadLine(), out Guid reservationId))
            {
                Console.WriteLine("Невірний ID!");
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
                        Console.WriteLine("Резервацію не знайдено або термін минув");
                        return;
                    }

                    if (reservation.StockQuantity < reservation.Quantity)
                    {
                        Console.WriteLine("Недостатньо книг на складі");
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
                    Console.WriteLine($"Книгу видано покупцю {reservation.CustomerName}");
                }
                catch
                {
                    transaction.Rollback();
                    Console.WriteLine("Помилка при видачі резерву");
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
                Console.WriteLine("==================");

                if (reservations.Count == 0)
                {
                    Console.WriteLine("Немає активних резервацій");
                }
                else
                {
                    foreach (var r in reservations)
                    {
                        Console.WriteLine($"ID: {r.Id}");
                        Console.WriteLine($"Книга: {r.BookTitle}");
                        Console.WriteLine($"Покупець: {r.CustomerName}");
                        Console.WriteLine($"Кількість: {r.Quantity}");
                        Console.WriteLine($"Резерв до: {r.ExpiryDate:dd.MM.yyyy}");
                        Console.WriteLine("-------------------");
                    }
                }
            }
        }
    }
}