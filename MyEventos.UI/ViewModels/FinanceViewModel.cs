using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyEventos.Application;
using MyEventos.Domain.Entities;
using MyEventos.Application.Services;

namespace MyEventos.UI.ViewModels;

public partial class FinanceViewModel : YearAwareViewModel
{
    private readonly OrcamentoService _orcamentoService;
    private readonly SemaphoreSlim _saveSemaphore = new(1, 1);
    private CancellationTokenSource? _autoSaveCts;
    private bool _isLoading;

    public IReadOnlyList<string> MonthLabels { get; } = MonthInfos.All.Select(m => m.Abbrev).ToList();

    [ObservableProperty]
    private decimal _valorMotorista;

    [ObservableProperty]
    private decimal _valorAjudante;

    public string MotoristaLabel => CargoDefaults.Motorista;
    public string AjudanteLabel => CargoDefaults.Ajudante;
    public string MotoristaLabelCurrency => $"{CargoDefaults.Motorista} (R$)";
    public string AjudanteLabelCurrency => $"{CargoDefaults.Ajudante} (R$)";

    public ObservableCollection<MonthRow> Rows { get; } = new();
    public ObservableCollection<decimal> TotaisMes { get; } = new(Enumerable.Repeat(0m, 12));
    public ObservableCollection<MonthTotalItem> TotaisMesDetalhados { get; } = new();

    public IAsyncRelayCommand LoadCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }

    public FinanceViewModel(OrcamentoService orcamentoService, ActiveYearState yearState)
        : base(yearState)
    {
        _orcamentoService = orcamentoService;

        Rows.Add(new MonthRow(CargoDefaults.AjudantePlural));
        Rows.Add(new MonthRow(CargoDefaults.MotoristaPlural));

        foreach (var row in Rows)
        {
            row.ValueChanged += async (_, __) =>
            {
                RecalculateTotals();
                await ScheduleAutoSaveAsync();
            };
            row.Attach();
        }

        foreach (var month in MonthInfos.All)
        {
            TotaisMesDetalhados.Add(new MonthTotalItem(month.Abbrev));
        }

        LoadCommand = new AsyncRelayCommand(LoadAsync);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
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
        _isLoading = true;
        try
        {
            var snap = await _orcamentoService.GetFinanceSnapshotAsync(Year);
            ValorMotorista = snap.ValorMotorista;
            ValorAjudante = snap.ValorAjudante;

            SetRowValues(Rows[0], snap.QuantidadesAjudantes);
            SetRowValues(Rows[1], snap.QuantidadesMotoristas);

            foreach (var pair in MonthInfos.All.Select((month, idx) => (month, idx)))
            {
                var (_, idx) = pair;
                TotaisMes[idx] = snap.TotaisMes[idx];
                TotaisMesDetalhados[idx].Value = snap.TotaisMes[idx];
            }
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task SaveAsync()
    {
        await _saveSemaphore.WaitAsync();
        try
        {
            var quant = new Dictionary<string, List<int>>
            {
                { "ajudantes", Rows[0].ToList() },
                { "motoristas", Rows[1].ToList() }
            };

            await _orcamentoService.SetFinanceSnapshotAsync(
                Year,
                ValorMotorista,
                ValorAjudante,
                quant);

            RecalculateTotals();
        }
        finally
        {
            _saveSemaphore.Release();
        }
    }

    private async Task ScheduleAutoSaveAsync()
    {
        if (_isLoading) return;

        _autoSaveCts?.Cancel();
        var cts = new CancellationTokenSource();
        _autoSaveCts = cts;

        try
        {
            await Task.Delay(300, cts.Token);
            await SaveAsync();
        }
        catch (TaskCanceledException)
        {
            // ignore debounced call
        }
    }

    partial void OnValorMotoristaChanged(decimal value)
    {
        RecalculateTotals();
        _ = ScheduleAutoSaveAsync();
    }

    partial void OnValorAjudanteChanged(decimal value)
    {
        RecalculateTotals();
        _ = ScheduleAutoSaveAsync();
    }

    private void RecalculateTotals()
    {
        foreach (var pair in MonthInfos.All.Select((month, idx) => (month, idx)))
        {
            var (_, idx) = pair;
            var ajud = Rows[0].GetValue(idx);
            var mot = Rows[1].GetValue(idx);
            TotaisMes[idx] = ajud * ValorAjudante + mot * ValorMotorista;
            if (idx < TotaisMesDetalhados.Count)
            {
                TotaisMesDetalhados[idx].Value = TotaisMes[idx];
            }
        }
    }

    private static void SetRowValues(MonthRow row, IList<int> values)
    {
        for (var i = 0; i < row.Values.Count && i < values.Count; i++)
        {
            row.Values[i] = values[i];
        }
    }
}

public partial class MonthRow : ObservableObject
{
    public string Label { get; }
    public ObservableCollection<int> Values { get; } = new(Enumerable.Repeat(0, 12));

    public event EventHandler? ValueChanged;

    public MonthRow(string label)
    {
        Label = label;
    }

    public int GetValue(int index) => index >= 0 && index < Values.Count ? Values[index] : 0;

    public List<int> ToList() => Values.ToList();

    public void SetValue(int index, int value)
    {
        if (index < 0 || index >= Values.Count) return;
        if (Values[index] == value) return;
        Values[index] = Math.Max(0, value);
        OnValueChanged();
    }

    public void Attach()
    {
        Values.CollectionChanged += (_, __) => OnValueChanged();
    }

    private void OnValueChanged()
    {
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }
}

public partial class MonthTotalItem : ObservableObject
{
    public string Label { get; }

    [ObservableProperty]
    private decimal _value;

    public MonthTotalItem(string label)
    {
        Label = label;
    }
}
