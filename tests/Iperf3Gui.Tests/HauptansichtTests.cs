using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.Headless.XUnit;
using Iperf3Gui.Core.Models;
using Iperf3Gui.ViewModels;

namespace Iperf3Gui.Tests;

public class HauptansichtTests
{
    private static readonly IperfStatus Bereit = new(IperfZustand.Bereit, "/usr/local/bin/iperf3", new IperfVersion(3, 22, 1));

    private static MainViewModel Vm(Iperf3Gui.Views.MainWindow f) => (MainViewModel)f.DataContext!;

    /// <summary>Startet den Test über den Knopf und wartet, bis er durch ist.</summary>
    private static async Task StartenUndWarten(MainViewModel vm)
    {
        vm.Live.StartStopCommand.Execute(null);
        for (var i = 0; i < 200 && (vm.Live.Laeuft || vm.Live.StatusText == "Bereit"); i++)
        {
            await Task.Delay(10);
            TestHilfe.Rendern(1);
        }

        // Diagramm-Animationen (Echtzeit) auslaufen lassen, damit Screenshots den Endzustand zeigen
        for (var i = 0; i < 60; i++)
        {
            await Task.Delay(20);
            TestHilfe.Rendern(1);
        }
    }

    [AvaloniaFact]
    public void Start_erst_mit_Host_moeglich()
    {
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit));
        using var _ = s;
        var vm = Vm(f);

        vm.Config.Host = "";
        Assert.False(vm.Live.StartStopCommand.CanExecute(null));
        vm.Config.Host = "192.0.2.1";
        Assert.True(vm.Live.StartStopCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public void Ohne_iperf3_kein_Start()
    {
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(new IperfStatus(IperfZustand.NichtGefunden)));
        using var _ = s;
        Vm(f).Config.Host = "h";
        Assert.False(Vm(f).Live.StartStopCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public async Task Bidir_Lauf_fuellt_beide_Kurven_und_Kennzahlen()
    {
        var settings = new FakeSettings();
        var runner = new DateiRunner("3.22.1/tcp-bidir.jsonl");
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), settings: settings, runner: runner);
        using var _ = s;
        var vm = Vm(f);
        vm.Config.Host = "192.0.2.1";
        vm.Config.Dauer = 3;
        vm.Config.Bidirektional = true;

        await StartenUndWarten(vm);

        Assert.Contains("--bidir", runner.Argumente!);
        Assert.Equal(3, vm.Live.SendenPunkte.Count);
        Assert.Equal(3, vm.Live.EmpfangenPunkte.Count);
        // Letzter Punkt liegt innerhalb der X-Achse (0 bis Dauer)
        Assert.Equal(3d, vm.Live.EmpfangenPunkte[^1].X);
        Assert.True(vm.Live.ZeigeSenden && vm.Live.ZeigeEmpfangen);
        Assert.Equal("57", vm.Live.Retransmits);
        Assert.StartsWith("Fertig", vm.Live.StatusText);
        Assert.False(vm.Live.IstFehler);
        Assert.Equal(100, vm.Live.Fortschritt);

        // Eingaben wurden für den nächsten Start gespeichert
        Assert.Equal("192.0.2.1", settings.Einstellungen.LetzteKonfiguration?.Host);
        Assert.True(settings.Einstellungen.LetzteKonfiguration?.Bidirektional);

        using var frame = f.CaptureRenderedFrame()!;
        Screenshot.Speichern(frame, "hauptansicht-bidir.png");
    }

    [AvaloniaFact]
    public async Task Parallel_Lauf_zeigt_Streams_per_Schalter()
    {
        var settings = new FakeSettings();
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), settings: settings, runner: new DateiRunner("3.22.1/tcp-parallel.jsonl"));
        using var _ = s;
        var vm = Vm(f);
        try
        {
            vm.ThemeDunkel = true;
            vm.Config.Host = "192.0.2.1";
            vm.Config.Dauer = 3;
            vm.Config.Streams = 2;

            await StartenUndWarten(vm);

            // Standard: nur die Summe, Schalter sichtbar
            Assert.True(vm.Live.HatStreams);
            Assert.True(f.StreamsSchalter.IsVisible);
            Assert.Equal(2, vm.Live.Serien.Count);

            // Echter Mausklick auf den Schalter blendet je Stream eine Linie ein und wird gemerkt
            var mitte = f.StreamsSchalter.TranslatePoint(new Point(10, f.StreamsSchalter.Bounds.Height / 2), f)!.Value;
            f.MouseDown(mitte, Avalonia.Input.MouseButton.Left);
            f.MouseUp(mitte, Avalonia.Input.MouseButton.Left);
            TestHilfe.Rendern();
            Assert.True(vm.Live.StreamsZeigen);
            Assert.True(settings.Einstellungen.StreamsZeigen);
            Assert.Equal(4, vm.Live.Serien.Count);
            Assert.Equal(["↑ Stream 1", "↑ Stream 2"], vm.Live.Serien.Skip(2).Select(x => x.Name));

            for (var i = 0; i < 40; i++)
            {
                await Task.Delay(20);
                TestHilfe.Rendern(1);
            }
            using var frame = f.CaptureRenderedFrame()!;
            Screenshot.Speichern(frame, "hauptansicht-streams-dunkel.png");

            // Neuer Lauf mit einem Stream: Schalter verschwindet, keine Einzellinien
            vm.Live.Anzeigen(new TestErgebnis { Konfiguration = new TestConfig { DauerSekunden = 1 }, Punkte = [new Messpunkt(1, 1e6)] });
            Assert.False(vm.Live.HatStreams);
            Assert.Equal(2, vm.Live.Serien.Count);
        }
        finally
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        }
    }

    [AvaloniaFact]
    public void Zu_viele_Streams_zeigen_nur_die_Summe()
    {
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit));
        using var _ = s;
        var vm = Vm(f);
        vm.Live.StreamsZeigen = true;
        var werte = Enumerable.Repeat(1e6, LiveViewModel.MaxStreamLinien + 1).ToList();
        vm.Live.Anzeigen(new TestErgebnis { Konfiguration = new TestConfig { DauerSekunden = 1 }, Punkte = [new Messpunkt(1, 9e6) { StreamBits = werte }] });

        Assert.False(vm.Live.HatStreams);
        Assert.Equal(2, vm.Live.Serien.Count);
    }

    [AvaloniaFact]
    public void Hinweis_bei_mehr_Streams_als_Einzellinien()
    {
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit));
        using var _ = s;
        var vm = Vm(f);

        vm.Config.Streams = LiveViewModel.MaxStreamLinien;
        TestHilfe.Rendern();
        Assert.False(f.NurSummeHinweis.IsVisible);

        vm.Config.Streams = LiveViewModel.MaxStreamLinien + 1;
        TestHilfe.Rendern();
        Assert.True(f.NurSummeHinweis.IsVisible);
        Assert.Contains(LiveViewModel.MaxStreamLinien.ToString(), f.NurSummeHinweis.Text);
        using var frame = f.CaptureRenderedFrame()!;
        Screenshot.Speichern(frame, "hinweis-nur-summe.png");
    }

    [AvaloniaFact]
    public async Task Udp_Reverse_zeigt_Jitter_und_Verlust()
    {
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: new DateiRunner("3.22.1/udp-reverse.jsonl"));
        using var _ = s;
        var vm = Vm(f);
        vm.Config.Host = "192.0.2.1";
        vm.Config.Dauer = 3;
        vm.Config.IstUdp = true;
        vm.Config.Reverse = true;

        await StartenUndWarten(vm);

        Assert.False(vm.Live.ZeigeSenden);
        Assert.Equal(3, vm.Live.EmpfangenPunkte.Count);
        Assert.NotNull(vm.Live.Jitter);
        Assert.Contains("ms", vm.Live.Jitter);
        Assert.Contains("%", vm.Live.Verlust);
        Assert.Null(vm.Live.Retransmits);

        using var frame = f.CaptureRenderedFrame()!;
        Screenshot.Speichern(frame, "hauptansicht-udp-reverse.png");
    }

    [AvaloniaFact]
    public async Task Stopp_beendet_laufenden_Test()
    {
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: new DateiRunner("3.22.1/tcp.jsonl") { Warten = true });
        using var _ = s;
        var vm = Vm(f);
        vm.Config.Host = "192.0.2.1";

        vm.Live.StartStopCommand.Execute(null);
        TestHilfe.Rendern();
        Assert.True(vm.Live.Laeuft);
        Assert.Equal("Stopp", vm.Live.StartStopText);
        Assert.False(vm.Config.Bearbeitbar);

        vm.Live.StartStopCommand.Execute(null);
        for (var i = 0; i < 100 && vm.Live.Laeuft; i++) { await Task.Delay(10); TestHilfe.Rendern(1); }

        Assert.False(vm.Live.Laeuft);
        Assert.Equal("Gestoppt.", vm.Live.StatusText);
        Assert.False(vm.Live.IstFehler);
        Assert.True(vm.Config.Bearbeitbar);
    }

    [AvaloniaFact]
    public void Reverse_und_Bidir_schliessen_sich_aus()
    {
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit));
        using var _ = s;
        var c = Vm(f).Config;

        c.Reverse = true;
        c.Bidirektional = true;
        Assert.False(c.Reverse);
        c.Reverse = true;
        Assert.False(c.Bidirektional);
    }

    [AvaloniaFact]
    public void Alte_Version_ohne_Bidir()
    {
        var alt = new IperfStatus(IperfZustand.Veraltet, "/usr/bin/iperf3", new IperfVersion(3, 6, 0));
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(alt));
        using var _ = s;
        Assert.False(Vm(f).Config.BidirVerfuegbar);
    }

    [AvaloniaFact]
    public void Letzte_Einstellungen_werden_wiederhergestellt()
    {
        var settings = new FakeSettings();
        settings.Einstellungen.LetzteKonfiguration = new TestConfig { Host = "192.0.2.1", DauerSekunden = 30, Protokoll = Protokoll.Udp };
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), settings: settings);
        using var _ = s;
        var c = Vm(f).Config;

        Assert.Equal("192.0.2.1", c.Host);
        Assert.Equal(30, c.Dauer);
        Assert.True(c.IstUdp);
        Assert.Equal("192.0.2.1", f.HostEingabe.Text);
    }

    [AvaloniaFact]
    public async Task Dunkles_Theme_mit_Erweitert()
    {
        Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
        try
        {
            var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: new DateiRunner("3.22.1/tcp-bidir.jsonl"));
            using var _ = s;
            var vm = Vm(f);
            vm.Config.Host = "192.0.2.1";
            vm.Config.Dauer = 3;
            vm.Config.Bidirektional = true;
            f.ErweitertKnopf.IsChecked = true;

            await StartenUndWarten(vm);

            Assert.Equal(ThemeVariant.Dark, f.ActualThemeVariant);
            using var frame = f.CaptureRenderedFrame()!;
            Screenshot.Speichern(frame, "hauptansicht-dunkel.png");
        }
        finally
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        }
    }

    [AvaloniaFact]
    public async Task Kachel_zeigt_Tooltip()
    {
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: new DateiRunner("3.22.1/tcp-bidir.jsonl"));
        using var _ = s;
        var vm = Vm(f);
        vm.Config.Host = "192.0.2.1";
        vm.Config.Dauer = 3;
        vm.Config.Bidirektional = true;
        await StartenUndWarten(vm);

        // Tooltip der Retransmit-Kachel öffnen und Inhalt prüfen
        ToolTip.SetIsOpen(f.RetransmitKachel, true);
        TestHilfe.Rendern();
        Assert.True(ToolTip.GetIsOpen(f.RetransmitKachel));
        Assert.Equal(PlacementMode.Pointer, ToolTip.GetPlacement(f.RetransmitKachel));
        var tipp = Assert.IsType<StackPanel>(ToolTip.GetTip(f.RetransmitKachel));
        Assert.Contains(tipp.Children.OfType<TextBlock>(), t => t.Text == "Retransmits");

        // Tooltip liegt headless in einem eigenen Popup-TopLevel: separat abbilden
        var popup = TopLevel.GetTopLevel(tipp)!;
        using var bild = popup.CaptureRenderedFrame()!;
        Screenshot.Speichern(bild, "tooltip-retransmits.png");
    }
}
