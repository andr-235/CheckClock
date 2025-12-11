using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    /// <summary>
    /// Интерфейс сервиса для создания и восстановления резервных копий базы данных
    /// </summary>
    public interface IBackupService
    {
        /// <summary>
        /// Создает резервную копию базы данных
        /// </summary>
        /// <param name="backupPath">Путь для сохранения резервной копии</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        /// <returns>Путь к созданной резервной копии</returns>
        Task<string> CreateBackupAsync(string backupPath, CancellationToken cancellationToken = default);

        /// <summary>
        /// Восстанавливает базу данных из резервной копии
        /// </summary>
        /// <param name="backupPath">Путь к файлу резервной копии</param>
        /// <param name="cancellationToken">Токен отмены операции</param>
        Task RestoreBackupAsync(string backupPath, CancellationToken cancellationToken = default);
    }
}


