using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace MyEventos.UI.Converters;

public class DecimalSignToBrushConverter : IValueConverter
{
    public Brush? Positive { get; set; }
    public Brush? Negative { get; set; }
    public Brush? Neutral { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is IConvertible convertible)
        {
            var number = System.Convert.ToDecimal(convertible, culture);
            if (number > 0) return Positive ?? Brushes.Green;
            if (number < 0) return Negative ?? Brushes.Red;
        }

        return Neutral ?? Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
