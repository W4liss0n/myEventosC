namespace MyEventos.UI.ViewModels;

public record MonthEventItem(string Title, string DateLabel, decimal Planned, decimal Actual, string Status)
{
    public decimal Variance => Actual - Planned;
}
