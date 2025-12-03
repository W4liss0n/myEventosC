using System;
using System.Globalization;
using System.Windows.Data;

namespace MyEventos.UI.Converters;

public class ZeroFallbackConverter : IValueConverter
{
    public double FallbackValue { get; set; } = 1d;

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is IConvertible convertible)
        {
            var number = System.Convert.ToDouble(convertible, culture);
            return Math.Abs(number) < 0.0001 ? FallbackValue : number;
        }

        return FallbackValue;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
