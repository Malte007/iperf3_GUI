using Iperf3Gui.Core.Models;
using Iperf3Gui.Core.Services;

namespace Iperf3Gui.Core.Tests;

public class TextParserTests
{
    /// <summary>Lässt eine Testdatei zeilenweise durch den Parser laufen.</summary>
    internal static List<IperfEreignis> Parsen(IIperfParser parser, string datei) =>
        File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Testdaten", datei))
            .Select(parser.Zeile).OfType<IperfEreignis>().ToList();

    [Fact]
    public void Tcp_316_liefert_drei_Intervalle_und_Ende()
    {
        var e = Parsen(new TextParser(), "3.16/tcp.txt");

        Assert.IsType<VerbundenEreignis>(e[0]);
        var punkte = e.OfType<IntervallEreignis>().SelectMany(i => i.Punkte).ToList();
        Assert.Equal([1d, 2d, 3d], punkte.Select(p => p.Sekunde));
        Assert.Equal(20.5e9, punkte[0].BitsProSekunde, 1);
        Assert.Equal([0, 4, 6], punkte.Select(p => p.Retransmits ?? -1));
        Assert.All(punkte, p => Assert.Equal(Richtung.Senden, p.Richtung));

        var ende = Assert.IsType<EndeEreignis>(e[^1]);
        var summe = Assert.Single(ende.Zusammenfassung);
        Assert.Equal(19.4e9, summe.BitsProSekunde, 1);
        Assert.Equal(10, summe.Retransmits);
    }

    [Fact]
    public void Udp_316_hat_Jitter_und_Verlust_in_der_Zusammenfassung()
    {
        var e = Parsen(new TextParser(), "3.16/udp.txt");

        var punkte = e.OfType<IntervallEreignis>().SelectMany(i => i.Punkte).ToList();
        Assert.Equal(3, punkte.Count);
        Assert.Equal(9.96e6, punkte[1].BitsProSekunde, 1);
        Assert.All(punkte, p => Assert.Null(p.Retransmits)); // Datagramm-Zähler ist kein Retransmit

        var summe = Assert.Single(Assert.IsType<EndeEreignis>(e[^1]).Zusammenfassung);
        Assert.Equal(0.031, summe.JitterMs);
        Assert.Equal(0, summe.VerlustProzent);
    }

    [Theory]
    [InlineData("3.16/fehler-nicht-erreichbar.txt", FehlerArt.NichtErreichbar)]
    [InlineData("3.16/fehler-belegt.txt", FehlerArt.ServerBelegt)]
    public void Fehler_316_werden_erkannt(string datei, FehlerArt art)
    {
        var f = Assert.IsType<FehlerEreignis>(Assert.Single(Parsen(new TextParser(), datei)));
        Assert.Equal(art, f.Art);
        Assert.DoesNotContain("iperf3: error", f.Meldung);
    }

    [Fact]
    public void Parallel_nutzt_nur_Summenzeilen()
    {
        var p = new TextParser();
        string[] zeilen =
        [
            "[  5] local 10.0.0.2 port 1 connected to 10.0.0.1 port 5201",
            "[  7] local 10.0.0.2 port 2 connected to 10.0.0.1 port 5201",
            "[  5]   0.00-1.00   sec  56.0 MBytes   470 Mbits/sec    0    300 KBytes",
            "[  7]   0.00-1.00   sec  56.0 MBytes   470 Mbits/sec    1    300 KBytes",
            "[SUM]   0.00-1.00   sec   112 MBytes   940 Mbits/sec    1",
        ];
        var punkte = zeilen.Select(p.Zeile).OfType<IntervallEreignis>().SelectMany(i => i.Punkte).ToList();

        var punkt = Assert.Single(punkte);
        Assert.Equal(940e6, punkt.BitsProSekunde, 1);
        Assert.Equal(1, punkt.Retransmits);
    }

    [Fact]
    public void Bidir_trennt_Richtungen()
    {
        var p = new TextParser();
        string[] zeilen =
        [
            "[  5] local 10.0.0.2 port 1 connected to 10.0.0.1 port 5201",
            "[  7] local 10.0.0.2 port 2 connected to 10.0.0.1 port 5201",
            "[  5][TX-C]   0.00-1.00   sec  50.0 MBytes   419 Mbits/sec    2    200 KBytes",
            "[  7][RX-C]   0.00-1.00   sec  60.0 MBytes   503 Mbits/sec",
        ];
        var punkte = zeilen.Select(p.Zeile).OfType<IntervallEreignis>().SelectMany(i => i.Punkte).ToList();

        Assert.Equal([Richtung.Senden, Richtung.Empfangen], punkte.Select(x => x.Richtung));
        Assert.Equal(503e6, punkte[1].BitsProSekunde, 1);
    }

    [Fact]
    public void Reverse_markiert_Empfangen()
    {
        var p = new TextParser();
        p.Zeile("Reverse mode, remote host 10.0.0.1 is sending");
        p.Zeile("[  5] local 10.0.0.2 port 1 connected to 10.0.0.1 port 5201");
        var e = Assert.IsType<IntervallEreignis>(p.Zeile("[  5]   0.00-1.00   sec   112 MBytes   941 Mbits/sec"));
        Assert.Equal(Richtung.Empfangen, e.Punkte[0].Richtung);
    }

    [Theory]
    [InlineData("3.16/tcp-parallel.txt", 68.3e9)]
    [InlineData("3.16/udp-parallel.txt", 20.1e6)]
    public void Parallel_316_liefert_alle_Intervalle(string datei, double summeBits)
    {
        // Echte Aufnahme mit -P: Die Trennlinie steht hier nach jedem Intervall
        var e = Parsen(new TextParser(), datei);

        var punkte = e.OfType<IntervallEreignis>().SelectMany(i => i.Punkte).ToList();
        Assert.Equal([1d, 2d, 3d], punkte.Select(p => p.Sekunde));
        var summe = Assert.Single(Assert.IsType<EndeEreignis>(e[^1]).Zusammenfassung);
        Assert.Equal(summeBits, summe.BitsProSekunde, 1);
    }

    [Fact]
    public void Parallel_bidir_316_liefert_beide_Richtungen_je_Intervall()
    {
        var e = Parsen(new TextParser(), "3.16/tcp-parallel-bidir.txt");

        var punkte = e.OfType<IntervallEreignis>().SelectMany(i => i.Punkte).ToList();
        Assert.Equal(6, punkte.Count);
        Assert.Equal(3, punkte.Count(p => p.Richtung == Richtung.Senden));
        Assert.Equal(47.1e9, punkte[0].BitsProSekunde, 1);
        Assert.Equal(2, Assert.IsType<EndeEreignis>(e[^1]).Zusammenfassung.Count);
    }

    [Fact]
    public void Parallel_316_liefert_Werte_je_Stream()
    {
        var punkte = Parsen(new TextParser(), "3.16/tcp-parallel.txt").OfType<IntervallEreignis>().SelectMany(i => i.Punkte).ToList();

        Assert.All(punkte, p => Assert.Equal(3, p.StreamBits!.Count));
        // Einzelwerte ergeben (gerundet) die Summe
        Assert.All(punkte, p => Assert.InRange(p.StreamBits!.Sum() / p.BitsProSekunde, 0.98, 1.02));
    }

    [Fact]
    public void Parallel_bidir_316_trennt_Streams_je_Richtung()
    {
        var punkte = Parsen(new TextParser(), "3.16/tcp-parallel-bidir.txt").OfType<IntervallEreignis>().SelectMany(i => i.Punkte).ToList();

        var erster = punkte[0];
        Assert.Equal(Richtung.Senden, erster.Richtung);
        Assert.Equal([23.4e9, 23.7e9], erster.StreamBits!);
        Assert.Equal([24.0e9, 24.4e9], punkte[1].StreamBits!);
    }

    [Fact]
    public void Einzelner_Stream_hat_keine_Streamwerte()
    {
        var punkte = Parsen(new TextParser(), "3.16/tcp.txt").OfType<IntervallEreignis>().SelectMany(i => i.Punkte);
        Assert.All(punkte, p => Assert.Null(p.StreamBits));
    }
}
