using CheckClock.Models;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public interface IAuthService
    {
        Task<bool> LoginAsync(string username, string password);
        Task LogoutAsync();
        Task<bool> RegisterAsync(string username, string password);
        bool IsAuthenticated { get; }
        User? CurrentUser { get; }
    }
}

