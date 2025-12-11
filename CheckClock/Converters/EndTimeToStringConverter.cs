using System;
using CheckClock.Models;
using Microsoft.UI.Xaml.Data;

namespace CheckClock.Converters
{
    /// <summary>
    /// Конвертер для преобразования времени окончания с учетом суточных смен
    /// </summary>
    public class EndTimeToStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is WorkEntry entry)
            {
                var timeStr = $"{entry.End.Hours:D2}:{entry.End.Minutes:D2}";
                if (entry.IsOvernight)
                {
                    return $"{timeStr} (+1 день)";
                }
                return timeStr;
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}

