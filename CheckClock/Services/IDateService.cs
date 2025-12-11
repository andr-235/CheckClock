using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    /// <summary>
    /// Интерфейс сервиса для работы с датами и кэшированием
    /// </summary>
    public interface IDateService
    {
        /// <summary>
        /// Получает множество дат, для которых есть записи о рабочем времени в указанном месяце
        /// </summary>
        /// <param name="month">Месяц для получения дат</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        /// <returns>Множество дат с записями</returns>
        Task<HashSet<DateTime>> GetDatesWithEntriesAsync(DateTime month, CancellationToken cancellationToken = default);

        /// <summary>
        /// Обновляет кэш дат с записями для указанного месяца
        /// </summary>
        /// <param name="dateInMonth">Дата в месяце для обновления</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        Task RefreshDatesWithEntriesForMonthAsync(DateTime dateInMonth, CancellationToken cancellationToken = default);

        /// <summary>
        /// Инвалидирует кэш дат для указанного месяца или для всех месяцев
        /// </summary>
        /// <param name="month">Месяц для инвалидации кэша, или null для инвалидации всего кэша</param>
        void InvalidateDatesCache(DateTime? month = null);
    }
}


