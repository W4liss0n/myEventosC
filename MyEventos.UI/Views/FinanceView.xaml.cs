using System.Windows.Controls;

namespace MyEventos.UI.Views;

public partial class FinanceView : UserControl
{
    public FinanceView()
    {
        InitializeComponent();
        Loaded += async (_, __) =>
        {
            if (DataContext is ViewModels.FinanceViewModel vm && vm.LoadCommand.CanExecute(null))
            {
                await vm.LoadCommand.ExecuteAsync(null);
            }
        };
    }
}
