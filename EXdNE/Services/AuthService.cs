using Dapper;
using EXdNE.Data;
using EXdNE.Entities;

namespace EXdNE.Services
{
    public class AuthService
    {
        private readonly DataContext _context;
        private User? _currentUser;

        public AuthService(DataContext context)
        {
            _context = context;
        }

        public User? CurrentUser => _currentUser;

        public bool Login(string username, string password)
        {
            using var connection = _context.CreateConnection();

            var user = connection.QueryFirstOrDefault<User>(
                "SELECT * FROM users WHERE Username = @Username AND Password = @Password",
                new { Username = username, Password = password });

            if (user != null)
            {
                _currentUser = user;
                return true;
            }

            return false;
        }

        public void Logout()
        {
            _currentUser = null;
        }

        public bool IsAuthenticated()
        {
            return _currentUser != null;
        }

        public bool IsAdmin()
        {
            return _currentUser != null && _currentUser.Role == "Admin";
        }
    }
}