using System;
using System.ComponentModel;
using System.Threading.Tasks;

namespace MyEventos.UI.ViewModels;

public abstract class YearAwareViewModel : BaseViewModel
{
    private readonly ActiveYearState _yearState;
    private bool _disposed;

    public int Year
    {
        get => _year;
        protected set => SetProperty(ref _year, value);
    }
    private int _year;

    protected YearAwareViewModel(ActiveYearState yearState)
    {
        _yearState = yearState;
        Year = _yearState.Year;
        _yearState.PropertyChanged += OnYearChanged;
    }

    private async void OnYearChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ActiveYearState.Year)) return;
        Year = _yearState.Year;
        await ReloadAsync();
    }

    protected abstract Task ReloadAsync();

    public override void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _yearState.PropertyChanged -= OnYearChanged;
        base.Dispose();
    }
}
