using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using MyEventos.UI.Helpers;

namespace MyEventos.UI.Converters;

public class StatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var status = value?.ToString() ?? string.Empty;
        var part = parameter?.ToString() ?? "Foreground";
        var info = StatusPalette.Get(status);

        return part.ToLowerInvariant() switch
        {
            "background" => info.Background,
            "border" => info.Border,
            "accent" => info.Accent,
            "stripe" => info.Accent,
            _ => info.Foreground
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
