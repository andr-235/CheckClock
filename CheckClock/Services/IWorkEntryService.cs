using CheckClock.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    /// <summary>
    /// Интерфейс сервиса для работы с записями о рабочем времени
    /// </summary>
    public interface IWorkEntryService
    {
        /// <summary>
        /// Сохраняет запись о рабочем времени (создает новую или обновляет существующую)
        /// </summary>
        /// <param name="entry">Запись о рабочем времени</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        /// <returns>Сохраненная запись</returns>
        Task<WorkEntry> SaveEntryAsync(WorkEntry entry, CancellationToken cancellationToken = default);

        /// <summary>
        /// Удаляет запись о рабочем времени по идентификатору
        /// </summary>
        /// <param name="id">Идентификатор записи</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        Task DeleteEntryAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Получает все записи за указанную дату
        /// </summary>
        /// <param name="date">Дата для получения записей</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        /// <returns>Список записей за указанную дату</returns>
        Task<List<WorkEntry>> GetEntriesByDateAsync(DateTime date, CancellationToken cancellationToken = default);

        /// <summary>
        /// Получает все записи за указанный диапазон дат
        /// </summary>
        /// <param name="from">Начальная дата диапазона</param>
        /// <param name="to">Конечная дата диапазона</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        /// <returns>Список записей за указанный период</returns>
        Task<List<WorkEntry>> GetEntriesByRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

        /// <summary>
        /// Проверяет, пересекается ли указанный временной интервал с существующими записями
        /// </summary>
        /// <param name="date">Дата для проверки</param>
        /// <param name="start">Время начала</param>
        /// <param name="end">Время окончания</param>
        /// <param name="excludeId">Идентификатор записи, которую следует исключить из проверки (при редактировании)</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        /// <returns>True, если есть пересечение с существующими записями</returns>
        Task<bool> HasTimeOverlapAsync(DateTime date, TimeSpan start, TimeSpan end, Guid? excludeId = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Валидирует запись о рабочем времени
        /// </summary>
        /// <param name="entry">Запись для валидации</param>
        /// <returns>Результат валидации</returns>
        ValidationResult ValidateEntry(WorkEntry entry);
    }

    /// <summary>
    /// Результат валидации записи о рабочем времени
    /// </summary>
    public class ValidationResult
    {
        /// <summary>
        /// Указывает, является ли запись валидной
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// Список ошибок валидации
        /// </summary>
        public List<string> Errors { get; set; } = new();
    }
}

