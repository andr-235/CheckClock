using System;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.UI.Xaml;
using CheckClock.Services;
using CheckClock.Models;

namespace CheckClock
{
    public partial class App : Application
    {
        private Window? _window;
        private ServiceProvider? _serviceProvider;

        public App()
        {
            InitializeComponent();
            InitializeServices();
            UnhandledException += App_UnhandledException;
        }

        private void InitializeServices()
        {
            var services = new ServiceCollection();
            services.AddCheckClockServices();
            _serviceProvider = services.BuildServiceProvider();
        }

        public static T GetService<T>() where T : class
        {
            if (Current is App app && app._serviceProvider != null)
            {
                return app._serviceProvider.GetRequiredService<T>();
            }
            throw new InvalidOperationException("Service provider not initialized");
        }

        private void App_UnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
        {
            try
            {
                var logger = _serviceProvider?.GetService<ILogger<App>>();
                var errorHandler = _serviceProvider?.GetService<Services.IErrorHandlingService>();

                logger?.LogError(e.Exception, "Необработанное исключение: {Message}", e.Message);

                if (errorHandler != null)
                {
                    var userMessage = errorHandler.GetUserFriendlyMessage(e.Exception);
                    logger?.LogInformation("Пользовательское сообщение: {UserMessage}", userMessage);
                }
            }
            catch
            {
                // Игнорируем ошибки логирования
            }

            e.Handled = false;
        }

        protected override async void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
        {
            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "A", location = "App.xaml.cs:67", message = "OnLaunched entry", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            try
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "A", location = "App.xaml.cs:71", message = "Before LoadSettingsAsync", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                var configService = _serviceProvider?.GetService<IConfigurationService>();
                if (configService != null)
                {
                    await configService.LoadSettingsAsync();
                }

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "A", location = "App.xaml.cs:77", message = "After LoadSettingsAsync", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }
            catch (Exception ex)
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "A", location = "App.xaml.cs:81", message = "Exception in LoadSettingsAsync", data = new { ex = ex.ToString(), message = ex.Message }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
                var logger = _serviceProvider?.GetService<Microsoft.Extensions.Logging.ILogger<App>>();
                logger?.LogError(ex, "Ошибка при загрузке настроек");
            }

            try
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:88", message = "Before database migration", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                var contextFactory = _serviceProvider?.GetRequiredService<IDbContextFactory<Data.CheckClockDbContext>>();
                if (contextFactory != null)
                {
                    await using var context = await contextFactory.CreateDbContextAsync();

                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:95", message = "Before MigrateAsync", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion

                    await context.Database.MigrateAsync();

                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:99", message = "After MigrateAsync", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion
                    
                    // Проверка и добавление колонки Category, если её нет
                    var connection = context.Database.GetDbConnection();
                    await connection.OpenAsync();
                    using var command = connection.CreateCommand();
                    command.CommandText = "PRAGMA table_info(WorkEntries)";
                    using var reader = await command.ExecuteReaderAsync();
                    var hasCategory = false;
                    while (await reader.ReadAsync())
                    {
                        var colName = reader.GetString(1);
                        if (colName == "Category")
                        {
                            hasCategory = true;
                            break;
                        }
                    }
                    reader.Close();
                    
                    if (!hasCategory)
                    {
                        command.CommandText = "ALTER TABLE WorkEntries ADD COLUMN Category TEXT NOT NULL DEFAULT 'Дежурство'";
                        await command.ExecuteNonQueryAsync();
                    }

                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:115", message = "Before MigrateToMultiUserAsync", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion

                    await MigrateToMultiUserAsync(context, command);

                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:121", message = "After MigrateToMultiUserAsync", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion

                    connection.Close();
                }
            }
            catch (Exception ex)
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:128", message = "Exception in database migration", data = new { ex = ex.ToString(), message = ex.Message, innerException = ex.InnerException?.ToString() }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
                var logger = _serviceProvider?.GetService<Microsoft.Extensions.Logging.ILogger<App>>();
                logger?.LogError(ex, "Ошибка при применении миграций БД");
            }

            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "E", location = "App.xaml.cs:135", message = "Before AutoBackupService start", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            var autoBackupService = _serviceProvider?.GetService<AutoBackupService>();
            autoBackupService?.Start();

            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "E", location = "App.xaml.cs:141", message = "Before MainWindow creation", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            try
            {
                var mainWindow = _serviceProvider?.GetRequiredService<MainWindow>();
                if (mainWindow != null)
                {
                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "E", location = "App.xaml.cs:148", message = "MainWindow created, before Activate", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion

                    _window = mainWindow;
                    _window.Activate();

                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "E", location = "App.xaml.cs:154", message = "MainWindow activated", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion
                }
            }
            catch (Exception ex)
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "E", location = "App.xaml.cs:160", message = "Exception in MainWindow creation/activation", data = new { ex = ex.ToString(), message = ex.Message }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }
        }

        private async Task MigrateToMultiUserAsync(Data.CheckClockDbContext context, DbCommand command)
        {
            try
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:136", message = "MigrateToMultiUserAsync entry", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                var logger = _serviceProvider?.GetService<Microsoft.Extensions.Logging.ILogger<App>>();
                
                command.CommandText = "SELECT COUNT(*) FROM Users";
                
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:143", message = "Before ExecuteScalarAsync for user count", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                var userCount = Convert.ToInt32(await command.ExecuteScalarAsync());

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:147", message = "User count retrieved", data = new { userCount }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
                
                if (userCount == 0)
                {
                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:151", message = "No users found, creating Default user", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion

                    logger?.LogInformation("Миграция данных: создание пользователя Default");
                    
                    var userService = _serviceProvider?.GetService<Services.IUserService>();
                    if (userService != null)
                    {
                        try
                        {
                            // #region agent log
                            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:159", message = "Before CreateUserAsync via service", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                            // #endregion

                            await userService.CreateUserAsync("Default", "");

                            // #region agent log
                            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:165", message = "CreateUserAsync via service succeeded", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                            // #endregion

                            logger?.LogInformation("Пользователь Default создан");
                        }
                        catch (Exception ex)
                        {
                            // #region agent log
                            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:171", message = "CreateUserAsync via service failed, creating directly", data = new { ex = ex.ToString(), message = ex.Message }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                            // #endregion

                            logger?.LogWarning("Не удалось создать пользователя Default через сервис, создаем напрямую");
                            var defaultUser = new Models.User
                            {
                                Id = Guid.NewGuid(),
                                Username = "Default",
                                PasswordHash = "",
                                CreatedAt = DateTime.UtcNow
                            };
                            context.Users.Add(defaultUser);
                            await context.SaveChangesAsync();
                        }
                    }

                    var defaultUserFromDb = await context.Users.FirstOrDefaultAsync(u => u.Username == "Default");
                    if (defaultUserFromDb != null)
                    {
                        var defaultUserId = defaultUserFromDb.Id.ToString();
                        
                        command.CommandText = $"UPDATE WorkEntries SET UserId = '{defaultUserId}' WHERE UserId = '' OR UserId IS NULL";
                        var workEntriesUpdated = await command.ExecuteNonQueryAsync();
                        logger?.LogInformation("Обновлено записей WorkEntries: {Count}", workEntriesUpdated);

                        command.CommandText = $"UPDATE ShiftTemplates SET UserId = '{defaultUserId}' WHERE UserId = '' OR UserId IS NULL";
                        var templatesUpdated = await command.ExecuteNonQueryAsync();
                        logger?.LogInformation("Обновлено шаблонов ShiftTemplates: {Count}", templatesUpdated);
                    }
                }
            }
            catch (Exception ex)
            {
                var logger = _serviceProvider?.GetService<Microsoft.Extensions.Logging.ILogger<App>>();
                logger?.LogError(ex, "Ошибка при миграции данных для многопользовательского режима");
            }
        }
    }
}
