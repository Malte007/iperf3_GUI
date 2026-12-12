using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Iperf3Gui.Core.Models;
using Iperf3Gui.Services;
using Iperf3Gui.ViewModels;

namespace Iperf3Gui.Tests;

/// <summary>Sprache und Darstellung zur Laufzeit wechseln (M7).</summary>
public partial class SpracheThemeTests
{
    private static readonly IperfStatus Bereit = new(IperfZustand.Bereit, "/usr/local/bin/iperf3", new IperfVersion(3, 22, 1));

    /// <summary>Quellordner der App, ermittelt über den Pfad dieser Datei.</summary>
    private static string AppOrdner([CallerFilePath] string datei = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(datei)!, "..", "..", "src", "Iperf3Gui"));

    [GeneratedRegex(@"\{l:T (\w+)\}")]
    private static partial Regex XamlSchluessel();

    [GeneratedRegex(@"L\[""(\w+)""\]|\.T\(""(\w+)""|Instanz\[""(\w+)""\]|new\(""(Pruefen\w+)""")]
    private static partial Regex CodeSchluessel();

    [Theory]
    [InlineData("de-DE", "de")]
    [InlineData("de-AT", "de")]
    [InlineData("de-CH", "de")]
    [InlineData("en-US", "en")]
    [InlineData("fr-FR", "en")]
    [InlineData("", "en")]
    public void Erster_Start_waehlt_Sprache_nach_System(string kultur, string erwartet) =>
        Assert.Equal(erwartet, Lokalisierung.SpracheFuer(System.Globalization.CultureInfo.GetCultureInfo(kultur)));

    [Fact]
    public void Beide_Sprachen_haben_dieselben_Schluessel() =>
        Assert.Equal(Lokalisierung.Instanz.Schluessel("de").Order(), Lokalisierung.Instanz.Schluessel("en").Order());

    [Fact]
    public void Alle_verwendeten_Schluessel_existieren()
    {
        var ordner = AppOrdner();
        var kern = Path.GetFullPath(Path.Combine(ordner, "..", "Iperf3Gui.Core"));
        var benutzt = new HashSet<string>();
        foreach (var f in Directory.EnumerateFiles(ordner, "*.axaml", SearchOption.AllDirectories).Where(f => !f.Contains("/obj/") && !f.Contains("/bin/")))
            foreach (Match m in XamlSchluessel().Matches(File.ReadAllText(f)))
                benutzt.Add(m.Groups[1].Value);
        foreach (var f in Directory.EnumerateFiles(ordner, "*.cs", SearchOption.AllDirectories)
                     .Concat(Directory.EnumerateFiles(kern, "*.cs", SearchOption.AllDirectories))
                     .Where(f => !f.Contains("/obj/") && !f.Contains("/bin/")))
            foreach (Match m in CodeSchluessel().Matches(File.ReadAllText(f)))
                benutzt.Add(m.Groups.Values.Skip(1).First(g => g.Success).Value);

        Assert.True(benutzt.Count > 50, $"nur {benutzt.Count} Schlüssel gefunden");
        Assert.Empty(benutzt.Except(Lokalisierung.Instanz.Schluessel("de")));
    }

    [Fact]
    public void Keine_festen_Texte_in_XAML()
    {
        // Erlaubt: Produktname, Protokolle, Sprachkürzel, Exportformate und Symbole
        string[] erlaubt = ["iperf3", "TCP", "UDP", "DE", "EN", "CSV", "JSON", "PNG", "✕", "◐"];
        var attribut = new Regex(@"\b(Text|Content|Header|ToolTip\.Tip|PlaceholderText|Title)=""([^""{]+)""");
        var funde = Directory.EnumerateFiles(AppOrdner(), "*.axaml", SearchOption.AllDirectories)
            .Where(f => !f.Contains("/obj/") && !f.Contains("/bin/"))
            .SelectMany(f => attribut.Matches(File.ReadAllText(f)).Select(m => m.Groups[2].Value))
            .Where(t => !erlaubt.Contains(t))
            .ToList();
        Assert.Empty(funde);
    }

    [AvaloniaFact]
    public async Task Sprachwechsel_ohne_Neustart()
    {
        var settings = new FakeSettings();
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), settings: settings, runner: new DateiRunner("3.22.1/tcp.jsonl"));
        using var _ = s;
        var vm = (MainViewModel)f.DataContext!;
        Assert.Equal("Bereit", vm.Live.StatusText);

        vm.IstEnglisch = true;
        TestHilfe.Rendern();
        Assert.Equal("Server (host or IP)", f.HostEingabe.PlaceholderText);
        Assert.Equal("Ready", vm.Live.StatusText);
        Assert.Equal("Time (s)", vm.Live.XAchsen[0].Name);
        Assert.Equal("en", settings.Einstellungen.Sprache);
        Assert.True(f.SpracheEn.IsChecked);

        // Lauf auf Englisch, danach zurück auf Deutsch: Statusmeldung wechselt mit
        vm.Config.Host = "192.0.2.1";
        vm.Config.Dauer = 3;
        vm.Live.StartStopCommand.Execute(null);
        for (var i = 0; i < 200 && (vm.Live.Laeuft || vm.Live.StatusText == "Ready"); i++)
        {
            await Task.Delay(10);
            TestHilfe.Rendern(1);
        }
        Assert.StartsWith("Done · ", vm.Live.StatusText);
        Assert.Matches(@"^\d\d/\d\d ", vm.Verlauf.Eintraege[0].Titel);

        vm.IstDeutsch = true;
        TestHilfe.Rendern();
        Assert.StartsWith("Fertig · ", vm.Live.StatusText);
        Assert.Equal("Server (Host oder IP)", f.HostEingabe.PlaceholderText);
        Assert.Matches(@"^\d\d\.\d\d\. ", vm.Verlauf.Eintraege[0].Titel);
    }

    [AvaloniaFact]
    public void Theme_wechselt_und_wird_gespeichert()
    {
        var settings = new FakeSettings();
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), settings: settings);
        using var _ = s;
        var vm = (MainViewModel)f.DataContext!;
        try
        {
            vm.ThemeDunkel = true;
            TestHilfe.Rendern();
            Assert.Equal(ThemeVariant.Dark, f.ActualThemeVariant);
            Assert.Equal(ThemeWahl.Dunkel, settings.Einstellungen.Theme);
            Assert.False(vm.ThemeSystem);

            vm.ThemeHell = true;
            TestHilfe.Rendern();
            Assert.Equal(ThemeVariant.Light, f.ActualThemeVariant);
        }
        finally
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        }
    }

    [AvaloniaFact]
    public void Theme_wechselt_per_Klick_im_Menue()
    {
        var settings = new FakeSettings();
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), settings: settings);
        using var _ = s;
        try
        {
            // Menü öffnen und auf „Dunkel“ klicken wie ein Nutzer
            var menue = (Avalonia.Controls.MenuFlyout)f.ThemeKnopf.Flyout!;
            menue.ShowAt(f.ThemeKnopf);
            TestHilfe.Rendern();
            var dunkel = menue.Items.OfType<Avalonia.Controls.MenuItem>().Last();
            dunkel.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.MenuItem.ClickEvent));
            TestHilfe.Rendern();

            Assert.Equal(ThemeVariant.Dark, f.ActualThemeVariant);
            Assert.Equal(ThemeWahl.Dunkel, settings.Einstellungen.Theme);
            Assert.True(dunkel.IsChecked);
        }
        finally
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        }
    }

    [AvaloniaFact]
    public async Task Screenshot_englisch_dunkel_mit_Menue()
    {
        var settings = new FakeSettings();
        settings.Einstellungen.Sprache = "en";
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit), settings: settings, runner: new DateiRunner("3.22.1/udp.jsonl"));
        using var _ = s;
        var vm = (MainViewModel)f.DataContext!;
        try
        {
            vm.ThemeDunkel = true;
            vm.Config.Host = "192.0.2.1";
            vm.Config.Dauer = 3;
            vm.Config.IstUdp = true;
            vm.Live.StartStopCommand.Execute(null);
            for (var i = 0; i < 200 && (vm.Live.Laeuft || vm.Live.StatusText == "Ready"); i++)
            {
                await Task.Delay(10);
                TestHilfe.Rendern(1);
            }
            for (var i = 0; i < 60; i++)
            {
                await Task.Delay(20);
                TestHilfe.Rendern(1);
            }
            f.ThemeKnopf.Flyout!.ShowAt(f.ThemeKnopf);
            TestHilfe.Rendern();
            using var bild = f.CaptureRenderedFrame()!;
            Screenshot.Speichern(bild, "sprache-englisch-dunkel.png");
            f.ThemeKnopf.Flyout.Hide();
        }
        finally
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
            Lokalisierung.Instanz.Setzen("de");
        }
    }
}
