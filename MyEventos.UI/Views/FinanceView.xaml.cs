using System.Globalization;
using System.Windows.Controls;
using MyEventos.UI.Helpers;

namespace MyEventos.UI.Views;

public partial class FinanceView : UserControl
{
    public FinanceView()
    {
        InitializeComponent();
        Loaded += async (_, __) =>
        {
            var culture = new CultureInfo("pt-BR");
            if (MotoristaInput != null)
            {
                CurrencyInputHelper.AttachRegisterStyle(MotoristaInput, culture);
            }
            if (AjudanteInput != null)
            {
                CurrencyInputHelper.AttachRegisterStyle(AjudanteInput, culture);
            }

            if (DataContext is ViewModels.FinanceViewModel vm && vm.LoadCommand.CanExecute(null))
            {
                await vm.LoadCommand.ExecuteAsync(null);
            }
        };
    }
}
