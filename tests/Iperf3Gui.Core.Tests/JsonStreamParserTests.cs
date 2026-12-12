using Iperf3Gui.Core.Models;
using Iperf3Gui.Core.Services;

namespace Iperf3Gui.Core.Tests;

/// <summary>Tests mit echten Ausgaben von iperf3 3.22.1 (Client und Server im LAN, anonymisiert).</summary>
public class JsonStreamParserTests
{
    private static List<IperfEreignis> Parsen(string datei) =>
        TextParserTests.Parsen(new JsonStreamParser(), "3.22.1/" + datei);

    private static List<Messpunkt> Intervalle(List<IperfEreignis> e) =>
        e.OfType<IntervallEreignis>().SelectMany(i => i.Punkte).ToList();

    [Fact]
    public void Tcp_liefert_Version_drei_Intervalle_und_Ende()
    {
        var e = Parsen("tcp.jsonl");

        Assert.Equal("iperf 3.22.1", Assert.IsType<VerbundenEreignis>(e[0]).ServerVersion);
        var punkte = Intervalle(e);
        Assert.Equal(3, punkte.Count);
        Assert.Equal(739_443_581.8, punkte[0].BitsProSekunde, 1);
        Assert.Equal(1.001151, punkte[0].Sekunde, 6);
        Assert.All(punkte, p => { Assert.Equal(Richtung.Senden, p.Richtung); Assert.Equal(0, p.Retransmits); });

        var ende = Assert.Single(Assert.IsType<EndeEreignis>(e[^1]).Zusammenfassung);
        Assert.Equal(768_435_429.8, ende.BitsProSekunde, 1);
        Assert.Equal(0, ende.Retransmits);
    }

    [Fact]
    public void Parallel_nutzt_Summe_aller_Streams()
    {
        var punkte = Intervalle(Parsen("tcp-parallel.jsonl"));
        Assert.Equal(3, punkte.Count);
        Assert.Equal(821_697_351.5, punkte[0].BitsProSekunde, 1);
    }

    [Fact]
    public void Reverse_ist_Empfangen()
    {
        var e = Parsen("tcp-reverse.jsonl");
        Assert.All(Intervalle(e), p => Assert.Equal(Richtung.Empfangen, p.Richtung));
        var ende = Assert.Single(Assert.IsType<EndeEreignis>(e[^1]).Zusammenfassung);
        Assert.Equal(Richtung.Empfangen, ende.Richtung);
        Assert.Equal(816_169_063.9, ende.BitsProSekunde, 1);
    }

    [Fact]
    public void Bidir_liefert_beide_Richtungen_je_Intervall()
    {
        var e = Parsen("tcp-bidir.jsonl");

        var intervalle = e.OfType<IntervallEreignis>().ToList();
        Assert.Equal(3, intervalle.Count);
        Assert.All(intervalle, i => Assert.Equal([Richtung.Senden, Richtung.Empfangen], i.Punkte.Select(p => p.Richtung)));
        Assert.Equal(57, intervalle[2].Punkte[0].Retransmits);

        var ende = Assert.IsType<EndeEreignis>(e[^1]).Zusammenfassung;
        Assert.Equal([Richtung.Senden, Richtung.Empfangen], ende.Select(p => p.Richtung));
        Assert.Equal(57, ende[0].Retransmits);
        Assert.Equal(643_852_059.5, ende[1].BitsProSekunde, 1);
    }

    [Fact]
    public void Udp_Sender_hat_live_keinen_Jitter_aber_in_der_Zusammenfassung()
    {
        var e = Parsen("udp.jsonl");
        Assert.All(Intervalle(e), p => { Assert.Null(p.JitterMs); Assert.Null(p.Retransmits); });

        var ende = Assert.Single(Assert.IsType<EndeEreignis>(e[^1]).Zusammenfassung);
        Assert.Equal(Richtung.Senden, ende.Richtung);
        Assert.Equal(0.1208, ende.JitterMs!.Value, 4);
        Assert.Equal(0, ende.VerlustProzent);
    }

    [Fact]
    public void Udp_Reverse_hat_Jitter_und_Verlust_live()
    {
        var punkte = Intervalle(Parsen("udp-reverse.jsonl"));
        Assert.All(punkte, p =>
        {
            Assert.Equal(Richtung.Empfangen, p.Richtung);
            Assert.NotNull(p.JitterMs);
            Assert.Equal(0, p.VerlustProzent);
        });
        Assert.Equal(1.0551, punkte[0].JitterMs!.Value, 4);
    }

    [Theory]
    [InlineData("fehler-belegt.jsonl", FehlerArt.ServerBelegt)]
    [InlineData("fehler-nicht-erreichbar.jsonl", FehlerArt.NichtErreichbar)]
    public void Fehler_kommen_vor_dem_leeren_Ende(string datei, FehlerArt art)
    {
        var e = Parsen(datei);
        Assert.Equal(art, Assert.IsType<FehlerEreignis>(e[0]).Art);
    }

    [Fact]
    public void Textausgabe_322_wird_auch_gelesen()
    {
        var e = TextParserTests.Parsen(new TextParser(), "3.22.1/tcp.txt");
        Assert.Equal([853e6, 845e6, 873e6], Intervalle(e).Select(p => p.BitsProSekunde));
        Assert.Equal(846e6, Assert.Single(Assert.IsType<EndeEreignis>(e[^1]).Zusammenfassung).BitsProSekunde);
    }

    [Fact]
    public void Parallel_liefert_Werte_je_Stream()
    {
        var punkte = Parsen("tcp-parallel.jsonl").OfType<IntervallEreignis>().SelectMany(i => i.Punkte).ToList();

        Assert.All(punkte, p => Assert.Equal(2, p.StreamBits!.Count));
        Assert.Equal(376261925, punkte[0].StreamBits![0], 0);
        Assert.All(punkte, p => Assert.InRange(p.StreamBits!.Sum() / p.BitsProSekunde, 0.999, 1.001));
    }

    [Fact]
    public void Bidir_mit_einem_Stream_je_Richtung_hat_keine_Streamwerte()
    {
        var punkte = Parsen("tcp-bidir.jsonl").OfType<IntervallEreignis>().SelectMany(i => i.Punkte);
        Assert.All(punkte, p => Assert.Null(p.StreamBits));
    }
}
