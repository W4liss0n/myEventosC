using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace MyEventos.UI.ViewModels;

public record NavigationItem(string Key, string Title, string IconGlyph);

public class NavigationViewModel : BaseViewModel
{
    public ObservableCollection<NavigationItem> Items { get; }
    public ActiveYearState YearState { get; }

    private BaseViewModel _currentViewModel = null!;
    public BaseViewModel CurrentViewModel
    {
        get => _currentViewModel;
        private set => SetProperty(ref _currentViewModel, value);
    }

    private bool _isSidebarExpanded = true;
    public bool IsSidebarExpanded
    {
        get => _isSidebarExpanded;
        set
        {
            if (SetProperty(ref _isSidebarExpanded, value))
            {
                SidebarWidth = value ? new GridLength(240) : new GridLength(90);
                SidebarWidthValue = SidebarWidth.Value;
            }
        }
    }

    private GridLength _sidebarWidth = new(240);
    public GridLength SidebarWidth
    {
        get => _sidebarWidth;
        private set => SetProperty(ref _sidebarWidth, value);
    }

    private double _sidebarWidthValue = 240;
    public double SidebarWidthValue
    {
        get => _sidebarWidthValue;
        private set => SetProperty(ref _sidebarWidthValue, value);
    }

    public ICommand NavigateCommand { get; }
    public ICommand ToggleSidebarCommand { get; }
    public ICommand IncreaseYearCommand { get; }
    public ICommand DecreaseYearCommand { get; }

    private readonly DashboardViewModel _dashboard;
    private readonly CalendarViewModel _calendar;
    private readonly FinanceViewModel _finance;
    private readonly ReportsViewModel _reports;
    private readonly ConfigViewModel _config;

    public NavigationViewModel(
        DashboardViewModel dashboard,
        CalendarViewModel calendar,
        FinanceViewModel finance,
        ReportsViewModel reports,
        ConfigViewModel config,
        ActiveYearState yearState)
    {
        _dashboard = dashboard;
        _calendar = calendar;
        _finance = finance;
        _reports = reports;
        _config = config;
        YearState = yearState;

        Items = new ObservableCollection<NavigationItem>
        {
            new("dashboard", "Dashboard", "\uE80F"),
            new("calendar", "Calendário", "\uE787"),
            new("finance", "Dimensionamento", "\uE1D7"),
            new("reports", "Relatórios", "\uE9D2"),
            new("config", "Configurações", "\uE713")
        };

        NavigateCommand = new RelayCommand<string>(Navigate);
        ToggleSidebarCommand = new RelayCommand(ToggleSidebar);
        IncreaseYearCommand = new RelayCommand(() => ChangeYear(1));
        DecreaseYearCommand = new RelayCommand(() => ChangeYear(-1));

        IsSidebarExpanded = true;
        SidebarWidthValue = SidebarWidth.Value;
        CurrentViewModel = _dashboard;
    }

    private void Navigate(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return;

        CurrentViewModel = key switch
        {
            "calendar" => _calendar,
            "finance" => _finance,
            "reports" => _reports,
            "config" => _config,
            _ => _dashboard
        };
    }

    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    private void ChangeYear(int delta)
    {
        var newYear = Math.Max(1, YearState.Year + delta);
        YearState.Year = newYear;
    }
}
