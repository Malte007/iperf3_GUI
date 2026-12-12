using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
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

        viewModel.DiagrammAlsPng = DiagrammSpeichern;
    }

    /// <summary>
    /// Löschen bestätigt: erst löschen, dann Rückfrage schließen. Über eine Command-Bindung ging das
    /// nicht, weil das Schließen die Bindung im Flyout löst, bevor der Befehl läuft.
    /// </summary>
    private void AlleLoeschen_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.Verlauf.AlleLoeschenCommand.Execute(null);
        AlleLoeschenKnopf.Flyout?.Hide();
    }

    /// <summary>Rendert die Diagramm-Karte (ohne Export-Knopf) und speichert sie als PNG.</summary>
    private void DiagrammSpeichern(string pfad)
    {
        // Hinweis: Mit höherer DPI skaliert das RenderTargetBitmap den Inhalt doppelt, daher 1:1
        var b = DiagrammKarte.Bounds;
        using var bild = new RenderTargetBitmap(new PixelSize((int)b.Width, (int)b.Height));
        ExportKnopf.Opacity = 0;
        try { bild.Render(DiagrammKarte); }
        finally { ExportKnopf.Opacity = 1; }
        using var datei = File.Create(pfad);
        bild.Save(datei, new PngBitmapEncoderOptions());
    }

    private void DiagrammFarben(MainViewModel vm)
    {
        vm.Live.FarbenSetzen(
            Farbe("FarbeSenden"), Farbe("FarbeEmpfangen"), Farbe("TextSekundaer"), Farbe("Trennlinie"),
            [Farbe("FarbeVergleich1"), Farbe("FarbeVergleich2"), Farbe("FarbeVergleich3")]);
        vm.Verlauf.FarbenAuffrischen();
    }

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
