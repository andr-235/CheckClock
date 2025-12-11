using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public class NotificationService : INotificationService
    {
        private readonly ILogger<NotificationService>? _logger;

        public NotificationService(ILogger<NotificationService>? logger = null)
        {
            _logger = logger;
        }

        public async Task ShowInfoAsync(string title, string message)
        {
            await ShowNotificationAsync(title, message, InfoBarSeverity.Informational);
        }

        public async Task ShowWarningAsync(string title, string message)
        {
            await ShowNotificationAsync(title, message, InfoBarSeverity.Warning);
        }

        public async Task ShowErrorAsync(string title, string message)
        {
            await ShowNotificationAsync(title, message, InfoBarSeverity.Error);
        }

        public async Task ShowSuccessAsync(string title, string message)
        {
            await ShowNotificationAsync(title, message, InfoBarSeverity.Success);
        }

        private async Task ShowNotificationAsync(string title, string message, InfoBarSeverity severity)
        {
            try
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "A", location = "NotificationService.cs:42", message = "ShowNotificationAsync entry", data = new { title }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                var app = (App)Application.Current;
                if (app == null)
                {
                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "A", location = "NotificationService.cs:47", message = "Application.Current is null", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion
                    return;
                }

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "NotificationService.cs:52", message = "Before GetService MainWindow", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                MainWindow? mainWindow = null;
                try
                {
                    mainWindow = App.GetService<MainWindow>();
                }
                catch (Exception ex)
                {
                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "NotificationService.cs:60", message = "GetService MainWindow exception", data = new { ex = ex.Message }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion
                }

                if (mainWindow == null)
                {
                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "NotificationService.cs:67", message = "MainWindow is null", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion
                    return;
                }

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "C", location = "NotificationService.cs:72", message = "Before accessing Content.XamlRoot", data = new { hasContent = mainWindow.Content != null }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                if (mainWindow.Content == null)
                {
                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "C", location = "NotificationService.cs:78", message = "MainWindow.Content is null", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion
                    return;
                }

                var dialog = new ContentDialog
                {
                    Title = title,
                    Content = message,
                    CloseButtonText = "ОК",
                    XamlRoot = mainWindow.Content.XamlRoot
                };

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "NotificationService.cs:88", message = "Before ShowAsync", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                await dialog.ShowAsync();

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "NotificationService.cs:93", message = "After ShowAsync success", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }
            catch (Exception ex)
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "E", location = "NotificationService.cs:98", message = "Exception in ShowNotificationAsync", data = new { ex = ex.ToString(), stackTrace = ex.StackTrace }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
                _logger?.LogError(ex, "Ошибка при показе уведомления: {Title}", title);
            }
        }
    }
}

