using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyEventos.Application;
using MyEventos.Application.Extensions;
using MyEventos.Application.Services;
using MyEventos.Domain.Entities;
using MyEventos.UI.Helpers;

namespace MyEventos.UI.ViewModels;

public partial class ReportsViewModel : YearAwareViewModel
{
    private readonly YearSnapshotService _snapshotService;

    public ObservableCollection<MonthReportItem> Cards { get; } = new();

    public decimal TotalBudget
    {
        get => _totalBudget;
        private set => SetProperty(ref _totalBudget, value);
    }

    public decimal TotalPlanned
    {
        get => _totalPlanned;
        private set => SetProperty(ref _totalPlanned, value);
    }

    public decimal TotalActual
    {
        get => _totalActual;
        private set => SetProperty(ref _totalActual, value);
    }

    public int TotalEvents
    {
        get => _totalEvents;
        private set => SetProperty(ref _totalEvents, value);
    }

    private decimal _totalBudget;
    private decimal _totalPlanned;
    private decimal _totalActual;
    private int _totalEvents;

    public ObservableCollection<MonthEventItem> SelectedEvents { get; } = new();

    public string? SelectedMonthLabel
    {
        get => _selectedMonthLabel;
        private set
        {
            if (SetProperty(ref _selectedMonthLabel, value))
                OnPropertyChanged(nameof(HasSelection));
        }
    }

    public decimal SelectedTotalPlanned
    {
        get => _selectedTotalPlanned;
        private set => SetProperty(ref _selectedTotalPlanned, value);
    }

    public decimal SelectedTotalActual
    {
        get => _selectedTotalActual;
        private set => SetProperty(ref _selectedTotalActual, value);
    }

    public bool HasSelection => !string.IsNullOrEmpty(SelectedMonthLabel);

    private string? _selectedMonthLabel;
    private decimal _selectedTotalPlanned;
    private decimal _selectedTotalActual;

    public IAsyncRelayCommand LoadCommand { get; }
    public IAsyncRelayCommand<MonthReportItem?> OpenMonthDetailCommand { get; }
    public IRelayCommand ClearSelectionCommand { get; }

    public ReportsViewModel(YearSnapshotService snapshotService, ActiveYearState yearState)
        : base(yearState)
    {
        _snapshotService = snapshotService;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        OpenMonthDetailCommand = new AsyncRelayCommand<MonthReportItem?>(OpenMonthDetailAsync);
        ClearSelectionCommand = new RelayCommand(ClearSelection);
    }

    protected override async Task ReloadAsync()
    {
        if (LoadCommand.CanExecute(null))
        {
            await LoadCommand.ExecuteAsync(null);
        }
    }

    private async Task LoadAsync()
    {
        Cards.Clear();
        var snapshot = await _snapshotService.GetAsync(Year);
        var summaries = snapshot.MonthSummaries;
        var finance = snapshot.Finance;

        foreach (var pair in MonthInfos.All.Select((month, idx) => (month, idx)))
        {
            var (month, idx) = pair;
            var budget = finance.TotaisMes.ElementAtOrDefault(idx);
            var s = summaries.ElementAtOrDefault(idx);
            Cards.Add(new MonthReportItem(
                month.Abbrev,
                month.Index,
                budget,
                s?.Planned ?? 0,
                s?.Actual ?? 0,
                s?.Events ?? 0));
        }

        TotalBudget = finance.TotaisMes.Sum();
        TotalPlanned = summaries.Sum(s => s?.Planned ?? 0);
        TotalActual = summaries.Sum(s => s?.Actual ?? 0);
        TotalEvents = summaries.Sum(s => s?.Events ?? 0);
    }

    private async Task OpenMonthDetailAsync(MonthReportItem? item)
    {
        if (item is null) return;
        SelectedEvents.Clear();

        var snapshot = await _snapshotService.GetAsync(Year);
        snapshot.EventsByMonth.TryGetValue(item.MonthIndex, out var list);
        list ??= Array.Empty<Evento>();
        var activeEvents = list.WhereActive();

        decimal planned = 0;
        decimal actual = 0;

            foreach (var ev in activeEvents)
            {
                var display = EventoDisplayMapper.ToDisplay(ev);
                planned += display.PlannedValue;
                actual += display.ActualValue ?? 0;

                SelectedEvents.Add(new MonthEventItem(
                    display.Title,
                    ev.Data.ToString(DateFormats.ShortDate),
                    display.PlannedValue,
                    display.ActualValue ?? 0,
                    display.Status));
            }

        SelectedTotalPlanned = planned;
        SelectedTotalActual = actual;
        SelectedMonthLabel = MonthInfos.All[item.MonthIndex - 1].Name;
    }

    private void ClearSelection()
    {
        SelectedEvents.Clear();
        SelectedTotalPlanned = 0;
        SelectedTotalActual = 0;
        SelectedMonthLabel = null;
    }
}

public record MonthReportItem(string MonthLabel, int MonthIndex, decimal Budget, decimal Planned, decimal Actual, int Events)
{
    public decimal Variance => Budget - Actual;
}
