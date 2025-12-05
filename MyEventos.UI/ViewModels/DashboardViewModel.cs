using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyEventos.Application;
using MyEventos.Application.Services;
using MyEventos.Domain.Entities;
using MyEventos.UI.Helpers;

namespace MyEventos.UI.ViewModels;

public partial class DashboardViewModel : YearAwareViewModel
{
    private readonly YearSnapshotService _snapshotService;
    private readonly EventoService _eventoService;

    [ObservableProperty] private int _concludedCount;
    [ObservableProperty] private decimal _budgetTotal;
    [ObservableProperty] private decimal _actualTotal;

    public ObservableCollection<EventDisplay> Upcoming { get; } = new();

    public IAsyncRelayCommand LoadCommand { get; }

    public DateOnly Today { get; } = DateOnly.FromDateTime(DateTime.Today);

    public DashboardViewModel(YearSnapshotService snapshotService, EventoService eventoService, ActiveYearState yearState)
        : base(yearState)
    {
        _snapshotService = snapshotService;
        _eventoService = eventoService;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
    }

    protected override async Task ReloadAsync()
    {
        if (LoadCommand.CanExecute(null))
            await LoadCommand.ExecuteAsync(null);
    }

    private async Task LoadAsync()
    {
        var snapshot = await _snapshotService.GetAsync(Year);
        var summaries = snapshot.MonthSummaries;
        var finance = snapshot.Finance;

        ActualTotal = summaries.Sum(s => s.Actual);
        ConcludedCount = snapshot.EventsByMonth.Values
            .SelectMany(e => e)
            .Count(ev => EventoStatusHelper.IsCompleted(ev.Status));
        BudgetTotal = finance.TotaisMes.Sum();

        LoadUpcoming(snapshot);
    }

    private void LoadUpcoming(YearSnapshot snapshot)
    {
        Upcoming.Clear();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var allEvents = snapshot.EventsByMonth.Values.SelectMany(e => e).ToList();

        var upcoming = allEvents
            .Where(e => e.Data >= today && !EventoStatusHelper.IsCancelled(e.Status))
            .OrderBy(e => e.Data)
            .ThenBy(e => e.Hora)
            .Take(6)
            .ToList();

        if (upcoming.Count == 0)
        {
            upcoming = allEvents
                .Where(e => !EventoStatusHelper.IsCancelled(e.Status))
                .OrderByDescending(e => e.Data)
                .ThenByDescending(e => e.Hora)
                .Take(6)
                .ToList();
        }

        foreach (var ev in upcoming)
        {
            Upcoming.Add(EventoDisplayMapper.ToDisplay(ev));
        }
    }
}
