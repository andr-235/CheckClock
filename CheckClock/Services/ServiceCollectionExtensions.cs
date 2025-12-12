using System;
using System.IO;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using CheckClock.Repositories;
using CheckClock.ViewModels;
using CheckClock.Data;
using Serilog;
using Serilog.Events;

namespace CheckClock.Services
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddCheckClockServices(this IServiceCollection services)
        {
            services.AddMemoryCache(options =>
            {
                options.SizeLimit = 100;
                options.CompactionPercentage = 0.25;
            });
            
            var logPath = Path.Combine(AppContext.BaseDirectory, "logs", "checkclock-.log");
            var logDirectory = Path.GetDirectoryName(logPath);
            if (!string.IsNullOrEmpty(logDirectory) && !Directory.Exists(logDirectory))
            {
                Directory.CreateDirectory(logDirectory);
            }

            var logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
                .WriteTo.Console()
                .WriteTo.File(
                    logPath,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 30,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();

            services.AddLogging(builder =>
            {
                builder.ClearProviders();
                builder.AddSerilog(logger, dispose: true);
            });

            var dbPath = CheckClockDbContext.GetDatabasePath();
            services.AddDbContextFactory<CheckClockDbContext>(options =>
                options.UseSqlite($"Data Source={dbPath}")
                    .EnableSensitiveDataLogging(false));

            services.AddSingleton<IUnitOfWorkFactory, UnitOfWorkFactory>();
            services.AddSingleton<IUserContext, UserContext>();
            
            services.AddScoped<IWorkEntryRepository>(sp =>
            {
                var contextFactory = sp.GetRequiredService<IDbContextFactory<CheckClockDbContext>>();
                var userContext = sp.GetRequiredService<IUserContext>();
                var logger = sp.GetService<ILogger<EfWorkEntryRepository>>();
                var retryService = sp.GetService<IRetryService>();
                return new EfWorkEntryRepository(contextFactory, userContext, logger, retryService);
            });
            
            services.AddSingleton<ICacheService, CacheService>();
            services.AddSingleton<IRetryService, RetryService>();
            services.AddSingleton<IErrorHandlingService, ErrorHandlingService>();
            services.AddSingleton<IHolidayService, HolidayService>();
            services.AddSingleton<IConfigurationService, ConfigurationService>();
            
            services.AddScoped<IWorkEntryValidationService, WorkEntryValidationService>();
            services.AddScoped<IDateService, DateService>();
            services.AddScoped<IWorkEntryService, WorkEntryService>();
            
            services.AddTransient<IExportService, ExportService>();
            services.AddTransient<IBackupService, BackupService>();
            services.AddSingleton<AutoBackupService>();
            
            services.AddScoped<IWorkNormService, WorkNormService>();
            services.AddSingleton<INotificationService, NotificationService>();
            services.AddTransient<IImportService, ImportService>();
            services.AddScoped<IDutyCalculationService, DutyCalculationService>();
            services.AddScoped<IShiftTemplateService>(sp =>
            {
                var contextFactory = sp.GetRequiredService<IDbContextFactory<CheckClockDbContext>>();
                var userContext = sp.GetRequiredService<IUserContext>();
                var logger = sp.GetService<ILogger<ShiftTemplateService>>();
                return new ShiftTemplateService(contextFactory, userContext, logger);
            });
            
            services.AddScoped<IAuthService>(sp =>
            {
                var contextFactory = sp.GetRequiredService<IDbContextFactory<CheckClockDbContext>>();
                var userContext = sp.GetRequiredService<IUserContext>();
                var logger = sp.GetService<ILogger<AuthService>>();
                return new AuthService(contextFactory, userContext, logger);
            });
            
            services.AddScoped<IUserService>(sp =>
            {
                var contextFactory = sp.GetRequiredService<IDbContextFactory<CheckClockDbContext>>();
                var logger = sp.GetService<ILogger<UserService>>();
                return new UserService(contextFactory, logger);
            });
            
            services.AddTransient<MainViewModel>();
            services.AddTransient<StatisticsViewModel>();
            services.AddTransient<SettingsViewModel>(sp =>
            {
                var logger = sp.GetService<ILogger<ViewModels.SettingsViewModel>>();
                var backupService = sp.GetService<IBackupService>();
                var errorHandlingService = sp.GetService<IErrorHandlingService>();
                var configurationService = sp.GetService<IConfigurationService>();
                var authService = sp.GetService<IAuthService>();
                return new ViewModels.SettingsViewModel(logger, backupService, errorHandlingService, configurationService, authService);
            });
            services.AddTransient<ShiftTemplatesViewModel>();
            services.AddTransient<ViewModels.LoginViewModel>(sp =>
            {
                var authService = sp.GetRequiredService<IAuthService>();
                var logger = sp.GetService<ILogger<ViewModels.LoginViewModel>>();
                return new ViewModels.LoginViewModel(authService, logger);
            });
            
            services.AddTransient<Views.HomePage>();
            services.AddTransient<Views.StatisticsPage>();
            services.AddTransient<Views.SettingsPage>();
            services.AddTransient<Views.ShiftTemplatesPage>();
            services.AddTransient<Views.LoginPage>(sp =>
            {
                var authService = sp.GetRequiredService<IAuthService>();
                var logger = sp.GetService<ILogger<ViewModels.LoginViewModel>>();
                var viewModel = new ViewModels.LoginViewModel(authService, logger);
                return new Views.LoginPage(viewModel);
            });
            
            services.AddSingleton<MainWindow>(sp => new MainWindow(sp));

            return services;
        }
    }
}
