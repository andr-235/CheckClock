using System;
using Microsoft.UI.Xaml.Data;

namespace CheckClock.Converters
{
    public class StringToBooleanConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (parameter is string paramValue && value is string strValue)
            {
                return strValue == paramValue;
            }
            if (value is string str && !string.IsNullOrWhiteSpace(str))
                return true;
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            if (value is bool boolValue && boolValue && parameter is string paramValue)
            {
                return paramValue;
            }
            return string.Empty;
        }
    }
}

