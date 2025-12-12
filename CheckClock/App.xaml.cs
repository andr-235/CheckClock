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
            try
            {
                var configService = _serviceProvider?.GetService<IConfigurationService>();
                if (configService != null)
                {
                    await configService.LoadSettingsAsync();
                }
            }
            catch (Exception ex)
            {
                var logger = _serviceProvider?.GetService<Microsoft.Extensions.Logging.ILogger<App>>();
                logger?.LogError(ex, "Ошибка при загрузке настроек");
            }

            try
            {
                var contextFactory = _serviceProvider?.GetRequiredService<IDbContextFactory<Data.CheckClockDbContext>>();
                if (contextFactory != null)
                {
                    await using var context = await contextFactory.CreateDbContextAsync();

                    await context.Database.MigrateAsync();
                    
                    // Проверка и добавление колонки Category, если её нет
                    var connection = context.Database.GetDbConnection();
                    await connection.OpenAsync();
                    
                    // Проверка существования таблицы Users
                    try
                    {
                        using var checkCommand = connection.CreateCommand();
                        checkCommand.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='Users'";
                        var tableExists = await checkCommand.ExecuteScalarAsync();
                        
                        if (tableExists == null)
                        {
                            // Создаем таблицу Users вручную
                            checkCommand.CommandText = @"CREATE TABLE IF NOT EXISTS Users (
                                Id TEXT(36) NOT NULL PRIMARY KEY,
                                Username TEXT NOT NULL,
                                PasswordHash TEXT NOT NULL,
                                CreatedAt TEXT NOT NULL,
                                LastLoginAt TEXT NULL
                            )";
                            await checkCommand.ExecuteNonQueryAsync();

                            checkCommand.CommandText = "CREATE UNIQUE INDEX IF NOT EXISTS IX_Users_Username ON Users(Username)";
                            await checkCommand.ExecuteNonQueryAsync();
                        }
                    }
                    catch (Exception checkEx)
                    {
                        // Игнорируем ошибки проверки/создания таблицы Users
                    }
                    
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

                    // Проверка и добавление колонки UserId в WorkEntries
                    command.CommandText = "PRAGMA table_info(WorkEntries)";
                    using var readerWorkEntries = await command.ExecuteReaderAsync();
                    var hasUserIdInWorkEntries = false;
                    while (await readerWorkEntries.ReadAsync())
                    {
                        var colName = readerWorkEntries.GetString(1);
                        if (colName == "UserId")
                        {
                            hasUserIdInWorkEntries = true;
                            break;
                        }
                    }
                    readerWorkEntries.Close();
                    
                    if (!hasUserIdInWorkEntries)
                    {
                        command.CommandText = "ALTER TABLE WorkEntries ADD COLUMN UserId TEXT NOT NULL DEFAULT ''";
                        await command.ExecuteNonQueryAsync();
                    }

                    // Проверка существования таблицы ShiftTemplates
                    command.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='ShiftTemplates'";
                    var shiftTemplatesTableExists = await command.ExecuteScalarAsync();
                    
                    if (shiftTemplatesTableExists != null)
                    {
                        // Проверка и добавление колонки UserId в ShiftTemplates
                        command.CommandText = "PRAGMA table_info(ShiftTemplates)";
                        using var readerShiftTemplates = await command.ExecuteReaderAsync();
                        var hasUserIdInShiftTemplates = false;
                        while (await readerShiftTemplates.ReadAsync())
                        {
                            var colName = readerShiftTemplates.GetString(1);
                            if (colName == "UserId")
                            {
                                hasUserIdInShiftTemplates = true;
                                break;
                            }
                        }
                        readerShiftTemplates.Close();
                        
                        if (!hasUserIdInShiftTemplates)
                        {
                            command.CommandText = "ALTER TABLE ShiftTemplates ADD COLUMN UserId TEXT NOT NULL DEFAULT ''";
                            await command.ExecuteNonQueryAsync();
                        }
                    }

                    await MigrateToMultiUserAsync(context, command);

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

                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:172", message = "Before FirstOrDefaultAsync Default user", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion

                    var defaultUserFromDb = await context.Users.FirstOrDefaultAsync(u => u.Username == "Default");

                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:177", message = "Default user check result", data = new { defaultUserIsNull = defaultUserFromDb == null, defaultUserId = defaultUserFromDb?.Id.ToString(), defaultUsername = defaultUserFromDb?.Username }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion

                    if (defaultUserFromDb != null)
                    {
                        var defaultUserId = defaultUserFromDb.Id.ToString();
                        
                        // #region agent log
                        System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:184", message = "Before updating WorkEntries", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                        // #endregion

                        command.CommandText = $"UPDATE WorkEntries SET UserId = '{defaultUserId}' WHERE UserId = '' OR UserId IS NULL";
                        var workEntriesUpdated = await command.ExecuteNonQueryAsync();
                        logger?.LogInformation("Обновлено записей WorkEntries: {Count}", workEntriesUpdated);

                        // #region agent log
                        System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "App.xaml.cs:192", message = "Before updating ShiftTemplates", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                        // #endregion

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
