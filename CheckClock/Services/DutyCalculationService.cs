using CheckClock.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public interface IDutyCalculationService
    {
        Task<TimeSpan> CalculateNightHoursAsync(WorkEntry entry, CancellationToken cancellationToken = default);
    }

    public class DutyCalculationService : IDutyCalculationService
    {
        private readonly IConfigurationService _configurationService;
        private readonly ILogger<DutyCalculationService>? _logger;

        public DutyCalculationService(
            IConfigurationService configurationService,
            ILogger<DutyCalculationService>? logger = null)
        {
            _configurationService = configurationService ?? throw new ArgumentNullException(nameof(configurationService));
            _logger = logger;
        }

        public Task<TimeSpan> CalculateNightHoursAsync(WorkEntry entry, CancellationToken cancellationToken = default)
        {
            var settings = _configurationService.GetSettings();
            var nightHours = entry.CalculateNightHours(settings.NightStart, settings.NightEnd);
            return Task.FromResult(nightHours);
        }
    }
}

