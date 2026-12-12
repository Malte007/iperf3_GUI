using System.Runtime.CompilerServices;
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
    /// <summary>Ordner, in den „Speichern unter“ schreibt; <c>null</c> = Abbruch.</summary>
    public string? ExportOrdner { get; set; }

    public Task<string?> Iperf3WaehlenAsync() => Task.FromResult(pfad);

    public Task<string?> SpeichernUnterAsync(string vorschlag, string endung) =>
        Task.FromResult(ExportOrdner is null ? null : Path.Combine(ExportOrdner, vorschlag + "." + endung));
}

/// <summary>Verlauf nur im Speicher, damit Tests nicht ins Benutzerprofil schreiben.</summary>
internal sealed class FakeVerlauf : IVerlaufSpeicher
{
    private readonly List<TestErgebnis> _laeufe = [];
    public IReadOnlyList<TestErgebnis> Laeufe => _laeufe;
    public void Hinzufuegen(TestErgebnis ergebnis) => _laeufe.Insert(0, ergebnis);
    public void Entfernen(Guid id) => _laeufe.RemoveAll(l => l.Id == id);
    public void AlleEntfernen() => _laeufe.Clear();
}

internal sealed class FakeLinuxUmgebung : IUmgebung
{
    public Plattform Plattform => Plattform.Linux;
    public bool DateiExistiert(string pfad) => false;
    public string? Variable(string name) => null;
}

/// <summary>
/// Spielt echte iperf3-Ausgaben ab: beim n-ten Start die n-te Datei (die letzte wiederholt sich).
/// Mit <see cref="Warten"/> hält der „Prozess“ nach der ersten Zeile an, bis der Test gestoppt wird.
/// </summary>
internal sealed class DateiRunner(params string[] dateien) : IIperfRunner
{
    public bool Warten { get; init; }
    public IReadOnlyList<string>? Argumente { get; private set; }
    public int Aufrufe { get; private set; }
    public int? LetzterExitCode => 0;

    public async IAsyncEnumerable<AusgabeZeile> AusfuehrenAsync(string programm, IReadOnlyList<string> argumente, [EnumeratorCancellation] CancellationToken ct = default)
    {
        Argumente = argumente;
        var datei = dateien[Math.Min(Aufrufe++, dateien.Length - 1)];
        await Task.Yield();
        foreach (var z in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Testdaten", datei)))
        {
            yield return new AusgabeZeile(z, false);
            if (Warten)
                await Task.Delay(Timeout.Infinite, ct);
        }
    }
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
    public static (MainWindow Fenster, ServiceProvider Services) FensterMit(
        FakeLocator locator, string? auswahl = null, FakeSettings? settings = null, IIperfRunner? runner = null,
        IVerlaufSpeicher? verlauf = null, FakeDateiAuswahl? dateiAuswahl = null)
    {
        var services = App.ConfigureServices(s =>
        {
            s.AddSingleton<IIperfLocator>(locator);
            s.AddSingleton<IDateiAuswahl>(dateiAuswahl ?? new FakeDateiAuswahl(auswahl));
            s.AddSingleton(verlauf ?? new FakeVerlauf());
            s.AddSingleton<IUmgebung>(new FakeLinuxUmgebung());
            s.AddSingleton<ISettingsService>(settings ?? new FakeSettings());
            if (runner is not null)
                s.AddSingleton(runner);
        });
        // Tests prüfen deutsche Texte, sofern nicht anders eingestellt
        Lokalisierung.Instanz.Setzen((settings?.Einstellungen.Sprache) ?? "de");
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
