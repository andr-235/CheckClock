using System;
using Microsoft.UI.Xaml.Data;

namespace CheckClock.Converters
{
    public class BooleanToContentConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (parameter is string param && param.Contains('|'))
            {
                var parts = param.Split('|');
                if (value is bool boolValue && boolValue && parts.Length > 1)
                    return parts[1];
                return parts[0];
            }
            return parameter ?? value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}

