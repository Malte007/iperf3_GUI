using Avalonia.Headless.XUnit;
using Iperf3Gui.Core.Models;
using Iperf3Gui.ViewModels;

namespace Iperf3Gui.Tests;

/// <summary>Jeder Fehlerfall zeigt die passende kurze Meldung (M5).</summary>
public class FehlerbehandlungTests
{
    private static readonly IperfStatus Bereit = new(IperfZustand.Bereit, "/usr/local/bin/iperf3", new IperfVersion(3, 22, 1));

    /// <summary>Startet einen Test und wartet, bis er beendet ist.</summary>
    private static async Task<MainViewModel> Ausfuehren(DateiRunner runner, Action<MainViewModel>? vorher = null)
    {
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: runner);
        var vm = (MainViewModel)f.DataContext!;
        vm.Config.Host = "192.0.2.1";
        vm.Config.Dauer = 3;
        vm.Live.WarteSekunden = 0; // kein echter Countdown im Test
        vorher?.Invoke(vm);

        vm.Live.StartStopCommand.Execute(null);
        for (var i = 0; i < 300 && (vm.Live.Laeuft || vm.Live.StatusText == "Bereit"); i++)
        {
            await Task.Delay(10);
            TestHilfe.Rendern(1);
        }
        s.Dispose();
        return vm;
    }

    [AvaloniaTheory]
    [InlineData("3.22.1/fehler-nicht-erreichbar.jsonl", "Server nicht erreichbar.")]
    [InlineData("konstruiert/fehler-host-unbekannt.jsonl", "Host unbekannt.")]
    [InlineData("konstruiert/fehler-zeitueberschreitung.jsonl", "Server antwortet nicht.")]
    [InlineData("konstruiert/fehler-abbruch.jsonl", "Verbindung abgebrochen.")]
    public async Task Fehler_zeigt_kurze_Meldung(string datei, string meldung)
    {
        var vm = await Ausfuehren(new DateiRunner(datei));
        Assert.True(vm.Live.IstFehler);
        Assert.Equal(meldung, vm.Live.StatusText);
        Assert.False(vm.Live.Laeuft);
        Assert.True(vm.Config.Bearbeitbar);
    }

    [AvaloniaFact]
    public async Task Abbruch_behaelt_bisherige_Messwerte()
    {
        var vm = await Ausfuehren(new DateiRunner("konstruiert/fehler-abbruch.jsonl"));
        Assert.Equal(2, vm.Live.SendenPunkte.Count);
    }

    [AvaloniaFact]
    public async Task Server_belegt_versucht_erneut_und_laeuft_dann()
    {
        var runner = new DateiRunner("3.22.1/fehler-belegt.jsonl", "3.22.1/fehler-belegt.jsonl", "3.22.1/tcp.jsonl");
        var vm = await Ausfuehren(runner);

        Assert.Equal(3, runner.Aufrufe);
        Assert.StartsWith("Fertig", vm.Live.StatusText);
        Assert.False(vm.Live.IstFehler);
    }

    [AvaloniaFact]
    public async Task Server_belegt_gibt_nach_drei_Versuchen_auf()
    {
        var runner = new DateiRunner("3.22.1/fehler-belegt.jsonl");
        var vm = await Ausfuehren(runner);

        Assert.Equal(1 + LiveViewModel.MaxNeueVersuche, runner.Aufrufe);
        Assert.True(vm.Live.IstFehler);
        Assert.Equal("Server belegt. Später erneut versuchen.", vm.Live.StatusText);
    }

    [AvaloniaFact]
    public async Task Stopp_waehrend_Countdown_bricht_ab()
    {
        var runner = new DateiRunner("3.22.1/fehler-belegt.jsonl");
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: runner);
        using var _ = s;
        var vm = (MainViewModel)f.DataContext!;
        vm.Config.Host = "192.0.2.1";
        vm.Live.WarteSekunden = 30;

        vm.Live.StartStopCommand.Execute(null);
        for (var i = 0; i < 200 && !vm.Live.StatusText.StartsWith("Server belegt ·"); i++)
        {
            await Task.Delay(10);
            TestHilfe.Rendern(1);
        }
        Assert.Equal("Server belegt · neuer Versuch in 30 s (1/3)", vm.Live.StatusText);

        vm.Live.StartStopCommand.Execute(null); // Stopp
        for (var i = 0; i < 200 && vm.Live.Laeuft; i++)
        {
            await Task.Delay(10);
            TestHilfe.Rendern(1);
        }

        Assert.False(vm.Live.Laeuft);
        Assert.Equal("Gestoppt.", vm.Live.StatusText);
        Assert.Equal(1, runner.Aufrufe);
    }
}
