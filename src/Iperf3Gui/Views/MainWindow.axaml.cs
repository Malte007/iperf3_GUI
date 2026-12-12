using Avalonia.Controls;
using Iperf3Gui.ViewModels;

namespace Iperf3Gui.Views;

public partial class MainWindow : Window
{
    /// <summary>Parameterloser Konstruktor für den XAML-Designer.</summary>
    public MainWindow() => InitializeComponent();

    /// <summary>Konstruktor für DI: setzt das ViewModel und startet den iperf3-Check nach dem Öffnen.</summary>
    public MainWindow(MainViewModel viewModel) : this()
    {
        DataContext = viewModel;
        Opened += async (_, _) => await viewModel.Start.PruefenAsync();
        // Laufenden Test beim Schließen beenden, damit kein iperf3-Prozess übrig bleibt
        Closing += (_, _) => viewModel.Live.Stoppen();
    }
}
