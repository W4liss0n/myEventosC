using System.Windows;
using MyEventos.UI.ViewModels;

namespace MyEventos.UI;

public partial class MainWindow : Window
{
    public MainWindow(NavigationViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
