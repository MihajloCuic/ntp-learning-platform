using NTP.Desktop.model;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;

namespace NTP.Desktop.converter
{
    public class CourseStatusToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            CourseStatus courseStatus = (CourseStatus)value;
            bool visible = courseStatus == CourseStatus.EnrollmentOpen ? true : false;
            bool invert = parameter != null && parameter.ToString().ToLower() == "invert";
            if (invert)
            {
                visible = !visible;
            }
            return visible ? Visibility.Visible : Visibility.Hidden;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? Visibility.Visible : Visibility.Hidden;
        }
    }
}
