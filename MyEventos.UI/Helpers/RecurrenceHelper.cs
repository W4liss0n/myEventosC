using System.Globalization;
using MyEventos.Application;
using MyEventos.UI.ViewModels;

namespace MyEventos.UI.Helpers;

public static class RecurrenceHelper
{
    public const int MaxOccurrences = 52;

    public static IReadOnlyList<DateOnly> BuildDates(DateOnly start, RecurrenceRequest recurrence)
    {
        if (recurrence is null || recurrence.Kind == RecurrenceKind.None)
        {
            return new List<DateOnly> { start };
        }

        var count = Math.Max(1, Math.Min(recurrence.Occurrences, MaxOccurrences));
        var dates = new List<DateOnly>(count);

        switch (recurrence.Kind)
        {
            case RecurrenceKind.Weekly:
                for (var i = 0; i < count; i++)
                {
                    dates.Add(start.AddDays(i * 7));
                }
                break;
            case RecurrenceKind.Monthly:
                var targetDay = start.Day;
                var ordinal = GetOrdinalInMonth(start);
                var dow = start.DayOfWeek;
                for (var i = 0; i < count; i++)
                {
                    var candidateMonth = start.AddMonths(i);
                    DateOnly date;
                    if (recurrence.UseDayOfMonth)
                    {
                        var daysInMonth = DateTime.DaysInMonth(candidateMonth.Year, candidateMonth.Month);
                        var dayNumber = Math.Min(targetDay, daysInMonth);
                        date = new DateOnly(candidateMonth.Year, candidateMonth.Month, dayNumber);
                    }
                    else
                    {
                        date = GetNthWeekdayOfMonth(candidateMonth.Year, candidateMonth.Month, ordinal, dow);
                    }
                    dates.Add(date);
                }
                break;
            default:
                dates.Add(start);
                break;
        }

        return dates;
    }

    public static int GetOrdinalInMonth(DateOnly date)
    {
        return ((date.Day - 1) / 7) + 1;
    }

    public static DateOnly GetNthWeekdayOfMonth(int year, int month, int occurrence, DayOfWeek dayOfWeek)
    {
        var firstDay = new DateOnly(year, month, 1);
        var offset = ((int)dayOfWeek - (int)firstDay.DayOfWeek + 7) % 7;
        var day = 1 + offset + (occurrence - 1) * 7;
        var daysInMonth = DateTime.DaysInMonth(year, month);
        if (day > daysInMonth)
        {
            day -= 7;
            if (day < 1) day = daysInMonth;
        }
        return new DateOnly(year, month, day);
    }

    public static string BuildSummary(DateOnly baseDate, RecurrenceRequest? recurrence, CultureInfo culture)
    {
        if (recurrence is null || recurrence.Kind == RecurrenceKind.None)
        {
            return "Sem recorrência. O evento será criado apenas no dia selecionado.";
        }

        var occurrences = Math.Max(1, recurrence.Occurrences);
        var ordinal = GetOrdinalInMonth(baseDate);
        var weekdayName = baseDate.ToString("dddd", culture);
        var baseLabel = baseDate.ToString(DateFormats.Date, culture);

        if (recurrence.Kind == RecurrenceKind.Weekly)
        {
            return $"Será criado todas as semanas na mesma {weekdayName} a partir de {baseLabel} ({occurrences} ocorrências).";
        }

        var dayLabel = $"{ordinal} {weekdayName} do mês";
        var mode = recurrence.UseDayOfMonth ? $"dia {baseDate.Day} de cada mês" : dayLabel;
        return $"Será criado todo mês, na {mode}, começando em {baseLabel} ({occurrences} ocorrências).";
    }
}
