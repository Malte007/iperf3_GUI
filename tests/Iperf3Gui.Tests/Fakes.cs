using Avalonia.Headless;
using Avalonia.Threading;
using Iperf3Gui.Core.Models;
using Iperf3Gui.Core.Services;
using Iperf3Gui.Services;
using Iperf3Gui.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Iperf3Gui.Tests;

/// <summary>Locator mit festem Ergebnis, damit UI-Tests nicht vom installierten iperf3 abhängen.</summary>
internal sealed class FakeLocator(IperfStatus status) : IIperfLocator
{
    public IperfStatus Status { get; set; } = status;
    public IperfStatus? NachAuswahl { get; set; }

    public Task<IperfStatus> PruefenAsync(CancellationToken ct = default) => Task.FromResult(Status);

    public Task<IperfStatus> PfadUebernehmenAsync(string pfad, CancellationToken ct = default) =>
        Task.FromResult(NachAuswahl ?? new IperfStatus(IperfZustand.PfadUngueltig, pfad));
}

/// <summary>Dateiauswahl, die sofort einen festen Pfad liefert.</summary>
internal sealed class FakeDateiAuswahl(string? pfad) : IDateiAuswahl
{
    public Task<string?> Iperf3WaehlenAsync() => Task.FromResult(pfad);
}

internal sealed class FakeLinuxUmgebung : IUmgebung
{
    public Plattform Plattform => Plattform.Linux;
    public bool DateiExistiert(string pfad) => false;
    public string? Variable(string name) => null;
}

/// <summary>Einstellungen nur im Speicher; zählt Speichervorgänge.</summary>
internal sealed class FakeSettings : ISettingsService
{
    public AppEinstellungen Einstellungen { get; } = new();
    public int Gespeichert { get; private set; }
    public void Speichern() => Gespeichert++;
}

internal static class TestHilfe
{
    /// <summary>Erzeugt das Hauptfenster mit Fakes, zeigt es und lässt den Start-Check laufen.</summary>
    public static (MainWindow Fenster, ServiceProvider Services) FensterMit(FakeLocator locator, string? auswahl = null, FakeSettings? settings = null)
    {
        var services = App.ConfigureServices(s =>
        {
            s.AddSingleton<IIperfLocator>(locator);
            s.AddSingleton<IDateiAuswahl>(new FakeDateiAuswahl(auswahl));
            s.AddSingleton<IUmgebung>(new FakeLinuxUmgebung());
            s.AddSingleton<ISettingsService>(settings ?? new FakeSettings());
        });
        var fenster = services.GetRequiredService<MainWindow>();
        fenster.Show();
        Rendern();
        return (fenster, services);
    }

    /// <summary>Dispatcher und Render-Timer einige Runden laufen lassen.</summary>
    public static void Rendern(int runden = 10)
    {
        for (var i = 0; i < runden; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }
}
