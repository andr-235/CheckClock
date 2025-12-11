using CheckClock.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public class WorkNormService : IWorkNormService
    {
        private readonly IWorkEntryService _workEntryService;
        private readonly IConfigurationService _configurationService;
        private readonly ILogger<WorkNormService>? _logger;

        public WorkNormService(
            IWorkEntryService workEntryService,
            IConfigurationService configurationService,
            ILogger<WorkNormService>? logger = null)
        {
            _workEntryService = workEntryService ?? throw new ArgumentNullException(nameof(workEntryService));
            _configurationService = configurationService ?? throw new ArgumentNullException(nameof(configurationService));
            _logger = logger;
        }

        public async Task<WorkNormResult> CheckDailyNormAsync(DateTime date, CancellationToken cancellationToken = default)
        {
            var settings = _configurationService.GetSettings();
            var normHours = settings.DailyWorkHours;

            if (!normHours.HasValue)
            {
                return new WorkNormResult
                {
                    IsNormMet = true,
                    ActualHours = TimeSpan.Zero,
                    NormHours = null,
                    Overtime = TimeSpan.Zero,
                    OvertimePercentage = 0,
                    ExceedsThreshold = false
                };
            }

            var entries = await _workEntryService.GetEntriesByDateAsync(date.Date, cancellationToken);
            var actualHours = entries.Aggregate(TimeSpan.Zero, (sum, e) => sum + e.Duration);

            var overtime = actualHours > normHours.Value 
                ? actualHours - normHours.Value 
                : TimeSpan.Zero;

            var overtimePercentage = normHours.Value.TotalHours > 0
                ? (overtime.TotalHours / normHours.Value.TotalHours) * 100
                : 0;

            var threshold = settings.OvertimeThreshold;
            var exceedsThreshold = overtimePercentage >= threshold;

            return new WorkNormResult
            {
                IsNormMet = actualHours <= normHours.Value,
                ActualHours = actualHours,
                NormHours = normHours,
                Overtime = overtime,
                OvertimePercentage = overtimePercentage,
                ExceedsThreshold = exceedsThreshold
            };
        }

        public async Task<WorkNormResult> CheckWeeklyNormAsync(DateTime weekStart, CancellationToken cancellationToken = default)
        {
            var settings = _configurationService.GetSettings();
            var normHours = settings.WeeklyWorkHours;

            if (!normHours.HasValue)
            {
                return new WorkNormResult
                {
                    IsNormMet = true,
                    ActualHours = TimeSpan.Zero,
                    NormHours = null,
                    Overtime = TimeSpan.Zero,
                    OvertimePercentage = 0,
                    ExceedsThreshold = false
                };
            }

            var weekEnd = weekStart.Date.AddDays(6);
            var entries = await _workEntryService.GetEntriesByRangeAsync(weekStart.Date, weekEnd, cancellationToken);
            var actualHours = entries.Aggregate(TimeSpan.Zero, (sum, e) => sum + e.Duration);

            var overtime = actualHours > normHours.Value 
                ? actualHours - normHours.Value 
                : TimeSpan.Zero;

            var overtimePercentage = normHours.Value.TotalHours > 0
                ? (overtime.TotalHours / normHours.Value.TotalHours) * 100
                : 0;

            var threshold = settings.OvertimeThreshold;
            var exceedsThreshold = overtimePercentage >= threshold;

            return new WorkNormResult
            {
                IsNormMet = actualHours <= normHours.Value,
                ActualHours = actualHours,
                NormHours = normHours,
                Overtime = overtime,
                OvertimePercentage = overtimePercentage,
                ExceedsThreshold = exceedsThreshold
            };
        }

        public async Task<TimeSpan> GetOvertimeAsync(DateTime date, CancellationToken cancellationToken = default)
        {
            var result = await CheckDailyNormAsync(date, cancellationToken);
            return result.Overtime;
        }

        public async Task<TimeSpan> GetWeeklyOvertimeAsync(DateTime weekStart, CancellationToken cancellationToken = default)
        {
            var result = await CheckWeeklyNormAsync(weekStart, cancellationToken);
            return result.Overtime;
        }
    }
}

