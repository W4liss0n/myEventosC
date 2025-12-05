using System;
using System.Globalization;
using System.Windows.Data;

namespace MyEventos.UI.Converters;

public class TabItemWidthConverter : IValueConverter
{
    /// <summary>
    /// Largura mínima por item para manter 12 itens em uma linha; se não couber, cai para 6 por linha.
    /// </summary>
    public double MinPerItem { get; set; } = 48d;

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not double actualWidth || actualWidth <= 0)
            return Binding.DoNothing;

        var minPerItem = MinPerItem;
        if (parameter is string s && double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
        {
            minPerItem = parsed;
        }

        // Reserva uma margem mínima para evitar corte por padding/border.
        var usableWidth = Math.Max(0, actualWidth - 4);
        var perItem = usableWidth / 12d;

        // Se não couber 12 itens com a largura mínima, divide por 6 para quebrar em duas linhas.
        if (perItem < minPerItem)
        {
            perItem = usableWidth / 6d;
        }

        // Evita valores degenerados.
        return Math.Max(32d, perItem);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
