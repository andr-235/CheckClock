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
    public class WorkEntryValidationService : IWorkEntryValidationService
    {
        private readonly IWorkEntryRepository _repository;
        private readonly ILogger<WorkEntryValidationService>? _logger;

        public WorkEntryValidationService(
            IWorkEntryRepository repository,
            ILogger<WorkEntryValidationService>? logger = null)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _logger = logger;
        }

        public ValidationResult ValidateEntry(WorkEntry entry)
        {
            var result = new ValidationResult { IsValid = true };

            if (entry == null)
            {
                result.IsValid = false;
                result.Errors.Add("Запись не может быть null");
                return result;
            }

            var validationContext = new ValidationContext(entry);
            var validationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
            if (!Validator.TryValidateObject(entry, validationContext, validationResults, true))
            {
                result.IsValid = false;
                result.Errors.AddRange(validationResults.Select(r => r.ErrorMessage ?? string.Empty).Where(e => !string.IsNullOrEmpty(e)));
            }

            if (!IsTimeRangeValid(entry.Start, entry.End))
            {
                result.IsValid = false;
                if (entry.End < entry.Start)
                {
                    // Для суточных смен проверяем общую продолжительность
                    var duration = TimeSpan.FromDays(1) - entry.Start + entry.End;
                    if (duration > TimeSpan.FromHours(24))
                    {
                        result.Errors.Add("Длительность суточной смены не может превышать 24 часа");
                    }
                }
                else if (entry.End == entry.Start)
                {
                    result.Errors.Add("Время окончания должно отличаться от времени начала");
                }
                else if (entry.End - entry.Start > TimeSpan.FromHours(24))
                {
                    result.Errors.Add("Длительность не может превышать 24 часа");
                }
            }

            if (!IsDateValid(entry.Date))
            {
                result.IsValid = false;
                result.Errors.Add("Нельзя добавлять записи на будущие даты");
            }

            return result;
        }

        public async Task<bool> HasTimeOverlapAsync(DateTime date, TimeSpan start, TimeSpan end, Guid? excludeId = null, CancellationToken cancellationToken = default)
        {
            var entries = await _repository.GetByDateAsync(date, cancellationToken);

            foreach (var entry in entries)
            {
                if (excludeId.HasValue && entry.Id == excludeId.Value)
                    continue;

                // Проверка пересечения для обычных смен
                if (entry.End >= entry.Start && start >= end)
                {
                    // Новая запись - суточная, существующая - обычная
                    // Суточная смена пересекается с любой записью в этот день
                    return true;
                }
                else if (entry.End < entry.Start && start >= end)
                {
                    // Обе смены суточные - они пересекаются
                    return true;
                }
                else if (entry.End < entry.Start && start < end)
                {
                    // Существующая - суточная, новая - обычная
                    // Проверяем пересечение с первой частью суточной смены (до полуночи)
                    if (start < entry.End || end > entry.Start)
                        return true;
                }
                else if (start < entry.End && end > entry.Start)
                {
                    // Обе смены обычные
                    return true;
                }
            }

            return false;
        }

        public bool IsTimeRangeValid(TimeSpan start, TimeSpan end)
        {
            // Разрешаем end < start для суточных смен (переход через полночь)
            if (end < start)
            {
                // Для суточных смен проверяем, что общая продолжительность не превышает 24 часа
                var duration = TimeSpan.FromDays(1) - start + end;
                return duration <= TimeSpan.FromHours(24);
            }

            // Для обычных смен проверяем стандартные условия
            if (end - start > TimeSpan.FromHours(24))
                return false;

            return true;
        }

        public bool IsDateValid(DateTime date)
        {
            return date <= DateTime.Today;
        }
    }
}


