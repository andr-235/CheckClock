using CheckClock.Repositories;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public class DateService : IDateService
    {
        private readonly IWorkEntryRepository _repository;
        private readonly ICacheService _cacheService;
        private readonly ILogger<DateService>? _logger;

        public DateService(
            IWorkEntryRepository repository,
            ICacheService cacheService,
            ILogger<DateService>? logger = null)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
            _logger = logger;
        }

        public async Task<HashSet<DateTime>> GetDatesWithEntriesAsync(DateTime month, CancellationToken cancellationToken = default)
        {
            var startDate = new DateTime(month.Year, month.Month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var result = await _cacheService.GetOrSetDatesWithEntriesAsync(month, async () =>
            {
                var entries = await _repository.GetRangeAsync(startDate, endDate, cancellationToken);
                var dates = new HashSet<DateTime>(entries.Select(e => e.Date.Date));
                return dates;
            }, cancellationToken);
            return result;
        }

        public async Task RefreshDatesWithEntriesForMonthAsync(DateTime dateInMonth, CancellationToken cancellationToken = default)
        {
            try
            {
                var month = new DateTime(dateInMonth.Year, dateInMonth.Month, 1);
                InvalidateDatesCache(month);
                await GetDatesWithEntriesAsync(month, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при обновлении дат с записями");
                throw;
            }
        }

        public void InvalidateDatesCache(DateTime? month = null)
        {
            _cacheService.InvalidateDatesCache(month);
        }
    }
}


