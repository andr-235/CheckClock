using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace CheckClock.Converters
{
    public class StringToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (parameter is string paramValue && value is string strValue)
            {
                return strValue == paramValue ? Visibility.Visible : Visibility.Collapsed;
            }
            if (value is string str && !string.IsNullOrWhiteSpace(str))
                return Visibility.Visible;
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}

