using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CheckClock.Commands;
using CheckClock.Models;
using CheckClock.Services;
using Microsoft.Extensions.Logging;
using Windows.Storage;

namespace CheckClock.ViewModels
{
    public class SettingsViewModel : ViewModelBase
    {
        private readonly ILogger<SettingsViewModel>? _logger;
        private readonly IBackupService? _backupService;
        private readonly IErrorHandlingService? _errorHandlingService;
        private readonly IConfigurationService? _configurationService;
        private readonly IAuthService? _authService;
        private bool _autoBackupEnabled;
        private int _autoBackupDays;
        private TimeSpan? _dailyWorkHours;
        private TimeSpan? _weeklyWorkHours;
        private bool _overtimeNotificationEnabled;
        private double _overtimeThreshold;

        private const string AutoBackupEnabledKey = "AutoBackupEnabled";
        private const string AutoBackupDaysKey = "AutoBackupDays";

        public SettingsViewModel(
            ILogger<SettingsViewModel>? logger = null,
            IBackupService? backupService = null,
            IErrorHandlingService? errorHandlingService = null,
            IConfigurationService? configurationService = null,
            IAuthService? authService = null)
        {
            _logger = logger;
            _backupService = backupService;
            _errorHandlingService = errorHandlingService;
            _configurationService = configurationService;
            _authService = authService;
            LoadSettings();

            CreateBackupCommand = new AsyncRelayCommand(CreateBackupAsync);
            RestoreBackupCommand = new AsyncRelayCommand(RestoreBackupAsync);
            LogoutCommand = new AsyncRelayCommand(LogoutAsync);
        }

        public bool AutoBackupEnabled
        {
            get => _autoBackupEnabled;
            set
            {
                if (SetProperty(ref _autoBackupEnabled, value))
                {
                    SaveSettings();
                }
            }
        }

        public int AutoBackupDays
        {
            get => _autoBackupDays;
            set
            {
                if (SetProperty(ref _autoBackupDays, value))
                {
                    SaveSettings();
                }
            }
        }

        public TimeSpan? DailyWorkHours
        {
            get => _dailyWorkHours;
            set
            {
                if (SetProperty(ref _dailyWorkHours, value))
                {
                    SaveWorkNormSettings();
                }
            }
        }

        public TimeSpan? WeeklyWorkHours
        {
            get => _weeklyWorkHours;
            set
            {
                if (SetProperty(ref _weeklyWorkHours, value))
                {
                    SaveWorkNormSettings();
                }
            }
        }

        public bool OvertimeNotificationEnabled
        {
            get => _overtimeNotificationEnabled;
            set
            {
                if (SetProperty(ref _overtimeNotificationEnabled, value))
                {
                    SaveWorkNormSettings();
                }
            }
        }

        public double OvertimeThreshold
        {
            get => _overtimeThreshold;
            set
            {
                if (SetProperty(ref _overtimeThreshold, value))
                {
                    SaveWorkNormSettings();
                }
            }
        }

        public int DailyWorkHoursHours
        {
            get => _dailyWorkHours?.Hours ?? 8;
            set
            {
                var current = _dailyWorkHours ?? TimeSpan.FromHours(8);
                DailyWorkHours = TimeSpan.FromHours(value) + TimeSpan.FromMinutes(current.Minutes);
            }
        }

        public int DailyWorkHoursMinutes
        {
            get => _dailyWorkHours?.Minutes ?? 0;
            set
            {
                var current = _dailyWorkHours ?? TimeSpan.FromHours(8);
                DailyWorkHours = TimeSpan.FromHours(current.Hours) + TimeSpan.FromMinutes(value);
            }
        }

        public int WeeklyWorkHoursHours
        {
            get => _weeklyWorkHours?.Hours ?? 40;
            set
            {
                var current = _weeklyWorkHours ?? TimeSpan.FromHours(40);
                WeeklyWorkHours = TimeSpan.FromHours(value) + TimeSpan.FromMinutes(current.Minutes);
            }
        }

        public int WeeklyWorkHoursMinutes
        {
            get => _weeklyWorkHours?.Minutes ?? 0;
            set
            {
                var current = _weeklyWorkHours ?? TimeSpan.FromHours(40);
                WeeklyWorkHours = TimeSpan.FromHours(current.Hours) + TimeSpan.FromMinutes(value);
            }
        }

        public ICommand CreateBackupCommand { get; }
        public ICommand RestoreBackupCommand { get; }
        public ICommand LogoutCommand { get; }

        public string? CurrentUsername => _authService?.CurrentUser?.Username;

        public event EventHandler? LogoutRequested;

        private void LoadSettings()
        {
            try
            {
                var localSettings = ApplicationData.Current.LocalSettings;

                if (localSettings.Values.TryGetValue(AutoBackupEnabledKey, out var autoBackupObj))
                {
                    _autoBackupEnabled = (bool)autoBackupObj;
                    RaisePropertyChanged(nameof(AutoBackupEnabled));
                }

                if (localSettings.Values.TryGetValue(AutoBackupDaysKey, out var daysObj))
                {
                    _autoBackupDays = (int)daysObj;
                }
                else
                {
                    _autoBackupDays = 7;
                }
                RaisePropertyChanged(nameof(AutoBackupDays));

                if (_configurationService != null)
                {
                    var appSettings = _configurationService.GetSettings();
                    _dailyWorkHours = appSettings.DailyWorkHours;
                    _weeklyWorkHours = appSettings.WeeklyWorkHours;
                    _overtimeNotificationEnabled = appSettings.OvertimeNotificationEnabled;
                    _overtimeThreshold = appSettings.OvertimeThreshold;

                    RaisePropertyChanged(nameof(DailyWorkHours));
                    RaisePropertyChanged(nameof(WeeklyWorkHours));
                    RaisePropertyChanged(nameof(OvertimeNotificationEnabled));
                    RaisePropertyChanged(nameof(OvertimeThreshold));
                    RaisePropertyChanged(nameof(DailyWorkHoursHours));
                    RaisePropertyChanged(nameof(DailyWorkHoursMinutes));
                    RaisePropertyChanged(nameof(WeeklyWorkHoursHours));
                    RaisePropertyChanged(nameof(WeeklyWorkHoursMinutes));
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при загрузке настроек");
            }
        }

        private void SaveSettings()
        {
            try
            {
                var localSettings = ApplicationData.Current.LocalSettings;
                localSettings.Values[AutoBackupEnabledKey] = AutoBackupEnabled;
                localSettings.Values[AutoBackupDaysKey] = AutoBackupDays;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при сохранении настроек");
            }
        }

        private async void SaveWorkNormSettings()
        {
            if (_configurationService == null)
                return;

            try
            {
                var settings = _configurationService.GetSettings();
                settings.DailyWorkHours = DailyWorkHours;
                settings.WeeklyWorkHours = WeeklyWorkHours;
                settings.OvertimeNotificationEnabled = OvertimeNotificationEnabled;
                settings.OvertimeThreshold = OvertimeThreshold;

                await _configurationService.SaveSettingsAsync(settings);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при сохранении настроек нормы");
            }
        }

        private async Task CreateBackupAsync()
        {
            // Реализация будет в UI с FileSavePicker
            await Task.CompletedTask;
        }

        public async Task CreateBackupAsync(string filePath)
        {
            if (_backupService == null)
                return;

            if (_errorHandlingService != null)
            {
                await _errorHandlingService.HandleAsync(async () =>
                {
                    await _backupService.CreateBackupAsync(filePath, CancellationToken.None);
                }, "Создание резервной копии");
            }
            else
            {
                await _backupService.CreateBackupAsync(filePath, CancellationToken.None);
            }
        }

        private async Task RestoreBackupAsync()
        {
            // Реализация будет в UI с FileOpenPicker
            await Task.CompletedTask;
        }

        public async Task RestoreBackupAsync(string filePath)
        {
            if (_backupService == null)
                return;

            if (_errorHandlingService != null)
            {
                await _errorHandlingService.HandleAsync(async () =>
                {
                    await _backupService.RestoreBackupAsync(filePath, CancellationToken.None);
                }, "Восстановление резервной копии");
            }
            else
            {
                await _backupService.RestoreBackupAsync(filePath, CancellationToken.None);
            }
        }

        private async Task LogoutAsync()
        {
            if (_authService != null)
            {
                await _authService.LogoutAsync();
                LogoutRequested?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
