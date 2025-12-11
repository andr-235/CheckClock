using System;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    /// <summary>
    /// Интерфейс сервиса для экспорта данных о рабочем времени
    /// </summary>
    public interface IExportService
    {
        /// <summary>
        /// Экспортирует данные в формат CSV
        /// </summary>
        /// <param name="from">Начальная дата диапазона</param>
        /// <param name="to">Конечная дата диапазона</param>
        /// <param name="filePath">Путь к файлу для сохранения</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        /// <returns>Путь к созданному файлу</returns>
        Task<string> ExportToCsvAsync(DateTime from, DateTime to, string filePath, CancellationToken cancellationToken = default);

        /// <summary>
        /// Экспортирует данные в формат JSON
        /// </summary>
        /// <param name="from">Начальная дата диапазона</param>
        /// <param name="to">Конечная дата диапазона</param>
        /// <param name="filePath">Путь к файлу для сохранения</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        /// <returns>Путь к созданному файлу</returns>
        Task<string> ExportToJsonAsync(DateTime from, DateTime to, string filePath, CancellationToken cancellationToken = default);

        /// <summary>
        /// Экспортирует данные в формат Excel
        /// </summary>
        /// <param name="from">Начальная дата диапазона</param>
        /// <param name="to">Конечная дата диапазона</param>
        /// <param name="filePath">Путь к файлу для сохранения</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        /// <returns>Путь к созданному файлу</returns>
        Task<string> ExportToExcelAsync(DateTime from, DateTime to, string filePath, CancellationToken cancellationToken = default);

        /// <summary>
        /// Экспортирует данные в формат PDF
        /// </summary>
        /// <param name="from">Начальная дата диапазона</param>
        /// <param name="to">Конечная дата диапазона</param>
        /// <param name="filePath">Путь к файлу для сохранения</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        /// <returns>Путь к созданному файлу</returns>
        Task<string> ExportToPdfAsync(DateTime from, DateTime to, string filePath, CancellationToken cancellationToken = default);
    }
}

