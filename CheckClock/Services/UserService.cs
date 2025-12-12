using CheckClock.Data;
using CheckClock.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public class UserService : IUserService
    {
        private readonly IDbContextFactory<CheckClockDbContext> _contextFactory;
        private readonly ILogger<UserService>? _logger;

        public UserService(
            IDbContextFactory<CheckClockDbContext> contextFactory,
            ILogger<UserService>? logger = null)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
            _logger = logger;
        }

        public async Task<User> CreateUserAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentException("Имя пользователя и пароль не могут быть пустыми");
            }

            if (password.Length < 6)
            {
                throw new ArgumentException("Пароль должен содержать минимум 6 символов");
            }

            await using var context = await _contextFactory.CreateDbContextAsync();
            
            var existingUser = await context.Users
                .FirstOrDefaultAsync(u => u.Username == username);

            if (existingUser != null)
            {
                throw new InvalidOperationException($"Пользователь с именем '{username}' уже существует");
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

            _logger?.LogInformation("Пользователь создан: {Username}", username);
            return user;
        }

        public async Task<bool> ChangePasswordAsync(string username, string oldPassword, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword))
            {
                return false;
            }

            if (newPassword.Length < 6)
            {
                return false;
            }

            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();
                var user = await context.Users
                    .FirstOrDefaultAsync(u => u.Username == username);

                if (user == null)
                {
                    return false;
                }

                if (!VerifyPassword(oldPassword, user.PasswordHash))
                {
                    return false;
                }

                user.PasswordHash = HashPassword(newPassword);
                await context.SaveChangesAsync();

                _logger?.LogInformation("Пароль изменен для пользователя: {Username}", username);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при изменении пароля для пользователя: {Username}", username);
                return false;
            }
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();
                return await context.Users
                    .OrderBy(u => u.Username)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при получении списка пользователей");
                throw;
            }
        }

        public async Task<bool> DeleteUserAsync(Guid userId)
        {
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();
                var user = await context.Users.FindAsync(userId);

                if (user == null)
                {
                    return false;
                }

                context.Users.Remove(user);
                await context.SaveChangesAsync();

                _logger?.LogInformation("Пользователь удален: {UserId}", userId);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при удалении пользователя: {UserId}", userId);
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
            try
            {
                const int saltSize = 16;
                const int hashSize = 32;
                const int iterations = 10000;

                var hashBytes = Convert.FromBase64String(passwordHash);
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

