using System.Windows;
using MyEventos.UI.ViewModels;

namespace MyEventos.UI.Views;

public partial class DeleteRecurrenceDialog : Window
{
    public RecurrenceDeletionScope Scope { get; private set; } = RecurrenceDeletionScope.Single;

    public DeleteRecurrenceDialog()
    {
        InitializeComponent();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (AllRadio.IsChecked == true)
        {
            Scope = RecurrenceDeletionScope.WholeSeries;
        }
        else if (FutureRadio.IsChecked == true)
        {
            Scope = RecurrenceDeletionScope.ThisAndFuture;
        }
        else
        {
            Scope = RecurrenceDeletionScope.Single;
        }

        DialogResult = true;
    }
}
