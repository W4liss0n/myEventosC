using System;
using System.Globalization;
using System.Windows.Data;

namespace MyEventos.UI.Converters;

public class SelectedMonthIndexComparer : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length >= 2 && values[0] is int selected && values[1] is int idx)
        {
            return selected == idx;
        }
        return false;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        return Array.Empty<object>();
    }
}
