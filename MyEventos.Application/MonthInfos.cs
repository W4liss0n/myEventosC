namespace MyEventos.Application;

public record MonthInfo(int Index, string Name, string Abbrev);

public static class MonthInfos
{
    public static readonly IReadOnlyList<MonthInfo> All = new[]
    {
        new MonthInfo(1, "Janeiro", "Jan"),
        new MonthInfo(2, "Fevereiro", "Fev"),
        new MonthInfo(3, "Março", "Mar"),
        new MonthInfo(4, "Abril", "Abr"),
        new MonthInfo(5, "Maio", "Mai"),
        new MonthInfo(6, "Junho", "Jun"),
        new MonthInfo(7, "Julho", "Jul"),
        new MonthInfo(8, "Agosto", "Ago"),
        new MonthInfo(9, "Setembro", "Set"),
        new MonthInfo(10, "Outubro", "Out"),
        new MonthInfo(11, "Novembro", "Nov"),
        new MonthInfo(12, "Dezembro", "Dez"),
    };
}
