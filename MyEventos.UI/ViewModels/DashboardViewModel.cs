using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyEventos.Application.Services;
using MyEventos.Domain.Entities;

namespace MyEventos.UI.ViewModels;

public partial class DashboardViewModel : BaseViewModel
{
    private readonly EventoService _eventoService;
    private readonly OrcamentoService _orcamentoService;
    private readonly ActiveYearState _yearState;

    [ObservableProperty] private int _concludedCount;
    [ObservableProperty] private decimal _budgetTotal;
    [ObservableProperty] private decimal _actualTotal;

    public ObservableCollection<UpcomingEventItem> Upcoming { get; } = new();

    public IAsyncRelayCommand LoadCommand { get; }

    public int Year
    {
        get => _year;
        private set => SetProperty(ref _year, value);
    }
    private int _year;
    public DateOnly Today { get; } = DateOnly.FromDateTime(DateTime.Today);

    public DashboardViewModel(EventoService eventoService, OrcamentoService orcamentoService, ActiveYearState yearState)
    {
        _eventoService = eventoService;
        _orcamentoService = orcamentoService;
        _yearState = yearState;
        Year = _yearState.Year;
        _yearState.PropertyChanged += OnYearChanged;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
    }

    private async void OnYearChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ActiveYearState.Year))
            return;

        Year = _yearState.Year;
        if (LoadCommand.CanExecute(null))
        {
            await LoadCommand.ExecuteAsync(null);
        }
    }

    private async Task LoadAsync()
    {
        var summaries = await _eventoService.SummariesByMonthAsync(Year);
        var finance = await _orcamentoService.GetFinanceSnapshotAsync(Year);

        ActualTotal = summaries.Sum(s => s.Actual);
        ConcludedCount = await _eventoService.CountConcludedAsync(Year);
        BudgetTotal = finance.TotaisMes.Sum();

        Upcoming.Clear();
        var events = await _eventoService.ListUpcomingAsync(DateOnly.FromDateTime(DateTime.Today), 6);
        if (events.Count == 0)
        {
            // Fallback: mostra os últimos eventos cadastrados caso não haja próximos
            events = await _eventoService.ListLatestAsync(6);
        }

        foreach (var ev in events)
        {
            Upcoming.Add(new UpcomingEventItem(
                BuildDateTime(ev),
                ev.Descricao,
                ev.Responsavel,
                ev.Departamento ?? string.Empty,
                ev.Status ?? "Planejado"));
        }
    }

    private static DateTime BuildDateTime(Evento ev)
    {
        var date = ev.Data.ToDateTime(TimeOnly.MinValue);
        if (string.IsNullOrWhiteSpace(ev.Hora))
            return date;

        if (TimeSpan.TryParse(ev.Hora, out var time))
        {
            return ev.Data.ToDateTime(TimeOnly.FromTimeSpan(time));
        }

        return date;
    }
}

public record UpcomingEventItem(DateTime Date, string Title, string Responsible, string Department, string Status);
