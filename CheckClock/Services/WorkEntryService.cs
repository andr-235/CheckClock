using CheckClock.Exceptions;
using CheckClock.Models;
using CheckClock.Repositories;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public class WorkEntryService : IWorkEntryService
    {
        private readonly IWorkEntryRepository _repository;
        private readonly IWorkEntryValidationService _validationService;
        private readonly IRetryService? _retryService;
        private readonly ILogger<WorkEntryService>? _logger;

        public WorkEntryService(
            IWorkEntryRepository repository,
            IWorkEntryValidationService validationService,
            IRetryService? retryService = null,
            ILogger<WorkEntryService>? logger = null)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _validationService = validationService ?? throw new ArgumentNullException(nameof(validationService));
            _retryService = retryService;
            _logger = logger;
        }

        public ValidationResult ValidateEntry(WorkEntry entry)
        {
            return _validationService.ValidateEntry(entry);
        }

        public async Task<WorkEntry> SaveEntryAsync(WorkEntry entry, CancellationToken cancellationToken = default)
        {
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            var validationResult = _validationService.ValidateEntry(entry);
            if (!validationResult.IsValid)
            {
                throw new WorkEntryValidationException(validationResult.Errors);
            }

            var hasOverlap = await _validationService.HasTimeOverlapAsync(entry.Date, entry.Start, entry.End, entry.Id, cancellationToken);
            if (hasOverlap)
            {
                throw new WorkEntryValidationException(new[] { "Временной интервал пересекается с существующей записью" });
            }

            await _repository.AddOrUpdateAsync(entry, cancellationToken);

            _logger?.LogInformation("Запись сохранена: {Date} {Start}-{End}", entry.Date, entry.Start, entry.End);

            return entry;
        }

        public async Task DeleteEntryAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (_retryService != null)
            {
                await _retryService.ExecuteWithRetryAsync(
                    async ct => await _repository.DeleteAsync(id, ct),
                    maxRetries: 3,
                    cancellationToken: cancellationToken);
            }
            else
            {
                await _repository.DeleteAsync(id, cancellationToken);
            }
            _logger?.LogInformation("Запись удалена: {Id}", id);
        }

        public async Task<List<WorkEntry>> GetEntriesByDateAsync(DateTime date, CancellationToken cancellationToken = default)
        {
            return await _repository.GetByDateAsync(date, cancellationToken);
        }

        public async Task<List<WorkEntry>> GetEntriesByRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
        {
            return await _repository.GetRangeAsync(from, to, cancellationToken);
        }

        public async Task<bool> HasTimeOverlapAsync(DateTime date, TimeSpan start, TimeSpan end, Guid? excludeId = null, CancellationToken cancellationToken = default)
        {
            return await _validationService.HasTimeOverlapAsync(date, start, end, excludeId, cancellationToken);
        }
    }
}

