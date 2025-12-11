using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace CheckClock.Services
{
    public class HolidayService : IHolidayService
    {
        private readonly HashSet<DateTime> _holidays = new();
        private readonly HolidayConfiguration _configuration;
        private readonly ILogger<HolidayService>? _logger;

        public HolidayService(ILogger<HolidayService>? logger = null)
        {
            _logger = logger;
            _configuration = LoadConfiguration();
            InitializeHolidays();
        }

        private HolidayConfiguration LoadConfiguration()
        {
            try
            {
                var configPath = Path.Combine(AppContext.BaseDirectory, "holidays.json");
                if (File.Exists(configPath))
                {
                    var json = File.ReadAllText(configPath);
                    var config = JsonSerializer.Deserialize<HolidayConfiguration>(json);
                    if (config != null)
                    {
                        _logger?.LogInformation("Загружена конфигурация праздников для региона {Region}", config.Region);
                        return config;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Не удалось загрузить конфигурацию праздников, используются значения по умолчанию");
            }

            return GetDefaultConfiguration();
        }

        private HolidayConfiguration GetDefaultConfiguration()
        {
            return new HolidayConfiguration
            {
                Region = "RU",
                Holidays = new List<HolidayDate>
                {
                    new() { Month = 1, Day = 1, Name = "Новый год" },
                    new() { Month = 1, Day = 2, Name = "Новогодние каникулы" },
                    new() { Month = 1, Day = 3, Name = "Новогодние каникулы" },
                    new() { Month = 1, Day = 4, Name = "Новогодние каникулы" },
                    new() { Month = 1, Day = 5, Name = "Новогодние каникулы" },
                    new() { Month = 1, Day = 6, Name = "Новогодние каникулы" },
                    new() { Month = 1, Day = 7, Name = "Рождество Христово" },
                    new() { Month = 1, Day = 8, Name = "Новогодние каникулы" },
                    new() { Month = 2, Day = 23, Name = "День защитника Отечества" },
                    new() { Month = 3, Day = 8, Name = "Международный женский день" },
                    new() { Month = 5, Day = 1, Name = "Праздник Весны и Труда" },
                    new() { Month = 5, Day = 9, Name = "День Победы" },
                    new() { Month = 6, Day = 12, Name = "День России" },
                    new() { Month = 11, Day = 4, Name = "День народного единства" }
                }
            };
        }

        private void InitializeHolidays()
        {
            var currentYear = DateTime.Now.Year;
            var startYear = currentYear - 1;
            var endYear = currentYear + 1;

            for (int year = startYear; year <= endYear; year++)
            {
                foreach (var holiday in _configuration.Holidays)
                {
                    try
                    {
                        _holidays.Add(new DateTime(year, holiday.Month, holiday.Day));
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        _logger?.LogWarning("Некорректная дата праздника: {Month}/{Day}", holiday.Month, holiday.Day);
                    }
                }
            }
        }

        public bool IsHoliday(DateTime date)
        {
            var dateOnly = date.Date;
            return _holidays.Contains(dateOnly);
        }

        public bool IsWeekend(DateTime date)
        {
            var dayOfWeek = date.DayOfWeek;
            return dayOfWeek == DayOfWeek.Saturday || dayOfWeek == DayOfWeek.Sunday;
        }
    }
}

