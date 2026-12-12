using System.Globalization;
using System.Text.Json;
using Iperf3Gui.Core.Models;
using Iperf3Gui.Core.Services;

namespace Iperf3Gui.Core.Tests;

public sealed class VerlaufUndExportTests : IDisposable
{
    private readonly string _ordner = Path.Combine(Path.GetTempPath(), "iperf3gui-verlauf-" + Guid.NewGuid());
    private string Datei => Path.Combine(_ordner, "verlauf.json");

    public void Dispose()
    {
        if (Directory.Exists(_ordner))
            Directory.Delete(_ordner, recursive: true);
    }

    /// <summary>Kleiner TCP-Bidir-Lauf mit zwei Sekunden.</summary>
    private static TestErgebnis Beispiel(DateTimeOffset? zeit = null) => new()
    {
        Zeitpunkt = zeit ?? new DateTimeOffset(2026, 12, 12, 13, 20, 0, TimeSpan.FromHours(1)),
        Konfiguration = new TestConfig { Host = "192.0.2.1", DauerSekunden = 2, Bidirektional = true },
        IperfVersion = "3.22.1",
        Punkte =
        [
            new Messpunkt(1.0012, 905_300_000) { Retransmits = 3 },
            new Messpunkt(1.0012, 640_000_000) { Richtung = Richtung.Empfangen },
            new Messpunkt(2.0015, 899_000_000) { Retransmits = 0 },
            new Messpunkt(2.0015, 650_500_000) { Richtung = Richtung.Empfangen },
        ],
        Zusammenfassung =
        [
            new Messpunkt(2, 902_000_000) { Retransmits = 3 },
            new Messpunkt(2, 645_000_000) { Richtung = Richtung.Empfangen },
        ],
    };

    [Fact]
    public void Verlauf_uebersteht_Neustart()
    {
        var lauf = Beispiel();
        new JsonVerlaufSpeicher(Datei).Hinzufuegen(lauf);

        var geladen = Assert.Single(new JsonVerlaufSpeicher(Datei).Laeufe);
        Assert.Equal(lauf.Id, geladen.Id);
        Assert.Equal(lauf.Zeitpunkt, geladen.Zeitpunkt);
        Assert.Equal(lauf.Konfiguration, geladen.Konfiguration);
        Assert.Equal(lauf.Punkte, geladen.Punkte);
        Assert.Equal(645_000_000, geladen.Schnitt(Richtung.Empfangen));
    }

    [Fact]
    public void Streamwerte_ueberstehen_Neustart()
    {
        var basis = Beispiel();
        var lauf = new TestErgebnis
        {
            Zeitpunkt = basis.Zeitpunkt, Konfiguration = basis.Konfiguration, IperfVersion = basis.IperfVersion,
            Punkte = [basis.Punkte[0] with { StreamBits = [400e6, 505.3e6] }, .. basis.Punkte.Skip(1)],
        };
        new JsonVerlaufSpeicher(Datei).Hinzufuegen(lauf);

        var geladen = Assert.Single(new JsonVerlaufSpeicher(Datei).Laeufe);
        Assert.Equal([400e6, 505.3e6], geladen.Punkte[0].StreamBits!);
        Assert.Null(geladen.Punkte[1].StreamBits);
    }

    [Fact]
    public void Neuester_zuerst_und_begrenzt()
    {
        var s = new JsonVerlaufSpeicher(Datei);
        var start = DateTimeOffset.Now;
        for (var i = 0; i < JsonVerlaufSpeicher.MaxLaeufe + 5; i++)
            s.Hinzufuegen(Beispiel(start.AddMinutes(i)));

        var geladen = new JsonVerlaufSpeicher(Datei).Laeufe;
        Assert.Equal(JsonVerlaufSpeicher.MaxLaeufe, geladen.Count);
        Assert.Equal(start.AddMinutes(JsonVerlaufSpeicher.MaxLaeufe + 4), geladen[0].Zeitpunkt);
    }

    [Fact]
    public void Entfernen_wird_gespeichert()
    {
        var s = new JsonVerlaufSpeicher(Datei);
        var a = Beispiel();
        s.Hinzufuegen(a);
        s.Hinzufuegen(Beispiel());
        s.Entfernen(a.Id);

        Assert.DoesNotContain(new JsonVerlaufSpeicher(Datei).Laeufe, l => l.Id == a.Id);
    }

    [Fact]
    public void AlleEntfernen_wird_gespeichert()
    {
        var s = new JsonVerlaufSpeicher(Datei);
        s.Hinzufuegen(Beispiel());
        s.AlleEntfernen();
        Assert.Empty(new JsonVerlaufSpeicher(Datei).Laeufe);
    }

    [Fact]
    public void Beschaedigte_Datei_ergibt_leeren_Verlauf()
    {
        Directory.CreateDirectory(_ordner);
        File.WriteAllText(Datei, "{ kaputt");
        Assert.Empty(new JsonVerlaufSpeicher(Datei).Laeufe);
    }

    [Fact]
    public void Csv_deutsch_mit_Semikolon_und_Komma()
    {
        var csv = Export.AlsCsv(Beispiel(), CultureInfo.GetCultureInfo("de-DE"));
        var zeilen = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal("Sekunde;Richtung;Mbit/s;Retransmits;Jitter (ms);Verlust (%)", zeilen[0]);
        Assert.Equal("1,001;Senden;905,3;3;;", zeilen[1]);
        Assert.Equal("1,001;Empfangen;640;;;", zeilen[2]);
        Assert.Equal(5, zeilen.Length);
    }

    [Fact]
    public void Csv_englisch_mit_Komma_und_Punkt()
    {
        var csv = Export.AlsCsv(Beispiel(), CultureInfo.GetCultureInfo("en-US"));
        Assert.Contains("1.001,Senden,905.3,3,,", csv);
    }

    [Fact]
    public void Json_laesst_sich_wieder_einlesen()
    {
        var json = Export.AlsJson(Beispiel());
        Assert.Contains("\"Richtung\": \"Empfangen\"", json);
        var zurueck = JsonSerializer.Deserialize<TestErgebnis>(json, JsonVerlaufSpeicher.JsonOptionen)!;
        Assert.Equal(4, zurueck.Punkte.Count);
    }

    [Fact]
    public void Dateiname_mit_Zeit_und_Host() =>
        Assert.Equal("iperf3_2026-12-12_1320_192.0.2.1", Export.Dateiname(Beispiel()));

    [Fact]
    public void Kurzinfo_beschreibt_Optionen() =>
        Assert.Equal("TCP · Bidir", Beispiel().Kurzinfo);
}
