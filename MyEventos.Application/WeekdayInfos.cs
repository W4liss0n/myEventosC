using System;

namespace MyEventos.Application;

public static class WeekdayInfos
{
    public static readonly string[] Labels = { "DOM", "SEG", "TER", "QUA", "QUI", "SEX", "SÁB" };

    public static string GetLabel(int dayOfWeek) =>
        dayOfWeek is >= 0 and < 7 ? Labels[dayOfWeek] : string.Empty;

    public static string GetLabel(DayOfWeek dayOfWeek) => GetLabel((int)dayOfWeek);

    public const string Sunday = "DOM";
    public const string Monday = "SEG";
    public const string Tuesday = "TER";
    public const string Wednesday = "QUA";
    public const string Thursday = "QUI";
    public const string Friday = "SEX";
    public const string Saturday = "SÁB";
}
