using System;
using System.ComponentModel.DataAnnotations;

namespace CheckClock.Models
{
    public class AppSettings
    {
        [Range(1, 30, ErrorMessage = "Количество дней для автоматического резервного копирования должно быть от 1 до 30")]
        public int AutoBackupDays { get; set; } = 7;

        public bool AutoBackupEnabled { get; set; } = false;

        public string? BackupLocation { get; set; }

        [Range(1, 100, ErrorMessage = "Максимальное количество резервных копий должно быть от 1 до 100")]
        public int MaxBackupCount { get; set; } = 30;

        public bool EnableLogging { get; set; } = true;

        public string LogLevel { get; set; } = "Information";

        public TimeSpan? WorkDayStartTime { get; set; }

        public TimeSpan? WorkDayEndTime { get; set; }

        public TimeSpan? DailyWorkHours { get; set; }

        public TimeSpan? WeeklyWorkHours { get; set; }

        public bool OvertimeNotificationEnabled { get; set; } = false;

        [Range(0, 100, ErrorMessage = "Порог переработки должен быть от 0 до 100 процентов")]
        public double OvertimeThreshold { get; set; } = 10.0;

        /// <summary>
        /// Время начала ночных часов (по умолчанию 22:00)
        /// </summary>
        public TimeSpan NightStart { get; set; } = new TimeSpan(22, 0, 0);

        /// <summary>
        /// Время окончания ночных часов (по умолчанию 06:00)
        /// </summary>
        public TimeSpan NightEnd { get; set; } = new TimeSpan(6, 0, 0);
    }
}

