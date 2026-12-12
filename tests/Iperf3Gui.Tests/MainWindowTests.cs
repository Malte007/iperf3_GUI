using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Headless.XUnit;
using Iperf3Gui.Core.Models;
using Iperf3Gui.ViewModels;
using Iperf3Gui.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Iperf3Gui.Tests;

public class MainWindowTests
{
    private static readonly IperfStatus Bereit = new(IperfZustand.Bereit, "/usr/bin/iperf3", new IperfVersion(3, 22, 1));

    [AvaloniaFact]
    public void DI_liefert_Hauptfenster_mit_ViewModel()
    {
        using var services = App.ConfigureServices();
        var fenster = services.GetRequiredService<MainWindow>();
        Assert.IsType<MainViewModel>(fenster.DataContext);
    }

    [AvaloniaFact]
    public void Hauptansicht_wird_gerendert()
    {
        var (fenster, services) = TestHilfe.FensterMit(new FakeLocator(Bereit));
        using var _ = services;

        Assert.True(fenster.Diagramm.Bounds.Width > 0 && fenster.Diagramm.Bounds.Height > 0);

        using var frame = fenster.CaptureRenderedFrame();
        Assert.NotNull(frame);
        Screenshot.Speichern(frame, "leere-hauptansicht.png");
        Assert.True(Screenshot.AnzahlFarben(frame) > 10, "Frame wirkt leer – Oberfläche nicht gezeichnet?");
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

/// <summary>Hilfen für Bildschirmfotos aus Headless-Tests.</summary>
internal static class Screenshot
{
    /// <summary>Legt das Bild neben den Testbinärdateien ab (Sichtprüfung).</summary>
    public static void Speichern(WriteableBitmap bild, string name)
    {
        using var datei = File.Create(Path.Combine(AppContext.BaseDirectory, name));
        bild.Save(datei, new PngBitmapEncoderOptions());
    }

    /// <summary>Zählt unterschiedliche Pixelfarben als grobes Maß für gezeichneten Inhalt.</summary>
    public static int AnzahlFarben(WriteableBitmap bild)
    {
        using var puffer = bild.Lock();
        var bytes = new byte[puffer.RowBytes * puffer.Size.Height];
        System.Runtime.InteropServices.Marshal.Copy(puffer.Address, bytes, 0, bytes.Length);
        var farben = new HashSet<int>();
        for (var i = 0; i + 3 < bytes.Length; i += 4)
            farben.Add(BitConverter.ToInt32(bytes, i));
        return farben.Count;
    }
}
