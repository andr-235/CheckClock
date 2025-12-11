using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CheckClock.Commands;
using CheckClock.Models;
using CheckClock.Services;
using Microsoft.Extensions.Logging;

namespace CheckClock.ViewModels
{
    public class StatisticsViewModel : ViewModelBase
    {
        private readonly IWorkEntryService _workEntryService;
        private readonly IErrorHandlingService? _errorHandlingService;
        private readonly ILogger<StatisticsViewModel>? _logger;
        private DateTime _startDate;
        private DateTime _endDate;
        private TimeSpan _totalHours;
        private int _totalDays;
        private bool _isLoading;
        private TimeSpan _averageHoursPerDay;
        private double _maxHoursForVisualization;
        private string _viewMode = "Daily";
        private ObservableCollection<WeeklyStatistic> _weeklyStatistics = new();
        private ObservableCollection<MonthlyStatistic> _monthlyStatistics = new();
        private TimeSpan _totalNightHours;
        private readonly IDutyCalculationService? _dutyCalculationService;
        private readonly IConfigurationService? _configurationService;

        public StatisticsViewModel(
            IWorkEntryService workEntryService,
            IErrorHandlingService? errorHandlingService = null,
            ILogger<StatisticsViewModel>? logger = null,
            IDutyCalculationService? dutyCalculationService = null,
            IConfigurationService? configurationService = null)
        {
            _workEntryService = workEntryService ?? throw new ArgumentNullException(nameof(workEntryService));
            _errorHandlingService = errorHandlingService;
            _logger = logger;
            _dutyCalculationService = dutyCalculationService;
            _configurationService = configurationService;
            _startDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            _endDate = DateTime.Today;

            DailyStatistics = new ObservableCollection<DailyStatistic>();
            WeeklyStatistics = new ObservableCollection<WeeklyStatistic>();
            MonthlyStatistics = new ObservableCollection<MonthlyStatistic>();
            RefreshCommand = new AsyncRelayCommand(LoadStatisticsAsync);

            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "H", location = "StatisticsViewModel.cs:41", message = "Before LoadStatisticsAsync", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            _ = LoadStatisticsAsync();
        }

        public DateTime StartDate
        {
            get => _startDate;
            set
            {
                if (SetProperty(ref _startDate, value))
                {
                    _ = LoadStatisticsAsync();
                }
            }
        }

        public DateTime EndDate
        {
            get => _endDate;
            set
            {
                if (SetProperty(ref _endDate, value))
                {
                    _ = LoadStatisticsAsync();
                }
            }
        }

        public TimeSpan TotalHours
        {
            get => _totalHours;
            private set => SetProperty(ref _totalHours, value);
        }

        public int TotalDays
        {
            get => _totalDays;
            private set => SetProperty(ref _totalDays, value);
        }

        public TimeSpan AverageHoursPerDay
        {
            get => _averageHoursPerDay;
            private set => SetProperty(ref _averageHoursPerDay, value);
        }

        public TimeSpan TotalNightHours
        {
            get => _totalNightHours;
            private set => SetProperty(ref _totalNightHours, value);
        }

        public double MaxHoursForVisualization
        {
            get => _maxHoursForVisualization;
            private set => SetProperty(ref _maxHoursForVisualization, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            private set => SetProperty(ref _isLoading, value);
        }

        public ObservableCollection<DailyStatistic> DailyStatistics { get; }
        
        public ObservableCollection<WeeklyStatistic> WeeklyStatistics
        {
            get => _weeklyStatistics;
            private set => SetProperty(ref _weeklyStatistics, value);
        }
        
        public ObservableCollection<MonthlyStatistic> MonthlyStatistics
        {
            get => _monthlyStatistics;
            private set => SetProperty(ref _monthlyStatistics, value);
        }

        public string ViewMode
        {
            get => _viewMode;
            set
            {
                if (SetProperty(ref _viewMode, value))
                {
                    _ = LoadStatisticsAsync();
                }
            }
        }

        public ICommand RefreshCommand { get; }

        private async Task LoadStatisticsAsync()
        {
            if (_errorHandlingService != null)
            {
                await _errorHandlingService.HandleAsync(async () =>
                {
                    await LoadStatisticsInternalAsync();
                }, "Загрузка статистики");
            }
            else
            {
                await LoadStatisticsInternalAsync();
            }
        }

        private async Task LoadStatisticsInternalAsync()
        {
            try
            {
                IsLoading = true;

                var entries = await _workEntryService.GetEntriesByRangeAsync(StartDate.Date, EndDate.Date, CancellationToken.None);

                if (ViewMode == "Daily")
                {
                    LoadDailyStatistics(entries);
                }
                else if (ViewMode == "Weekly")
                {
                    LoadWeeklyStatistics(entries);
                }
                else if (ViewMode == "Monthly")
                {
                    LoadMonthlyStatistics(entries);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при загрузке статистики");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void LoadDailyStatistics(List<WorkEntry> entries)
        {
            var grouped = entries.GroupBy(e => e.Date.Date).OrderBy(g => g.Key);

            DailyStatistics.Clear();

            var total = TimeSpan.Zero;
            var totalNight = TimeSpan.Zero;
            var daysWithEntries = 0;

            foreach (var group in grouped)
            {
                var dayTotal = group.Aggregate(TimeSpan.Zero, (sum, e) => sum + e.Duration);
                total += dayTotal;
                daysWithEntries++;

                // Рассчитываем ночные часы для каждой записи
                if (_configurationService != null)
                {
                    var settings = _configurationService.GetSettings();
                    var dayNightHours = group.Aggregate(TimeSpan.Zero, (sum, e) => 
                        sum + e.CalculateNightHours(settings.NightStart, settings.NightEnd));
                    totalNight += dayNightHours;
                }

                DailyStatistics.Add(new DailyStatistic
                {
                    Date = group.Key,
                    TotalHours = dayTotal,
                    EntryCount = group.Count()
                });
            }

            TotalHours = total;
            TotalNightHours = totalNight;
            TotalDays = daysWithEntries;
            
            if (daysWithEntries > 0)
            {
                AverageHoursPerDay = TimeSpan.FromHours(total.TotalHours / daysWithEntries);
            }
            else
            {
                AverageHoursPerDay = TimeSpan.Zero;
            }

            if (DailyStatistics.Count > 0)
            {
                MaxHoursForVisualization = DailyStatistics.Max(d => d.TotalHours.TotalHours);
                if (MaxHoursForVisualization == 0) MaxHoursForVisualization = 1;
                
                foreach (var stat in DailyStatistics)
                {
                    stat.MaxHours = MaxHoursForVisualization;
                }
            }
        }

        private void LoadWeeklyStatistics(List<WorkEntry> entries)
        {
            var culture = CultureInfo.CurrentCulture;
            var calendar = culture.Calendar;
            
            var weeklyGroups = entries
                .GroupBy(e => GetWeekStart(e.Date, culture))
                .OrderBy(g => g.Key)
                .ToList();

            WeeklyStatistics.Clear();

            var total = TimeSpan.Zero;
            var weeksWithEntries = 0;

            foreach (var weekGroup in weeklyGroups)
            {
                var weekStart = weekGroup.Key;
                var weekEnd = weekStart.AddDays(6);
                var weekTotal = weekGroup.Aggregate(TimeSpan.Zero, (sum, e) => sum + e.Duration);
                var weekDays = weekGroup.Select(e => e.Date.Date).Distinct().Count();
                
                total += weekTotal;
                weeksWithEntries++;

                WeeklyStatistics.Add(new WeeklyStatistic
                {
                    WeekStart = weekStart,
                    WeekEnd = weekEnd,
                    TotalHours = weekTotal,
                    EntryCount = weekGroup.Count(),
                    DaysWithEntries = weekDays
                });
            }

            TotalHours = total;
            TotalDays = weeksWithEntries;

            if (WeeklyStatistics.Count > 0)
            {
                MaxHoursForVisualization = WeeklyStatistics.Max(w => w.TotalHours.TotalHours);
                if (MaxHoursForVisualization == 0) MaxHoursForVisualization = 1;
                
                foreach (var stat in WeeklyStatistics)
                {
                    stat.MaxHours = MaxHoursForVisualization;
                }
            }
        }

        private void LoadMonthlyStatistics(List<WorkEntry> entries)
        {
            var monthlyGroups = entries
                .GroupBy(e => new DateTime(e.Date.Year, e.Date.Month, 1))
                .OrderBy(g => g.Key)
                .ToList();

            MonthlyStatistics.Clear();

            var total = TimeSpan.Zero;
            var monthsWithEntries = 0;

            foreach (var monthGroup in monthlyGroups)
            {
                var monthTotal = monthGroup.Aggregate(TimeSpan.Zero, (sum, e) => sum + e.Duration);
                var monthDays = monthGroup.Select(e => e.Date.Date).Distinct().Count();
                
                total += monthTotal;
                monthsWithEntries++;

                MonthlyStatistics.Add(new MonthlyStatistic
                {
                    Month = monthGroup.Key,
                    TotalHours = monthTotal,
                    EntryCount = monthGroup.Count(),
                    DaysWithEntries = monthDays
                });
            }

            TotalHours = total;
            TotalDays = monthsWithEntries;

            if (MonthlyStatistics.Count > 0)
            {
                MaxHoursForVisualization = MonthlyStatistics.Max(m => m.TotalHours.TotalHours);
                if (MaxHoursForVisualization == 0) MaxHoursForVisualization = 1;
                
                foreach (var stat in MonthlyStatistics)
                {
                    stat.MaxHours = MaxHoursForVisualization;
                }
            }
        }

        private DateTime GetWeekStart(DateTime date, CultureInfo culture)
        {
            var dayOfWeek = culture.DateTimeFormat.FirstDayOfWeek;
            var diff = (7 + (date.DayOfWeek - dayOfWeek)) % 7;
            return date.AddDays(-diff).Date;
        }
    }

    public class DailyStatistic
    {
        public DateTime Date { get; set; }
        public TimeSpan TotalHours { get; set; }
        public int EntryCount { get; set; }
        public double MaxHours { get; set; }
        public double HoursPercentage => MaxHours > 0 ? (TotalHours.TotalHours / MaxHours) * 100 : 0;
    }
}
