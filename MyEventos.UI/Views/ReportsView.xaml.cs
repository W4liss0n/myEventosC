using System.Windows.Controls;

namespace MyEventos.UI.Views;

public partial class ReportsView : UserControl
{
    public ReportsView()
    {
        InitializeComponent();
        Loaded += async (_, __) =>
        {
            if (DataContext is ViewModels.ReportsViewModel vm && vm.LoadCommand.CanExecute(null))
            {
                await vm.LoadCommand.ExecuteAsync(null);
            }
        };
    }
}
