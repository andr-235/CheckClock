using CheckClock.Data;
using CheckClock.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public class AuthService : IAuthService
    {
        private readonly IDbContextFactory<CheckClockDbContext> _contextFactory;
        private readonly IUserContext _userContext;
        private readonly ILogger<AuthService>? _logger;

        public AuthService(
            IDbContextFactory<CheckClockDbContext> contextFactory,
            IUserContext userContext,
            ILogger<AuthService>? logger = null)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
            _userContext = userContext ?? throw new ArgumentNullException(nameof(userContext));
            _logger = logger;
        }

        public bool IsAuthenticated
        {
            get
            {
                // #region agent log
                try
                {
                    var currentUser = _userContext.CurrentUser;
                    var isAuth = currentUser != null;
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "C", location = "AuthService.cs:29", message = "IsAuthenticated getter", data = new { isAuthenticated = isAuth, currentUserIsNull = currentUser == null, currentUserId = currentUser?.Id.ToString() }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    return isAuth;
                }
                catch (Exception ex)
                {
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "C", location = "AuthService.cs:29", message = "Exception in IsAuthenticated getter", data = new { ex = ex.ToString(), message = ex.Message }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    return false;
                }
                // #endregion
            }
        }

        public User? CurrentUser => _userContext.CurrentUser;

        public async Task<bool> LoginAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                _logger?.LogWarning("Попытка входа с пустым именем пользователя");
                return false;
            }

            if (string.IsNullOrWhiteSpace(password) && username != "Default")
            {
                _logger?.LogWarning("Попытка входа с пустым паролем");
                return false;
            }

            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();
                var user = await context.Users
                    .FirstOrDefaultAsync(u => u.Username == username);

                if (user == null)
                {
                    _logger?.LogWarning("Пользователь не найден: {Username}", username);
                    return false;
                }

                if (string.IsNullOrEmpty(user.PasswordHash))
                {
                    if (username == "Default" && string.IsNullOrEmpty(password))
                    {
                        _logger?.LogInformation("Вход пользователя Default без пароля");
                    }
                    else
                    {
                        _logger?.LogWarning("Пользователь Default должен установить пароль");
                        return false;
                    }
                }
                else if (!VerifyPassword(password, user.PasswordHash))
                {
                    _logger?.LogWarning("Неверный пароль для пользователя: {Username}", username);
                    return false;
                }

                user.LastLoginAt = DateTime.UtcNow;
                await context.SaveChangesAsync();

                _userContext.SetUser(user);
                _logger?.LogInformation("Пользователь успешно вошел: {Username}", username);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при входе пользователя: {Username}", username);
                return false;
            }
        }

        public async Task LogoutAsync()
        {
            var username = _userContext.CurrentUser?.Username;
            _userContext.SetUser(null);
            _logger?.LogInformation("Пользователь вышел: {Username}", username ?? "unknown");
            await Task.CompletedTask;
        }

        public async Task<bool> RegisterAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                _logger?.LogWarning("Попытка регистрации с пустыми данными");
                return false;
            }

            if (username.Length < 3)
            {
                _logger?.LogWarning("Имя пользователя слишком короткое: {Username}", username);
                return false;
            }

            if (password.Length < 6)
            {
                _logger?.LogWarning("Пароль слишком короткий");
                return false;
            }

            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();
                
                var existingUser = await context.Users
                    .FirstOrDefaultAsync(u => u.Username == username);

                if (existingUser != null)
                {
                    _logger?.LogWarning("Пользователь уже существует: {Username}", username);
                    return false;
                }

                var user = new User
                {
                    Id = Guid.NewGuid(),
                    Username = username,
                    PasswordHash = HashPassword(password),
                    CreatedAt = DateTime.UtcNow
                };

                await context.Users.AddAsync(user);
                await context.SaveChangesAsync();

                _logger?.LogInformation("Пользователь зарегистрирован: {Username}", username);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при регистрации пользователя: {Username}", username);
                return false;
            }
        }

        private static string HashPassword(string password)
        {
            const int saltSize = 16;
            const int hashSize = 32;
            const int iterations = 10000;

            using var rng = RandomNumberGenerator.Create();
            var salt = new byte[saltSize];
            rng.GetBytes(salt);

            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256);
            var hash = pbkdf2.GetBytes(hashSize);

            var hashBytes = new byte[saltSize + hashSize];
            Array.Copy(salt, 0, hashBytes, 0, saltSize);
            Array.Copy(hash, 0, hashBytes, saltSize, hashSize);

            return Convert.ToBase64String(hashBytes);
        }

        private static bool VerifyPassword(string password, string passwordHash)
        {
            if (string.IsNullOrEmpty(passwordHash))
            {
                return false;
            }

            try
            {
                const int saltSize = 16;
                const int hashSize = 32;
                const int iterations = 10000;

                var hashBytes = Convert.FromBase64String(passwordHash);
                if (hashBytes.Length < saltSize + hashSize)
                {
                    return false;
                }

                var salt = new byte[saltSize];
                Array.Copy(hashBytes, 0, salt, 0, saltSize);

                using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256);
                var hash = pbkdf2.GetBytes(hashSize);

                for (int i = 0; i < hashSize; i++)
                {
                    if (hashBytes[i + saltSize] != hash[i])
                    {
                        return false;
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}

