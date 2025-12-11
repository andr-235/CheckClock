using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CheckClock.Models;

namespace CheckClock.Repositories
{
    /// <summary>
    /// Интерфейс репозитория для работы с записями о рабочем времени
    /// </summary>
    public interface IWorkEntryRepository
    {
        /// <summary>
        /// Добавляет или обновляет запись о рабочем времени
        /// </summary>
        Task AddOrUpdateAsync(WorkEntry entry, CancellationToken cancellationToken = default);

        /// <summary>
        /// Получает все записи за указанную дату
        /// </summary>
        Task<List<WorkEntry>> GetByDateAsync(DateTime date, CancellationToken cancellationToken = default);

        /// <summary>
        /// Получает все записи за указанный диапазон дат
        /// Используется для статистики (например, за месяц)
        /// </summary>
        Task<List<WorkEntry>> GetRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

        /// <summary>
        /// Получает записи за указанный диапазон дат с пагинацией
        /// </summary>
        IAsyncEnumerable<WorkEntry> GetRangeAsyncEnumerable(DateTime from, DateTime to, int? skip = null, int? take = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Удаляет запись по идентификатору
        /// </summary>
        Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    }
}

