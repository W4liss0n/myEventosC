using System.Windows;
using System.Windows.Controls;

namespace MyEventos.UI.Views;

public partial class DashboardView : UserControl
{
    private ViewModels.DashboardViewModel? _currentVm;

    public DashboardView()
    {
        InitializeComponent();
        DataContextChanged += DashboardView_DataContextChanged;
    }

    private async void DashboardView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (DataContext is not ViewModels.DashboardViewModel vm) return;
        if (ReferenceEquals(vm, _currentVm)) return;

        _currentVm = vm;
        if (vm.LoadCommand.CanExecute(null))
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
