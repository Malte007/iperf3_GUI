using Avalonia.Controls;
using Iperf3Gui.ViewModels;

namespace Iperf3Gui.Views;

public partial class MainWindow : Window
{
    /// <summary>Parameterloser Konstruktor für den XAML-Designer.</summary>
    public MainWindow() => InitializeComponent();

    /// <summary>Konstruktor für DI: setzt das ViewModel als DataContext.</summary>
    public MainWindow(MainViewModel viewModel) : this() => DataContext = viewModel;
}
