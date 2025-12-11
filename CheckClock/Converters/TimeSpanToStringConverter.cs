using System;
using Microsoft.UI.Xaml.Data;

namespace CheckClock.Converters
{
    /// <summary>
    /// Конвертер для преобразования TimeSpan в строку формата "HH:mm"
    /// </summary>
    public class TimeSpanToStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is TimeSpan timeSpan)
            {
                return $"{timeSpan.Hours:D2}:{timeSpan.Minutes:D2}";
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}

