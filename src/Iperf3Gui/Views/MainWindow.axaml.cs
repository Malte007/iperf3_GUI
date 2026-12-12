using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Iperf3Gui.ViewModels;
using SkiaSharp;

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

        // Diagrammfarben aus den Theme-Ressourcen, auch bei Wechsel zur Laufzeit
        DiagrammFarben(viewModel);
        ActualThemeVariantChanged += (_, _) => DiagrammFarben(viewModel);
    }

    private void DiagrammFarben(MainViewModel vm) => vm.Live.FarbenSetzen(
        Farbe("FarbeSenden"), Farbe("FarbeEmpfangen"), Farbe("TextSekundaer"), Farbe("Trennlinie"));

    /// <summary>Liest eine Farbe (Color oder SolidColorBrush) aus den Ressourcen des aktuellen Themes.</summary>
    private SKColor Farbe(string schluessel)
    {
        this.TryFindResource(schluessel, ActualThemeVariant, out var wert);
        var c = wert switch
        {
            Color farbe => farbe,
            ISolidColorBrush pinsel => pinsel.Color,
            _ => Colors.Gray,
        };
        return new SKColor(c.R, c.G, c.B, c.A);
    }
}
