using System.Collections.ObjectModel;
using System.Linq;
using System.ComponentModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyEventos.Application.Services;

namespace MyEventos.UI.ViewModels;

public partial class ReportsViewModel : BaseViewModel
{
    private readonly EventoService _eventoService;
    private readonly OrcamentoService _orcamentoService;
    private readonly ActiveYearState _yearState;

    public ObservableCollection<MonthReportItem> Cards { get; } = new();
    public int Year
    {
        get => _year;
        private set => SetProperty(ref _year, value);
    }
    private int _year;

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

    public ReportsViewModel(EventoService eventoService, OrcamentoService orcamentoService, ActiveYearState yearState)
    {
        _eventoService = eventoService;
        _orcamentoService = orcamentoService;
        _yearState = yearState;
        Year = _yearState.Year;
        _yearState.PropertyChanged += OnYearChanged;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        OpenMonthDetailCommand = new AsyncRelayCommand<MonthReportItem?>(OpenMonthDetailAsync);
        ClearSelectionCommand = new RelayCommand(ClearSelection);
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
        Cards.Clear();
        var summaries = await _eventoService.SummariesByMonthAsync(Year);
        var finance = await _orcamentoService.GetFinanceSnapshotAsync(Year);

        for (var i = 0; i < 12; i++)
        {
            var budget = finance.TotaisMes.ElementAtOrDefault(i);
            var s = summaries.ElementAtOrDefault(i);
            Cards.Add(new MonthReportItem(
                MonthLabels.Labels[i].Substring(0, 3),
                i + 1,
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

        var list = await _eventoService.ListByMonthAsync(Year, item.MonthIndex);

        decimal planned = 0;
        decimal actual = 0;

        foreach (var ev in list)
        {
            if ((ev.Status ?? string.Empty).Contains("cancel", StringComparison.OrdinalIgnoreCase)) continue;
            planned += ev.ValorPrevisto;
            actual += ev.ValorConcreto ?? 0;

            SelectedEvents.Add(new MonthEventItem(
                ev.Descricao,
                ev.Data.ToString("dd/MM"),
                ev.ValorPrevisto,
                ev.ValorConcreto ?? 0,
                ev.Status ?? string.Empty));
        }

        SelectedTotalPlanned = planned;
        SelectedTotalActual = actual;
        SelectedMonthLabel = MonthLabels.Labels[item.MonthIndex - 1];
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
