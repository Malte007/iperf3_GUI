using Avalonia.VisualTree;
using System.Text.Json;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Iperf3Gui.Core.Models;
using Iperf3Gui.Core.Services;
using Iperf3Gui.Services;
using Iperf3Gui.ViewModels;

namespace Iperf3Gui.Tests;

/// <summary>Verlauf, Vergleich im Diagramm und Export (M6).</summary>
public sealed class VerlaufTests : IDisposable
{
    private static readonly IperfStatus Bereit = new(IperfZustand.Bereit, "/usr/local/bin/iperf3", new IperfVersion(3, 22, 1));
    private readonly string _ordner = Directory.CreateTempSubdirectory("iperf3gui-ui-").FullName;

    public void Dispose() => Directory.Delete(_ordner, recursive: true);

    private static async Task Warten(Func<bool> fertig)
    {
        for (var i = 0; i < 300 && !fertig(); i++)
        {
            await Task.Delay(10);
            TestHilfe.Rendern(1);
        }
    }

    /// <summary>Führt nacheinander Tests mit den angegebenen Testdateien aus.</summary>
    private static async Task Laeufe(MainViewModel vm, params (string Datei, Action<TestConfigViewModel> Optionen)[] laeufe)
    {
        foreach (var (_, optionen) in laeufe)
        {
            vm.Config.Host = "192.0.2.1";
            vm.Config.Dauer = 3;
            optionen(vm.Config);
            var vorher = vm.Verlauf.Eintraege.Count;
            vm.Live.StartStopCommand.Execute(null);
            await Warten(() => !vm.Live.Laeuft && vm.Verlauf.Eintraege.Count > vorher);
        }
    }

    private static readonly (string, Action<TestConfigViewModel>)[] DreiLaeufe =
    [
        ("3.22.1/tcp.jsonl", c => { }),
        ("3.22.1/tcp-reverse.jsonl", c => c.Reverse = true),
        ("3.22.1/tcp-bidir.jsonl", c => c.Bidirektional = true),
    ];

    private static DateiRunner Runner() => new("3.22.1/tcp.jsonl", "3.22.1/tcp-reverse.jsonl", "3.22.1/tcp-bidir.jsonl", "3.22.1/tcp-parallel.jsonl");

    [AvaloniaFact]
    public async Task Fertiger_Lauf_landet_im_Verlauf_und_uebersteht_Neustart()
    {
        var datei = Path.Combine(_ordner, "verlauf.json");
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: Runner(), verlauf: new JsonVerlaufSpeicher(datei));
        var vm = (MainViewModel)f.DataContext!;
        await Laeufe(vm, DreiLaeufe[0]);
        f.Close();
        s.Dispose();

        // „Neustart“: neuer Container, gleiche Datei
        var (f2, s2) = TestHilfe.FensterMit(new FakeLocator(Bereit), verlauf: new JsonVerlaufSpeicher(datei));
        using var _ = s2;
        var eintrag = Assert.Single(((MainViewModel)f2.DataContext!).Verlauf.Eintraege);
        Assert.StartsWith("TCP · ↑ ", eintrag.Info);
        Assert.Contains("192.0.2.1", eintrag.Titel);
    }

    [AvaloniaFact]
    public async Task Auswahl_zeigt_alten_Lauf()
    {
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: Runner());
        using var _ = s;
        var vm = (MainViewModel)f.DataContext!;
        await Laeufe(vm, DreiLaeufe[0], DreiLaeufe[1]);

        // Ältester Lauf (TCP, nur Senden) unten in der Liste
        vm.Verlauf.Ausgewaehlt = vm.Verlauf.Eintraege[^1];
        TestHilfe.Rendern();

        Assert.True(vm.Live.ZeigeSenden);
        Assert.False(vm.Live.ZeigeEmpfangen);
        Assert.Equal(3, vm.Live.SendenPunkte.Count);
        Assert.StartsWith("Lauf vom ", vm.Live.StatusText);
        Assert.Same(vm.Verlauf.Eintraege[^1].Ergebnis, vm.Live.AktuellesErgebnis);
    }

    [AvaloniaFact]
    public async Task Drei_Laeufe_ueberlagern_vierter_gesperrt()
    {
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: Runner());
        using var _ = s;
        var vm = (MainViewModel)f.DataContext!;
        // Fünf Läufe: [0] wird angezeigt, [1]–[3] verglichen, [4] ist der vierte Vergleich
        await Laeufe(vm, [.. DreiLaeufe, ("3.22.1/tcp-parallel.jsonl", c => c.Streams = 4), ("3.22.1/tcp-parallel.jsonl", c => c.Streams = 4)]);
        var e = vm.Verlauf.Eintraege;
        Assert.Equal(5, e.Count);

        foreach (var v in e.Skip(1).Take(3))
            v.ImVergleich = true;
        TestHilfe.Rendern();

        // 2 eigene Serien + TCP-Parallel (1) + Bidir (2) + TCP-Reverse (1)
        Assert.Equal(2 + 4, vm.Live.Serien.Count);
        Assert.False(e[4].KannVergleichen);
        Assert.All(e.Skip(1).Take(3), v => Assert.NotNull(v.Markierung));

        // Einen abwählen: vierter wieder wählbar, angezeigter bleibt gesperrt
        e[1].ImVergleich = false;
        Assert.True(e[4].KannVergleichen);
        Assert.False(e[0].KannVergleichen);
    }

    [AvaloniaFact]
    public async Task Angezeigter_Lauf_ist_nicht_vergleichbar()
    {
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: Runner());
        using var _ = s;
        var vm = (MainViewModel)f.DataContext!;
        await Laeufe(vm, DreiLaeufe[0], DreiLaeufe[1]);
        var e = vm.Verlauf.Eintraege;

        // Neuester Lauf wird angezeigt: Häkchen gesperrt
        Assert.False(e[0].KannVergleichen);
        e[1].ImVergleich = true;
        Assert.Equal(3, vm.Live.Serien.Count);

        // Verglichenen Lauf anzeigen: fällt aus dem Vergleich, keine doppelte Linie
        vm.Verlauf.Ausgewaehlt = e[1];
        TestHilfe.Rendern();
        Assert.False(e[1].ImVergleich);
        Assert.False(e[1].KannVergleichen);
        Assert.True(e[1].IstAngezeigt);
        Assert.False(e[0].IstAngezeigt);
        Assert.True(e[0].KannVergleichen);
        Assert.Equal(2, vm.Live.Serien.Count);
    }

    [AvaloniaFact]
    public async Task Loeschen_entfernt_Eintrag_und_Vergleich()
    {
        var speicher = new FakeVerlauf();
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: Runner(), verlauf: speicher);
        using var _ = s;
        var vm = (MainViewModel)f.DataContext!;
        await Laeufe(vm, DreiLaeufe[0], DreiLaeufe[1]);
        vm.Verlauf.Eintraege[1].ImVergleich = true;

        vm.Verlauf.LoeschenCommand.Execute(vm.Verlauf.Eintraege[1]);

        Assert.Single(vm.Verlauf.Eintraege);
        Assert.Single(speicher.Laeufe);
        Assert.Equal(2, vm.Live.Serien.Count);
    }

    [AvaloniaFact]
    public async Task Alle_loeschen_leert_Verlauf()
    {
        var speicher = new FakeVerlauf();
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: Runner(), verlauf: speicher);
        using var _ = s;
        var vm = (MainViewModel)f.DataContext!;
        await Laeufe(vm, DreiLaeufe[0], DreiLaeufe[1]);
        vm.Verlauf.Eintraege[1].ImVergleich = true;
        Assert.True(f.AlleLoeschenKnopf.IsVisible);

        // Rückfrage öffnen und für die Sichtprüfung festhalten
        f.AlleLoeschenKnopf.Flyout!.ShowAt(f.AlleLoeschenKnopf);
        TestHilfe.Rendern();
        using (var bild = f.CaptureRenderedFrame()!)
            Screenshot.Speichern(bild, "verlauf-alle-loeschen.png");
        f.AlleLoeschenKnopf.Flyout.Hide();

        vm.Verlauf.AlleLoeschenCommand.Execute(null);
        TestHilfe.Rendern();

        Assert.Empty(vm.Verlauf.Eintraege);
        Assert.Empty(speicher.Laeufe);
        Assert.True(vm.Verlauf.IstLeer);
        Assert.Equal(2, vm.Live.Serien.Count);
        Assert.False(f.AlleLoeschenKnopf.IsVisible);
    }

    [AvaloniaFact]
    public async Task Alle_loeschen_per_Mausklick()
    {
        var speicher = new FakeVerlauf();
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: Runner(), verlauf: speicher);
        using var _ = s;
        var vm = (MainViewModel)f.DataContext!;
        await Laeufe(vm, DreiLaeufe[0]);

        // Wie ein Nutzer: „Alle löschen“ anklicken, dann „Löschen“ in der Rückfrage
        Klicken(f, f.AlleLoeschenKnopf);
        var inhalt = (Avalonia.Controls.Control)((Avalonia.Controls.Flyout)f.AlleLoeschenKnopf.Flyout!).Content!;
        var bestaetigen = inhalt.GetVisualDescendants().OfType<Avalonia.Controls.Button>()
            .First(b => b.Name == "AlleLoeschenBestaetigen");
        Klicken(f, bestaetigen);

        Assert.Empty(vm.Verlauf.Eintraege);
        Assert.Empty(speicher.Laeufe);
        Assert.False(f.AlleLoeschenKnopf.Flyout!.IsOpen);
    }

    [AvaloniaFact]
    public async Task Export_und_Theme_per_Mausklick_im_Menue()
    {
        var auswahl = new FakeDateiAuswahl(null) { ExportOrdner = _ordner };
        var settings = new FakeSettings();
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), settings: settings, runner: new DateiRunner("3.22.1/tcp.jsonl"), dateiAuswahl: auswahl);
        using var _ = s;
        var vm = (MainViewModel)f.DataContext!;
        await Laeufe(vm, DreiLaeufe[0]);
        try
        {
            // Export ▾ → CSV
            Klicken(f, f.ExportKnopf);
            var csv = ((Avalonia.Controls.MenuFlyout)f.ExportKnopf.Flyout!).Items.OfType<Avalonia.Controls.MenuItem>().First();
            Klicken(f, csv);
            await Warten(() => Directory.GetFiles(_ordner, "*.csv").Length > 0);
            Assert.Single(Directory.GetFiles(_ordner, "*.csv"));

            // ◐ → Dunkel
            Klicken(f, f.ThemeKnopf);
            var dunkel = ((Avalonia.Controls.MenuFlyout)f.ThemeKnopf.Flyout!).Items.OfType<Avalonia.Controls.MenuItem>().Last();
            Klicken(f, dunkel);
            Assert.Equal(ThemeWahl.Dunkel, settings.Einstellungen.Theme);
        }
        finally
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        }
    }

    /// <summary>Echter Mausklick (Drücken und Loslassen) auf die Mitte eines Steuerelements.</summary>
    private static void Klicken(Avalonia.Controls.Window f, Avalonia.Controls.Control c)
    {
        var mitte = c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), f)!.Value;
        f.MouseMove(mitte);
        f.MouseDown(mitte, Avalonia.Input.MouseButton.Left);
        f.MouseUp(mitte, Avalonia.Input.MouseButton.Left);
        TestHilfe.Rendern();
    }

    [AvaloniaFact]
    public async Task Export_als_csv_json_und_png()
    {
        var auswahl = new FakeDateiAuswahl(null) { ExportOrdner = _ordner };
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), runner: new DateiRunner("3.22.1/tcp-bidir.jsonl"), dateiAuswahl: auswahl);
        using var _ = s;
        var vm = (MainViewModel)f.DataContext!;
        Assert.False(vm.ExportMoeglich);
        await Laeufe(vm, DreiLaeufe[2]);
        Assert.True(vm.ExportMoeglich);

        foreach (var format in new[] { "csv", "json", "png" })
        {
            await vm.ExportierenCommand.ExecuteAsync(format);
            TestHilfe.Rendern();
        }

        var dateien = Directory.GetFiles(_ordner).ToDictionary(d => Path.GetExtension(d));
        var csv = await File.ReadAllLinesAsync(dateien[".csv"]);
        Assert.Equal(1 + 6, csv.Length); // Kopf + 3 s × 2 Richtungen
        var json = JsonSerializer.Deserialize<TestErgebnis>(await File.ReadAllTextAsync(dateien[".json"]), JsonVerlaufSpeicher.JsonOptionen)!;
        Assert.True(json.Konfiguration.Bidirektional);
        var png = await File.ReadAllBytesAsync(dateien[".png"]);
        Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }, png[..4]);
        Assert.StartsWith("Exportiert: ", vm.Live.StatusText);

        // PNG für die Sichtprüfung neben die Testbinärdateien legen
        File.Copy(dateien[".png"], Path.Combine(AppContext.BaseDirectory, "export-diagramm.png"), overwrite: true);
    }

    [AvaloniaTheory]
    [InlineData("hell", "de")]
    [InlineData("dunkel", "de")]
    [InlineData("hell", "en")]
    [InlineData("dunkel", "en")]
    public async Task Screenshot_mit_Vergleich(string theme, string sprache)
    {
        var settings = new FakeSettings();
        settings.Einstellungen.Sprache = sprache;
        Application.Current!.RequestedThemeVariant = theme == "dunkel" ? ThemeVariant.Dark : ThemeVariant.Light;
        try
        {
            var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), settings: settings, runner: Runner());
            using var _ = s;
            var vm = (MainViewModel)f.DataContext!;
            await Laeufe(vm, DreiLaeufe);
            vm.Verlauf.Eintraege[1].ImVergleich = true;
            vm.Verlauf.Eintraege[2].ImVergleich = true;
            vm.Verlauf.Ausgewaehlt = vm.Verlauf.Eintraege[0];

            // Diagramm-Animationen auslaufen lassen
            for (var i = 0; i < 60; i++)
            {
                await Task.Delay(20);
                TestHilfe.Rendern(1);
            }
            using var bild = f.CaptureRenderedFrame()!;
            // Deutsch für die Sichtprüfung, Englisch für die README
            Screenshot.Speichern(bild, sprache == "de" ? $"verlauf-{theme}.png" : $"readme-{(theme == "hell" ? "light" : "dark")}.png");
        }
        finally
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
            Lokalisierung.Instanz.Setzen("de");
        }
    }
}
