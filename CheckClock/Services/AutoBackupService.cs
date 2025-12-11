using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Windows.Storage;

namespace CheckClock.Services
{
    public class AutoBackupService
    {
        private readonly IBackupService _backupService;
        private readonly ILogger<AutoBackupService>? _logger;
        private CancellationTokenSource? _cancellationTokenSource;
        private Task? _backgroundTask;

        private const string AutoBackupEnabledKey = "AutoBackupEnabled";
        private const string AutoBackupDaysKey = "AutoBackupDays";
        private const string LastBackupDateKey = "LastBackupDate";

        public AutoBackupService(IBackupService backupService, ILogger<AutoBackupService>? logger = null)
        {
            _backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
            _logger = logger;
        }

        public void Start()
        {
            if (_backgroundTask != null && !_backgroundTask.IsCompleted)
            {
                return;
            }

            _cancellationTokenSource = new CancellationTokenSource();
            _backgroundTask = Task.Run(() => RunBackgroundBackup(_cancellationTokenSource.Token), _cancellationTokenSource.Token);
            _logger?.LogInformation("Автоматическое резервное копирование запущено");
        }

        public void Stop()
        {
            _cancellationTokenSource?.Cancel();
            _backgroundTask?.Wait(TimeSpan.FromSeconds(5));
            _logger?.LogInformation("Автоматическое резервное копирование остановлено");
        }

        private async Task RunBackgroundBackup(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromHours(1), cancellationToken);

                    var localSettings = ApplicationData.Current.LocalSettings;
                    var autoBackupEnabled = localSettings.Values.TryGetValue(AutoBackupEnabledKey, out var enabledObj) && 
                                           enabledObj is bool enabled && enabled;

                    if (!autoBackupEnabled)
                        continue;

                    var autoBackupDays = localSettings.Values.TryGetValue(AutoBackupDaysKey, out var daysObj) && 
                                       daysObj is int days ? days : 7;

                    DateTime lastDate = DateTime.MinValue;
                    if (localSettings.Values.TryGetValue(LastBackupDateKey, out var lastDateObj) && 
                        lastDateObj is string lastDateStr)
                    {
                        DateTime.TryParse(lastDateStr, out lastDate);
                    }

                    var daysSinceLastBackup = (DateTime.Now - lastDate).TotalDays;

                    if (daysSinceLastBackup >= autoBackupDays)
                    {
                        await CreateAutoBackupAsync(cancellationToken);
                        localSettings.Values[LastBackupDateKey] = DateTime.Now.ToString("O");
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Ошибка в фоновой задаче резервного копирования");
                }
            }
        }

        private async Task CreateAutoBackupAsync(CancellationToken cancellationToken)
        {
            try
            {
                var localFolder = ApplicationData.Current.LocalFolder;
                var backupFolder = await localFolder.CreateFolderAsync("Backups", CreationCollisionOption.OpenIfExists);
                var backupFileName = $"backup_{DateTime.Now:yyyyMMdd_HHmmss}.db";
                var backupPath = Path.Combine(backupFolder.Path, backupFileName);

                await _backupService.CreateBackupAsync(backupPath, cancellationToken);
                _logger?.LogInformation("Автоматическая резервная копия создана: {BackupPath}", backupPath);

                await CleanupOldBackupsAsync(backupFolder, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при создании автоматической резервной копии");
            }
        }

        private async Task CleanupOldBackupsAsync(StorageFolder backupFolder, CancellationToken cancellationToken)
        {
            try
            {
                var files = await backupFolder.GetFilesAsync();
                var cutoffDate = DateTime.Now.AddDays(-30);

                foreach (var file in files)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    var fileDate = file.DateCreated.DateTime;
                    if (fileDate < cutoffDate)
                    {
                        await file.DeleteAsync();
                        _logger?.LogInformation("Удалена старая резервная копия: {FileName}", file.Name);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при очистке старых резервных копий");
            }
        }
    }
}

