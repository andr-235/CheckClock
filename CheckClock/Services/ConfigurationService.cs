using CheckClock.Models;
using Microsoft.Extensions.Logging;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Windows.Storage;

namespace CheckClock.Services
{
    public class ConfigurationService : IConfigurationService
    {
        private readonly ILogger<ConfigurationService>? _logger;
        private AppSettings _settings;
        private const string SettingsFileName = "appsettings.json";
        private readonly string _settingsPath;

        public ConfigurationService(ILogger<ConfigurationService>? logger = null)
        {
            _logger = logger;
            var localFolder = ApplicationData.Current.LocalFolder.Path;
            _settingsPath = Path.Combine(localFolder, SettingsFileName);
            _settings = new AppSettings();
        }

        public AppSettings GetSettings()
        {
            return _settings;
        }

        public async Task LoadSettingsAsync()
        {
            try
            {
                if (File.Exists(_settingsPath))
                {
                    var json = await File.ReadAllTextAsync(_settingsPath);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json);
                    if (settings != null)
                    {
                        _settings = settings;
                        ValidateSettings(_settings);
                    }
                    else
                    {
                        _logger?.LogWarning("Не удалось десериализовать настройки, используются значения по умолчанию");
                        _settings = new AppSettings();
                    }
                }
                else
                {
                    _settings = new AppSettings();
                    await SaveSettingsAsync(_settings);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при загрузке настроек");
                _settings = new AppSettings();
            }
        }

        public async Task SaveSettingsAsync(AppSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            ValidateSettings(settings);

            try
            {
                var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(_settingsPath, json);
                _settings = settings;
                _logger?.LogInformation("Настройки сохранены");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при сохранении настроек");
                throw;
            }
        }

        public void ResetToDefaults()
        {
            _settings = new AppSettings();
        }

        private void ValidateSettings(AppSettings settings)
        {
            var validationContext = new ValidationContext(settings);
            var validationResults = new System.Collections.Generic.List<System.ComponentModel.DataAnnotations.ValidationResult>();
            
            if (!Validator.TryValidateObject(settings, validationContext, validationResults, true))
            {
                var errors = string.Join("; ", validationResults.Select(r => r.ErrorMessage ?? string.Empty).Where(e => !string.IsNullOrEmpty(e)));
                _logger?.LogWarning("Ошибки валидации настроек: {Errors}", errors);
                throw new ValidationException($"Ошибки валидации настроек: {errors}");
            }
        }
    }
}

