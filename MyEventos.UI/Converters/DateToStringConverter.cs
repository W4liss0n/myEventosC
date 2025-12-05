using System;
using System.Globalization;
using System.Windows.Data;
using MyEventos.Application;

namespace MyEventos.UI.Converters;

public class DateToStringConverter : IValueConverter
{
    public string Format { get; set; } = DateFormats.ShortDate;

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var format = parameter as string ?? Format;

        if (value is DateTime dt)
        {
            return dt.ToString(format, culture);
        }

        if (value is DateOnly dateOnly)
        {
            return dateOnly.ToString(format, culture);
        }

        return string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
