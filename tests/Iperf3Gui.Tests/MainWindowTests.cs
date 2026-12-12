using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Iperf3Gui.ViewModels;
using Iperf3Gui.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Iperf3Gui.Tests;

public class MainWindowTests
{
    [AvaloniaFact]
    public void DI_liefert_Hauptfenster_mit_ViewModel()
    {
        using var services = App.ConfigureServices();
        var fenster = services.GetRequiredService<MainWindow>();
        Assert.IsType<MainViewModel>(fenster.DataContext);
    }

    [AvaloniaFact]
    public void Testdiagramm_wird_gerendert()
    {
        using var services = App.ConfigureServices();
        var fenster = services.GetRequiredService<MainWindow>();
        fenster.Show();

        // LiveCharts zeichnet verzögert: einige Frames abarbeiten lassen
        for (var i = 0; i < 10; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }

        var diagramm = fenster.Diagramm;
        Assert.True(diagramm.Bounds.Width > 0 && diagramm.Bounds.Height > 0);

        using var frame = fenster.CaptureRenderedFrame();
        Assert.NotNull(frame);

        // Bild für die Sichtprüfung ablegen
        var pfad = Path.Combine(AppContext.BaseDirectory, "testdiagramm.png");
        using (var datei = File.Create(pfad))
            frame.Save(datei, new PngBitmapEncoderOptions());
        Assert.True(AnzahlFarben(frame) > 10, "Frame wirkt leer – Diagramm nicht gezeichnet?");
    }

    /// <summary>Zählt unterschiedliche Pixelfarben als grobes Maß für gezeichneten Inhalt.</summary>
    private static int AnzahlFarben(WriteableBitmap bild)
    {
        using var puffer = bild.Lock();
        var bytes = new byte[puffer.RowBytes * puffer.Size.Height];
        System.Runtime.InteropServices.Marshal.Copy(puffer.Address, bytes, 0, bytes.Length);
        var farben = new HashSet<int>();
        for (var i = 0; i + 3 < bytes.Length; i += 4)
            farben.Add(BitConverter.ToInt32(bytes, i));
        return farben.Count;
    }

    [Theory]
    [InlineData(905d, "Mbit/s")]
    [InlineData(0.5d, "Mbit/s")]
    public void Tooltip_Durchsatz_hat_Einheit(double mbit, string einheit) =>
        Assert.EndsWith(" " + einheit, MainViewModel.FormatMbit(mbit));

    [Fact]
    public void Tooltip_Zeit_hat_Einheit() =>
        Assert.Equal("3 s", MainViewModel.FormatSekunden(3));
}
