using CheckClock.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public interface IUserService
    {
        Task<User> CreateUserAsync(string username, string password);
        Task<bool> ChangePasswordAsync(string username, string oldPassword, string newPassword);
        Task<List<User>> GetAllUsersAsync();
        Task<bool> DeleteUserAsync(Guid userId);
    }
}

