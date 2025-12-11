using CheckClock.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    /// <summary>
    /// Интерфейс сервиса валидации записей о рабочем времени
    /// </summary>
    public interface IWorkEntryValidationService
    {
        /// <summary>
        /// Валидирует запись о рабочем времени
        /// </summary>
        /// <param name="entry">Запись для валидации</param>
        /// <returns>Результат валидации</returns>
        ValidationResult ValidateEntry(WorkEntry entry);

        /// <summary>
        /// Проверяет, пересекается ли указанный временной интервал с существующими записями
        /// </summary>
        /// <param name="date">Дата для проверки</param>
        /// <param name="start">Время начала</param>
        /// <param name="end">Время окончания</param>
        /// <param name="excludeId">Идентификатор записи, которую следует исключить из проверки</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        /// <returns>True, если есть пересечение</returns>
        Task<bool> HasTimeOverlapAsync(DateTime date, TimeSpan start, TimeSpan end, Guid? excludeId = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Проверяет валидность временного диапазона
        /// </summary>
        /// <param name="start">Время начала</param>
        /// <param name="end">Время окончания</param>
        /// <returns>True, если диапазон валиден</returns>
        bool IsTimeRangeValid(TimeSpan start, TimeSpan end);

        /// <summary>
        /// Проверяет валидность даты (не должна быть в будущем)
        /// </summary>
        /// <param name="date">Дата для проверки</param>
        /// <returns>True, если дата валидна</returns>
        bool IsDateValid(DateTime date);
    }
}


