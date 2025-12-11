using System.Threading.Tasks;

namespace CheckClock.Services
{
    public interface INotificationService
    {
        Task ShowInfoAsync(string title, string message);
        
        Task ShowWarningAsync(string title, string message);
        
        Task ShowErrorAsync(string title, string message);
        
        Task ShowSuccessAsync(string title, string message);
    }
}

