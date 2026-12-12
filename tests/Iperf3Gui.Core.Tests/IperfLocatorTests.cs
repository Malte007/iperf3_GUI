using Iperf3Gui.Core.Models;
using Iperf3Gui.Core.Services;

namespace Iperf3Gui.Core.Tests;

public class IperfLocatorTests
{
    /// <summary>Gefälschte Umgebung: Dateien, Variablen und die jeweilige --version-Ausgabe.</summary>
    private sealed class FakeUmgebung(Plattform plattform) : IUmgebung, IProzessStarter
    {
        public Dictionary<string, string> Programme { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> Variablen { get; } = [];
        public List<string> Aufrufe { get; } = [];

        public Plattform Plattform => plattform;
        public bool DateiExistiert(string pfad) => Programme.ContainsKey(pfad);
        public string? Variable(string name) => Variablen.GetValueOrDefault(name);

        public Task<ProzessAusgabe?> AusfuehrenAsync(string datei, string argumente, TimeSpan zeitlimit, CancellationToken ct = default)
        {
            Aufrufe.Add(datei);
            return Task.FromResult<ProzessAusgabe?>(new ProzessAusgabe(0, Programme[datei], ""));
        }
    }

    private sealed class FakeSettings : ISettingsService
    {
        public AppEinstellungen Einstellungen { get; } = new();
        public int Gespeichert { get; private set; }
        public void Speichern() => Gespeichert++;
    }

    private const string V322 = "iperf 3.22.1 (cJSON 1.7.15)";
    private const string V316 = "iperf 3.16 (cJSON 1.7.15)";

    private static (IperfLocator, FakeUmgebung, FakeSettings) Erzeugen(Plattform p = Plattform.Linux)
    {
        var u = new FakeUmgebung(p);
        var s = new FakeSettings();
        return (new IperfLocator(s, u, u), u, s);
    }

    [Fact]
    public async Task Gefunden_im_PATH_aktuelle_Version_ist_Bereit()
    {
        var (locator, u, _) = Erzeugen();
        u.Variablen["PATH"] = "/home/x/bin:/usr/local/bin";
        u.Programme["/usr/local/bin/iperf3"] = V322;

        var status = await locator.PruefenAsync(TestContext.Current.CancellationToken);

        Assert.Equal(IperfZustand.Bereit, status.Zustand);
        Assert.Equal("/usr/local/bin/iperf3", status.Pfad);
        Assert.Equal(new IperfVersion(3, 22, 1), status.Version);
    }

    [Fact]
    public async Task Alte_Version_ist_Veraltet_aber_nutzbar()
    {
        var (locator, u, _) = Erzeugen();
        u.Programme["/usr/bin/iperf3"] = V316; // nur bekannter Ordner, PATH leer

        var status = await locator.PruefenAsync(TestContext.Current.CancellationToken);

        Assert.Equal(IperfZustand.Veraltet, status.Zustand);
        Assert.True(status.Nutzbar);
    }

    [Fact]
    public async Task Nichts_vorhanden_ist_NichtGefunden()
    {
        var (locator, _, _) = Erzeugen();
        var status = await locator.PruefenAsync(TestContext.Current.CancellationToken);
        Assert.Equal(IperfZustand.NichtGefunden, status.Zustand);
        Assert.False(status.Nutzbar);
    }

    [Fact]
    public async Task Gespeicherter_Pfad_fehlt_und_sonst_nichts_ist_PfadUngueltig()
    {
        var (locator, _, s) = Erzeugen();
        s.Einstellungen.IperfPfad = "/opt/weg/iperf3";

        var status = await locator.PruefenAsync(TestContext.Current.CancellationToken);

        Assert.Equal(IperfZustand.PfadUngueltig, status.Zustand);
    }

    [Fact]
    public async Task Gespeicherter_Pfad_fehlt_aber_PATH_hat_iperf3()
    {
        var (locator, u, s) = Erzeugen();
        s.Einstellungen.IperfPfad = "/opt/weg/iperf3";
        u.Variablen["PATH"] = "/usr/bin";
        u.Programme["/usr/bin/iperf3"] = V322;

        var status = await locator.PruefenAsync(TestContext.Current.CancellationToken);

        Assert.Equal(IperfZustand.Bereit, status.Zustand);
        Assert.Equal("/usr/bin/iperf3", status.Pfad);
    }

    [Fact]
    public async Task Gespeicherter_Pfad_hat_Vorrang_vor_PATH()
    {
        var (locator, u, s) = Erzeugen();
        s.Einstellungen.IperfPfad = "/opt/iperf/iperf3";
        u.Programme["/opt/iperf/iperf3"] = V316;
        u.Variablen["PATH"] = "/usr/bin";
        u.Programme["/usr/bin/iperf3"] = V322;

        var status = await locator.PruefenAsync(TestContext.Current.CancellationToken);

        Assert.Equal("/opt/iperf/iperf3", status.Pfad);
        Assert.Single(u.Aufrufe);
    }

    [Fact]
    public async Task Fremdes_Programm_gleichen_Namens_wird_uebersprungen()
    {
        var (locator, u, _) = Erzeugen();
        u.Variablen["PATH"] = "/home/x/bin:/usr/bin";
        u.Programme["/home/x/bin/iperf3"] = "kein iperf";
        u.Programme["/usr/bin/iperf3"] = V322;

        var status = await locator.PruefenAsync(TestContext.Current.CancellationToken);

        Assert.Equal("/usr/bin/iperf3", status.Pfad);
    }

    [Fact]
    public async Task Windows_findet_Chocolatey_mit_exe_Endung()
    {
        var (locator, u, _) = Erzeugen(Plattform.Windows);
        u.Variablen["PATH"] = @"C:\Windows\system32;""C:\Tools""";
        u.Variablen["ProgramData"] = @"C:\ProgramData";
        u.Programme[@"C:\ProgramData\chocolatey\bin\iperf3.exe"] = V322;

        var status = await locator.PruefenAsync(TestContext.Current.CancellationToken);

        Assert.Equal(@"C:\ProgramData\chocolatey\bin\iperf3.exe", status.Pfad);
    }

    [Fact]
    public async Task MacOS_findet_Homebrew()
    {
        var (locator, u, _) = Erzeugen(Plattform.MacOS);
        u.Programme["/opt/homebrew/bin/iperf3"] = V322;

        var status = await locator.PruefenAsync(TestContext.Current.CancellationToken);

        Assert.Equal("/opt/homebrew/bin/iperf3", status.Pfad);
    }

    [Fact]
    public async Task Gueltiger_Pfad_wird_uebernommen_und_gespeichert()
    {
        var (locator, u, s) = Erzeugen();
        u.Programme["/opt/iperf/iperf3"] = V322;

        var status = await locator.PfadUebernehmenAsync("/opt/iperf/iperf3", TestContext.Current.CancellationToken);

        Assert.Equal(IperfZustand.Bereit, status.Zustand);
        Assert.Equal("/opt/iperf/iperf3", s.Einstellungen.IperfPfad);
        Assert.Equal(1, s.Gespeichert);
    }

    [Fact]
    public async Task Ungueltiger_Pfad_wird_nicht_gespeichert()
    {
        var (locator, u, s) = Erzeugen();
        u.Programme["/tmp/foo"] = "irgendwas";

        var status = await locator.PfadUebernehmenAsync("/tmp/foo", TestContext.Current.CancellationToken);

        Assert.Equal(IperfZustand.PfadUngueltig, status.Zustand);
        Assert.Null(s.Einstellungen.IperfPfad);
        Assert.Equal(0, s.Gespeichert);
    }
}
