using Iperf3Gui.Core.Services;

namespace Iperf3Gui.Core.Tests;

public sealed class SettingsServiceTests : IDisposable
{
    private readonly string _ordner = Path.Combine(Path.GetTempPath(), "iperf3gui-tests-" + Guid.NewGuid());
    private string Datei => Path.Combine(_ordner, "unter", "einstellungen.json");

    public void Dispose()
    {
        if (Directory.Exists(_ordner))
            Directory.Delete(_ordner, recursive: true);
    }

    [Fact]
    public void Speichern_und_Laden()
    {
        var s = new JsonSettingsService(Datei);
        s.Einstellungen.IperfPfad = "/usr/bin/iperf3";
        s.Speichern();

        Assert.Equal("/usr/bin/iperf3", new JsonSettingsService(Datei).Einstellungen.IperfPfad);
    }

    [Fact]
    public void Fehlende_Datei_liefert_Standardwerte() =>
        Assert.Null(new JsonSettingsService(Datei).Einstellungen.IperfPfad);

    [Fact]
    public void Kaputte_Datei_liefert_Standardwerte()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Datei)!);
        File.WriteAllText(Datei, "{ kein json");
        Assert.Null(new JsonSettingsService(Datei).Einstellungen.IperfPfad);
    }
}
