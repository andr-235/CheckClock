using CheckClock.Models;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    /// <summary>
    /// Интерфейс сервиса для управления настройками приложения
    /// </summary>
    public interface IConfigurationService
    {
        /// <summary>
        /// Получает текущие настройки приложения
        /// </summary>
        /// <returns>Текущие настройки</returns>
        AppSettings GetSettings();

        /// <summary>
        /// Сохраняет настройки приложения
        /// </summary>
        /// <param name="settings">Настройки для сохранения</param>
        Task SaveSettingsAsync(AppSettings settings);

        /// <summary>
        /// Загружает настройки приложения из файла
        /// </summary>
        Task LoadSettingsAsync();

        /// <summary>
        /// Сбрасывает настройки к значениям по умолчанию
        /// </summary>
        void ResetToDefaults();
    }
}

