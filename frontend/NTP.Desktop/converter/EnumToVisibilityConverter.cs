using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace NTP.Desktop.converter
{
    /// <summary>
    /// Returns Visible when the enum value's string matches ConverterParameter.
    /// Use ConverterParameter="Draft" to show only when Status == Draft.
    /// Prefix with "!" to invert: ConverterParameter="!Draft" → Visible when NOT Draft.
    /// </summary>
    public class EnumToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null || parameter == null)
                return Visibility.Collapsed;

            string param = parameter.ToString()!;
            bool invert = param.StartsWith("!");
            if (invert) param = param.Substring(1);

            bool match = string.Equals(value.ToString(), param, StringComparison.OrdinalIgnoreCase);
            if (invert) match = !match;

            return match ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => Binding.DoNothing;
    }
}
