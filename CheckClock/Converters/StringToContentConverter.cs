using System;
using Microsoft.UI.Xaml.Data;

namespace CheckClock.Converters
{
    public class StringToContentConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is string strValue && parameter is string options)
            {
                var parts = options.Split('|');
                if (strValue == "Daily" && parts.Length > 0)
                    return parts[0];
                if (strValue == "Weekly" && parts.Length > 1)
                    return parts[1];
                if (strValue == "Monthly" && parts.Length > 2)
                    return parts[2];
            }
            return value?.ToString() ?? string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}

