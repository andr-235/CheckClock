using System;
using System.Collections.Generic;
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
                    catch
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
                    else
                    {
                        // Создание таблицы ShiftTemplates вручную
                        command.CommandText = @"CREATE TABLE IF NOT EXISTS ShiftTemplates (
                            Id TEXT(36) NOT NULL PRIMARY KEY,
                            Name TEXT NOT NULL,
                            Start TEXT NOT NULL,
                            End TEXT NOT NULL,
                            Category TEXT NOT NULL DEFAULT 'Дежурство',
                            UserId TEXT NOT NULL DEFAULT ''
                        )";
                        await command.ExecuteNonQueryAsync();
                        
                        // Создание индекса для UserId
                        command.CommandText = "CREATE INDEX IF NOT EXISTS IX_ShiftTemplates_UserId ON ShiftTemplates(UserId)";
                        await command.ExecuteNonQueryAsync();
                    }

                    await MigrateToMultiUserAsync(context, command);

                    connection.Close();
                }
            }
            catch (Exception ex)
            {
                var logger = _serviceProvider?.GetService<Microsoft.Extensions.Logging.ILogger<App>>();
                logger?.LogError(ex, "Ошибка при применении миграций БД");
            }

            var autoBackupService = _serviceProvider?.GetService<AutoBackupService>();
            autoBackupService?.Start();

            try
            {
                var mainWindow = _serviceProvider?.GetRequiredService<MainWindow>();
                if (mainWindow != null)
                {
                    _window = mainWindow;
                    _window.Activate();
                }
            }
            catch
            {
            }
        }

        private async Task MigrateToMultiUserAsync(Data.CheckClockDbContext context, DbCommand command)
        {
            try
            {
                var logger = _serviceProvider?.GetService<Microsoft.Extensions.Logging.ILogger<App>>();
                
                command.CommandText = "SELECT COUNT(*) FROM Users";
                var userCount = Convert.ToInt32(await command.ExecuteScalarAsync());
                
                if (userCount == 0)
                {
                    logger?.LogInformation("Миграция данных: создание пользователя Default");
                    
                    var userService = _serviceProvider?.GetService<Services.IUserService>();
                    if (userService != null)
                    {
                        try
                        {
                            await userService.CreateUserAsync("Default", "");
                            logger?.LogInformation("Пользователь Default создан");
                        }
                        catch
                        {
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
