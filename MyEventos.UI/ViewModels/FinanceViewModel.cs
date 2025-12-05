using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyEventos.Application.Services;

namespace MyEventos.UI.ViewModels;

public partial class FinanceViewModel : BaseViewModel
{
    private readonly OrcamentoService _orcamentoService;
    private readonly ActiveYearState _yearState;
    private readonly SemaphoreSlim _saveSemaphore = new(1, 1);
    private CancellationTokenSource? _autoSaveCts;
    private bool _isLoading;

    public string[] MonthLabels { get; } = new[]
    {
        "Jan","Fev","Mar","Abr","Mai","Jun","Jul","Ago","Set","Out","Nov","Dez"
    };

    [ObservableProperty]
    private decimal _valorMotorista;

    [ObservableProperty]
    private decimal _valorAjudante;

    public ObservableCollection<MonthRow> Rows { get; } = new();
    public ObservableCollection<decimal> TotaisMes { get; } = new(Enumerable.Repeat(0m, 12));
    public ObservableCollection<MonthTotalItem> TotaisMesDetalhados { get; } = new();

    public int Year
    {
        get => _year;
        private set => SetProperty(ref _year, value);
    }
    private int _year;

    public IAsyncRelayCommand LoadCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }

    public FinanceViewModel(OrcamentoService orcamentoService, ActiveYearState yearState)
    {
        _orcamentoService = orcamentoService;
        _yearState = yearState;
        Year = _yearState.Year;
        _yearState.PropertyChanged += OnYearChanged;

        Rows.Add(new MonthRow("Ajudantes"));
        Rows.Add(new MonthRow("Motoristas"));

        foreach (var row in Rows)
        {
            row.ValueChanged += async (_, __) =>
            {
                RecalculateTotals();
                await ScheduleAutoSaveAsync();
            };
            row.Attach();
        }

        for (var i = 0; i < MonthLabels.Length; i++)
        {
            TotaisMesDetalhados.Add(new MonthTotalItem(MonthLabels[i]));
        }

        LoadCommand = new AsyncRelayCommand(LoadAsync);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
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
        _isLoading = true;
        try
        {
            var snap = await _orcamentoService.GetFinanceSnapshotAsync(Year);
            ValorMotorista = snap.ValorMotorista;
            ValorAjudante = snap.ValorAjudante;

            SetRowValues(Rows[0], snap.QuantidadesAjudantes);
            SetRowValues(Rows[1], snap.QuantidadesMotoristas);

            for (var i = 0; i < 12; i++)
            {
                TotaisMes[i] = snap.TotaisMes[i];
                TotaisMesDetalhados[i].Value = snap.TotaisMes[i];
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
        for (var i = 0; i < 12; i++)
        {
            var ajud = Rows[0].GetValue(i);
            var mot = Rows[1].GetValue(i);
            TotaisMes[i] = ajud * ValorAjudante + mot * ValorMotorista;
            if (i < TotaisMesDetalhados.Count)
            {
                TotaisMesDetalhados[i].Value = TotaisMes[i];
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
