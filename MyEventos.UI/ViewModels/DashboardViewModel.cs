using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyEventos.Application.Services;
using MyEventos.Domain.Entities;
using MyEventos.UI.Helpers;

namespace MyEventos.UI.ViewModels;

public partial class DashboardViewModel : YearAwareViewModel
{
    private readonly EventoService _eventoService;
    private readonly OrcamentoService _orcamentoService;

    [ObservableProperty] private int _concludedCount;
    [ObservableProperty] private decimal _budgetTotal;
    [ObservableProperty] private decimal _actualTotal;

    public ObservableCollection<EventDisplay> Upcoming { get; } = new();

    public IAsyncRelayCommand LoadCommand { get; }

    public DateOnly Today { get; } = DateOnly.FromDateTime(DateTime.Today);

    public DashboardViewModel(EventoService eventoService, OrcamentoService orcamentoService, ActiveYearState yearState)
        : base(yearState)
    {
        _eventoService = eventoService;
        _orcamentoService = orcamentoService;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
    }

    protected override async Task ReloadAsync()
    {
        if (LoadCommand.CanExecute(null))
            await LoadCommand.ExecuteAsync(null);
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
            Upcoming.Add(EventoDisplayMapper.ToDisplay(ev));
        }
    }
}
