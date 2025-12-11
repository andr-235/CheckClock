using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CheckClock.Commands;
using CheckClock.Exceptions;
using CheckClock.Models;
using CheckClock.Services;
using Microsoft.Extensions.Logging;

namespace CheckClock.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly IWorkEntryService _workEntryService;
        private readonly IWorkEntryValidationService _validationService;
        private readonly IDateService _dateService;
        private readonly IErrorHandlingService? _errorHandlingService;
        private readonly ILogger<MainViewModel>? _logger;
        private readonly IExportService? _exportService;
        private readonly IWorkNormService? _workNormService;
        private readonly INotificationService? _notificationService;
        private readonly IConfigurationService? _configurationService;
        private readonly IImportService? _importService;
        private readonly IShiftTemplateService? _shiftTemplateService;
        private DateTime _selectedDate;
        private TimeSpan? _startTime;
        private TimeSpan? _endTime;
        private string? _note;
        private string _selectedCategory = "Дежурство";
        private Models.ShiftTemplate? _selectedTemplate;
        private ObservableCollection<Models.ShiftTemplate> _shiftTemplates = new();
        private HashSet<DateTime> _datesWithEntries = new();
        private readonly Dictionary<DateTime, HashSet<DateTime>> _datesWithEntriesByMonth = new();
        private bool _isLoading;
        private WorkEntry? _editingEntry;
        private string? _errorMessage;
        private string? _successMessage;
        private TimeSpan _totalHoursForSelectedDate;
        private CancellationTokenSource? _validationCancellationTokenSource;
        private CancellationTokenSource? _disposalTokenSource = new();

        public MainViewModel(
            IWorkEntryService workEntryService,
            IWorkEntryValidationService validationService,
            IDateService dateService,
            IErrorHandlingService? errorHandlingService = null,
            ILogger<MainViewModel>? logger = null,
            IExportService? exportService = null,
            IWorkNormService? workNormService = null,
            INotificationService? notificationService = null,
            IConfigurationService? configurationService = null,
            IImportService? importService = null,
            IShiftTemplateService? shiftTemplateService = null)
        {
            _workEntryService = workEntryService ?? throw new ArgumentNullException(nameof(workEntryService));
            _validationService = validationService ?? throw new ArgumentNullException(nameof(validationService));
            _dateService = dateService ?? throw new ArgumentNullException(nameof(dateService));
            _errorHandlingService = errorHandlingService;
            _logger = logger;
            _exportService = exportService;
            _workNormService = workNormService;
            _notificationService = notificationService;
            _configurationService = configurationService;
            _importService = importService;
            _shiftTemplateService = shiftTemplateService;
            _selectedDate = DateTime.Today;
            
            EntriesForSelectedDate = new ObservableCollection<WorkEntry>();
            EntriesForSelectedDate.CollectionChanged += async (s, e) =>
            {
                if (_disposalTokenSource?.IsCancellationRequested == true)
                    return;
                UpdateTotalHours();
                RaiseCanExecuteChanged(CopyPreviousEntryCommand);
                try
                {
                    await CheckWorkNormAsync();
                }
                catch (OperationCanceledException)
                {
                    // Игнорируем отмену
                }
            };
            
            SaveCommand = new AsyncRelayCommand(SaveEntryAsync, CanSave);
            DeleteEntryCommand = new AsyncRelayCommand<WorkEntry>(DeleteEntryAsync);
            EditEntryCommand = new RelayCommand<WorkEntry>(EditEntry);
            CancelEditCommand = new RelayCommand(CancelEdit, () => _editingEntry != null);
            ExportCommand = new AsyncRelayCommand<string>(ExportDataAsync);
            SetCurrentTimeCommand = new RelayCommand(SetCurrentTime);
            CopyPreviousEntryCommand = new RelayCommand(CopyPreviousEntry, () => EntriesForSelectedDate.Count > 0);
            ApplyTemplateCommand = new RelayCommand<Models.ShiftTemplate>(ApplyTemplate);

            _ = LoadEntriesForDateAsync();
            _ = LoadShiftTemplatesAsync();
        }

        public DateTime SelectedDate
        {
            get => _selectedDate;
            set
            {
                if (SetProperty(ref _selectedDate, value))
                {
                    _ = LoadEntriesForDateAsync();
                }
            }
        }

        public TimeSpan? StartTime
        {
            get => _startTime;
            set
            {
                if (SetProperty(ref _startTime, value))
                {
                    RaiseCanExecuteChanged(SaveCommand);
                    _ = ValidateTimeRangeAsync();
                }
            }
        }

        public TimeSpan? EndTime
        {
            get => _endTime;
            set
            {
                if (SetProperty(ref _endTime, value))
                {
                    RaiseCanExecuteChanged(SaveCommand);
                    _ = ValidateTimeRangeAsync();
                }
            }
        }

        public string? Note
        {
            get => _note;
            set => SetProperty(ref _note, value);
        }

        public string SelectedCategory
        {
            get => _selectedCategory;
            set => SetProperty(ref _selectedCategory, value);
        }

        public ObservableCollection<WorkEntry> EntriesForSelectedDate { get; }

        public HashSet<DateTime> DatesWithEntries
        {
            get => _datesWithEntries;
            private set
            {
                SetProperty(ref _datesWithEntries, value);
            }
        }

        public bool HasEntriesForDate(DateTime date)
        {
            var month = new DateTime(date.Year, date.Month, 1);
            if (_datesWithEntriesByMonth.TryGetValue(month, out var dates))
            {
                return dates.Contains(date.Date);
            }
            return _datesWithEntries.Contains(date.Date);
        }

        public bool IsLoading
        {
            get => _isLoading;
            private set => SetProperty(ref _isLoading, value);
        }

        public bool IsEditing => _editingEntry != null;

        public string? ErrorMessage
        {
            get => _errorMessage;
            private set => SetProperty(ref _errorMessage, value);
        }

        public string? SuccessMessage
        {
            get => _successMessage;
            private set
            {
                if (SetProperty(ref _successMessage, value) && !string.IsNullOrEmpty(value))
                {
                    var messageValue = value;
                    _ = Task.Run(async () =>
                    {
                        await Task.Delay(3000).ConfigureAwait(false);
                        if (_successMessage == messageValue)
                        {
                            SuccessMessage = null;
                        }
                    });
                }
            }
        }

        public TimeSpan TotalHoursForSelectedDate
        {
            get => _totalHoursForSelectedDate;
            private set => SetProperty(ref _totalHoursForSelectedDate, value);
        }

        private void UpdateTotalHours()
        {
            var total = TimeSpan.Zero;
            foreach (var entry in EntriesForSelectedDate)
            {
                total += entry.Duration;
            }
            TotalHoursForSelectedDate = total;
        }

        public ICommand SaveCommand { get; }
        public ICommand DeleteEntryCommand { get; }
        public ICommand EditEntryCommand { get; }
        public ICommand CancelEditCommand { get; }
        public ICommand ExportCommand { get; }
        public ICommand SetCurrentTimeCommand { get; }
        public ICommand CopyPreviousEntryCommand { get; }
        public ICommand ApplyTemplateCommand { get; }

        public ObservableCollection<Models.ShiftTemplate> ShiftTemplates
        {
            get => _shiftTemplates;
            private set => SetProperty(ref _shiftTemplates, value);
        }

        public Models.ShiftTemplate? SelectedTemplate
        {
            get => _selectedTemplate;
            set => SetProperty(ref _selectedTemplate, value);
        }

        private void RaiseCanExecuteChanged(ICommand? command)
        {
            if (command == null) return;
            
            switch (command)
            {
                case RelayCommand relayCommand:
                    relayCommand.RaiseCanExecuteChanged();
                    break;
                case AsyncRelayCommand asyncRelayCommand:
                    asyncRelayCommand.RaiseCanExecuteChanged();
                    break;
                case RelayCommand<WorkEntry> relayCommandT:
                    relayCommandT.RaiseCanExecuteChanged();
                    break;
                case AsyncRelayCommand<WorkEntry> asyncRelayCommandT:
                    asyncRelayCommandT.RaiseCanExecuteChanged();
                    break;
                case AsyncRelayCommand<string> asyncRelayCommandString:
                    asyncRelayCommandString.RaiseCanExecuteChanged();
                    break;
            }
        }

        private bool CanSave()
        {
            if (!StartTime.HasValue || !EndTime.HasValue)
                return false;
            
            if (!_validationService.IsTimeRangeValid(StartTime.Value, EndTime.Value))
                return false;

            if (!_validationService.IsDateValid(SelectedDate))
                return false;

            return true;
        }

        private async Task ValidateTimeRangeAsync()
        {
            _validationCancellationTokenSource?.Cancel();
            _validationCancellationTokenSource?.Dispose();
            _validationCancellationTokenSource = new CancellationTokenSource();
            var cancellationToken = _validationCancellationTokenSource.Token;

            ErrorMessage = null;

            if (!StartTime.HasValue || !EndTime.HasValue)
                return;

            if (!_validationService.IsTimeRangeValid(StartTime.Value, EndTime.Value))
            {
                if (EndTime.Value < StartTime.Value)
                {
                    // Суточная смена
                    var duration = TimeSpan.FromDays(1) - StartTime.Value + EndTime.Value;
                    if (duration > TimeSpan.FromHours(24))
                    {
                        ErrorMessage = "Длительность суточной смены не может превышать 24 часа";
                    }
                }
                else if (EndTime.Value == StartTime.Value)
                {
                    ErrorMessage = "Время окончания должно отличаться от времени начала";
                }
                else
                {
                    ErrorMessage = "Длительность не может превышать 24 часа";
                }
                return;
            }

            if (!_validationService.IsDateValid(SelectedDate))
            {
                ErrorMessage = "Нельзя добавлять записи на будущие даты";
                return;
            }

            try
            {
                if (await _validationService.HasTimeOverlapAsync(SelectedDate, StartTime.Value, EndTime.Value, _editingEntry?.Id, cancellationToken))
                {
                    ErrorMessage = "Временной интервал пересекается с существующей записью";
                }
            }
            catch (OperationCanceledException)
            {
                // Игнорируем отмену валидации
            }
        }

        private async Task SaveEntryAsync()
        {
            if (!CanSave())
                return;

            if (_errorHandlingService != null)
            {
                await _errorHandlingService.HandleAsync(async () =>
                {
                    await SaveEntryInternalAsync();
                }, "Сохранение записи");
            }
            else
            {
                await SaveEntryInternalAsync();
            }
        }

        private async Task SaveEntryInternalAsync()
        {
            try
            {
                IsLoading = true;
                ErrorMessage = null;
                SuccessMessage = null;

                var entry = _editingEntry ?? new WorkEntry();
                entry.Date = SelectedDate.Date;
                entry.Start = StartTime!.Value;
                entry.End = EndTime!.Value;
                entry.Note = Note;
                entry.Category = SelectedCategory;

                await _workEntryService.SaveEntryAsync(entry, CancellationToken.None);

                _dateService.InvalidateDatesCache(SelectedDate);

                await LoadEntriesForDateAsync();
                await _dateService.RefreshDatesWithEntriesForMonthAsync(SelectedDate, CancellationToken.None);

                SuccessMessage = _editingEntry != null ? "Запись успешно обновлена" : "Запись успешно добавлена";
                
                await CheckWorkNormAsync();
                
                CancelEdit();
            }
            catch (WorkEntryValidationException ex)
            {
                _logger?.LogWarning("Ошибка валидации записи: {Errors}", string.Join("; ", ex.ValidationErrors));
                ErrorMessage = string.Join("; ", ex.ValidationErrors);
            }
            catch (DatabaseException ex)
            {
                _logger?.LogError(ex, "Ошибка базы данных при сохранении записи");
                ErrorMessage = $"Ошибка базы данных: {ex.Message}";
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при сохранении записи");
                ErrorMessage = $"Ошибка при сохранении: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void EditEntry(WorkEntry? entry)
        {
            if (entry == null)
                return;

            _editingEntry = entry;
            StartTime = entry.Start;
            EndTime = entry.End;
            Note = entry.Note;
            SelectedCategory = entry.Category;
            RaisePropertyChanged(nameof(IsEditing));
            RaiseCanExecuteChanged(CancelEditCommand);
            RaiseCanExecuteChanged(SaveCommand);
        }

        private void CancelEdit()
        {
            _editingEntry = null;
            StartTime = null;
            EndTime = null;
            Note = null;
            SelectedCategory = "Дежурство";
            ErrorMessage = null;
            RaisePropertyChanged(nameof(IsEditing));
            RaiseCanExecuteChanged(CancelEditCommand);
            RaiseCanExecuteChanged(SaveCommand);
        }

        private async Task DeleteEntryAsync(WorkEntry? entry)
        {
            if (entry == null)
                return;

            if (_errorHandlingService != null)
            {
                await _errorHandlingService.HandleAsync(async () =>
                {
                    await DeleteEntryInternalAsync(entry);
                }, "Удаление записи");
            }
            else
            {
                await DeleteEntryInternalAsync(entry);
            }
        }

        private async Task DeleteEntryInternalAsync(WorkEntry entry)
        {
            try
            {
                IsLoading = true;
                ErrorMessage = null;
                SuccessMessage = null;

                await _workEntryService.DeleteEntryAsync(entry.Id, CancellationToken.None);

                _dateService.InvalidateDatesCache(SelectedDate);

                await LoadEntriesForDateAsync();
                await _dateService.RefreshDatesWithEntriesForMonthAsync(SelectedDate, CancellationToken.None);

                SuccessMessage = "Запись успешно удалена";
            }
            catch (DatabaseException ex)
            {
                _logger?.LogError(ex, "Ошибка базы данных при удалении записи");
                ErrorMessage = $"Ошибка базы данных: {ex.Message}";
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при удалении записи");
                ErrorMessage = $"Ошибка при удалении: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadEntriesForDateAsync()
        {
            try
            {
                IsLoading = true;
                var entries = await _workEntryService.GetEntriesByDateAsync(SelectedDate, CancellationToken.None);
                
                EntriesForSelectedDate.Clear();
                foreach (var entry in entries)
                {
                    EntriesForSelectedDate.Add(entry);
                }
            }
            catch (DatabaseException ex)
            {
                _logger?.LogError(ex, "Ошибка базы данных при загрузке записей");
                ErrorMessage = $"Ошибка базы данных: {ex.Message}";
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при загрузке записей");
                ErrorMessage = $"Ошибка при загрузке данных: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        public async Task<TimeSpan> GetTotalHoursForRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
        {
            var entries = await _workEntryService.GetEntriesByRangeAsync(from, to, cancellationToken);
            return entries.Aggregate(TimeSpan.Zero, (sum, e) => sum + e.Duration);
        }

        public async Task RefreshDatesWithEntriesForMonthAsync(DateTime dateInMonth, CancellationToken cancellationToken = default)
        {
            try
            {
                var month = new DateTime(dateInMonth.Year, dateInMonth.Month, 1);
                var dates = await _dateService.GetDatesWithEntriesAsync(dateInMonth, cancellationToken) ?? new HashSet<DateTime>();
                _datesWithEntriesByMonth[month] = dates;
                var currentMonth = new DateTime(SelectedDate.Year, SelectedDate.Month, 1);
                if (month == currentMonth)
                {
                    DatesWithEntries = dates;
                }
                RaisePropertyChanged(nameof(DatesWithEntries));
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при обновлении дат с записями");
            }
        }

        private async Task ExportDataAsync(string? format)
        {
            // Этот метод будет вызываться из UI с FileSavePicker
            // Пока оставляем пустым, реализация будет в MainWindow
            await Task.CompletedTask;
        }

        public async Task ExportDataAsync(string? format, string filePath)
        {
            if (_exportService == null)
            {
                ErrorMessage = "Сервис экспорта не доступен";
                return;
            }

            if (_errorHandlingService != null)
            {
                await _errorHandlingService.HandleAsync(async () =>
                {
                    await ExportDataInternalAsync(format, filePath);
                }, "Экспорт данных");
            }
            else
            {
                await ExportDataInternalAsync(format, filePath);
            }
        }

        private async Task ExportDataInternalAsync(string? format, string filePath)
        {
            try
            {
                IsLoading = true;
                ErrorMessage = null;
                SuccessMessage = null;

                var from = new DateTime(SelectedDate.Year, SelectedDate.Month, 1);
                var to = from.AddMonths(1).AddDays(-1);

                if (_exportService == null)
                {
                    throw new InvalidOperationException("Сервис экспорта не доступен");
                }

                string result;
                if (format?.ToLowerInvariant() == "csv")
                {
                    result = await _exportService.ExportToCsvAsync(from, to, filePath, CancellationToken.None);
                }
                else if (format?.ToLowerInvariant() == "excel")
                {
                    result = await _exportService.ExportToExcelAsync(from, to, filePath, CancellationToken.None);
                }
                else if (format?.ToLowerInvariant() == "pdf")
                {
                    result = await _exportService.ExportToPdfAsync(from, to, filePath, CancellationToken.None);
                }
                else
                {
                    result = await _exportService.ExportToJsonAsync(from, to, filePath, CancellationToken.None);
                }

                _logger?.LogInformation("Данные экспортированы: {Format} в {FilePath}", format, filePath);
                SuccessMessage = $"Данные успешно экспортированы в {format?.ToUpperInvariant() ?? "JSON"}";
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при экспорте данных");
                ErrorMessage = $"Ошибка при экспорте: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void SetCurrentTime()
        {
            var now = DateTime.Now;
            StartTime = now.TimeOfDay;
            EndTime = now.TimeOfDay;
        }

        private void CopyPreviousEntry()
        {
            if (EntriesForSelectedDate.Count > 0)
            {
                var lastEntry = EntriesForSelectedDate.OrderByDescending(e => e.Start).First();
                StartTime = lastEntry.Start;
                EndTime = lastEntry.End;
                Note = lastEntry.Note;
            }
        }

        private async Task CheckWorkNormAsync()
        {
            if (_workNormService == null || _configurationService == null || _notificationService == null)
                return;

            if (_disposalTokenSource?.IsCancellationRequested == true)
                return;

            var settings = _configurationService.GetSettings();
            if (!settings.OvertimeNotificationEnabled)
                return;

            try
            {
                var result = await _workNormService.CheckDailyNormAsync(SelectedDate, _disposalTokenSource?.Token ?? CancellationToken.None);
                
                if (_disposalTokenSource?.IsCancellationRequested == true)
                    return;

                if (result.ExceedsThreshold && result.Overtime > TimeSpan.Zero)
                {
                    var overtimeHours = (int)result.Overtime.TotalHours;
                    var overtimeMinutes = result.Overtime.Minutes;
                    var message = $"Переработка за день: {overtimeHours} ч {overtimeMinutes} мин ({result.OvertimePercentage:F1}%)";
                    
                    await _notificationService.ShowWarningAsync("Превышение нормы", message);
                }
            }
            catch (OperationCanceledException)
            {
                // Игнорируем отмену
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при проверке нормы");
            }
        }

        public async Task CheckWorkNormOnLoadAsync()
        {
            await CheckWorkNormAsync();
        }

        public void CancelAllOperations()
        {
            _disposalTokenSource?.Cancel();
            _validationCancellationTokenSource?.Cancel();
        }

        public async Task ImportDataAsync(string filePath, string format)
        {
            if (_importService == null)
            {
                ErrorMessage = "Сервис импорта не доступен";
                return;
            }

            if (_errorHandlingService != null)
            {
                await _errorHandlingService.HandleAsync(async () =>
                {
                    await ImportDataInternalAsync(filePath, format);
                }, "Импорт данных");
            }
            else
            {
                await ImportDataInternalAsync(filePath, format);
            }
        }

        private async Task ImportDataInternalAsync(string filePath, string format)
        {
            try
            {
                IsLoading = true;
                ErrorMessage = null;
                SuccessMessage = null;

                CheckClock.Models.ImportResult importResult;
                
                if (format == ".csv" || format == "csv")
                {
                    importResult = await _importService!.ImportFromCsvAsync(filePath, CancellationToken.None);
                }
                else if (format == ".json" || format == "json")
                {
                    importResult = await _importService!.ImportFromJsonAsync(filePath, CancellationToken.None);
                }
                else
                {
                    ErrorMessage = $"Неподдерживаемый формат: {format}";
                    return;
                }

                if (importResult.ErrorRecords > 0 && importResult.ImportedEntries.Count == 0)
                {
                    ErrorMessage = $"Ошибка импорта: {string.Join("; ", importResult.Errors.Take(5))}";
                    return;
                }

                if (importResult.ImportedEntries.Count == 0)
                {
                    ErrorMessage = "Нет данных для импорта";
                    return;
                }

                var resolution = Services.ImportConflictResolution.Skip;
                if (importResult.ImportedEntries.Any())
                {
                    var hasConflicts = false;
                    foreach (var entry in importResult.ImportedEntries)
                    {
                        var hasOverlap = await _validationService.HasTimeOverlapAsync(
                            entry.Date, entry.Start, entry.End, null, CancellationToken.None);
                        if (hasOverlap)
                        {
                            hasConflicts = true;
                            break;
                        }
                    }

                    if (hasConflicts && _notificationService != null)
                    {
                        await _notificationService.ShowWarningAsync(
                            "Конфликты при импорте",
                            "Обнаружены пересекающиеся записи. Будет использован режим 'Пропустить'.");
                        resolution = Services.ImportConflictResolution.Skip;
                    }
                }

                var finalResult = await _importService.ImportEntriesAsync(
                    importResult.ImportedEntries, resolution, CancellationToken.None);

                _dateService.InvalidateDatesCache(SelectedDate);
                await LoadEntriesForDateAsync();
                await _dateService.RefreshDatesWithEntriesForMonthAsync(SelectedDate, CancellationToken.None);

                var message = $"Импортировано: {finalResult.SuccessfulRecords}";
                if (finalResult.SkippedRecords > 0)
                {
                    message += $", пропущено: {finalResult.SkippedRecords}";
                }
                if (finalResult.ErrorRecords > 0)
                {
                    message += $", ошибок: {finalResult.ErrorRecords}";
                }

                SuccessMessage = message;
                _logger?.LogInformation("Импорт завершен: {Message}", message);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при импорте данных");
                ErrorMessage = $"Ошибка при импорте: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        public async Task LoadShiftTemplatesAsync()
        {
            if (_shiftTemplateService == null)
                return;

            try
            {
                var templates = await _shiftTemplateService.GetAllTemplatesAsync(CancellationToken.None);
                ShiftTemplates.Clear();
                foreach (var template in templates)
                {
                    ShiftTemplates.Add(template);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при загрузке шаблонов смен");
            }
        }

        private void ApplyTemplate(Models.ShiftTemplate? template)
        {
            if (template == null)
                return;

            StartTime = template.Start;
            EndTime = template.End;
            SelectedCategory = template.Category;
            SelectedTemplate = template;
        }
    }
}
