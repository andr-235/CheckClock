using System;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.UI.Xaml;
using CheckClock.Services;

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

            var mainWindow = _serviceProvider?.GetRequiredService<MainWindow>();
            if (mainWindow != null)
            {
                _window = mainWindow;
                _window.Activate();
            }
        }
    }
}
