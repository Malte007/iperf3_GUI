using System.Globalization;
using Iperf3Gui.Core.Models;

namespace Iperf3Gui.Core.Services;

/// <summary>Übersetzt eine <see cref="TestConfig"/> in iperf3-Parameter und prüft sie vorher.</summary>
public static class IperfArgumente
{
    /// <summary>So lange versucht iperf3, den Server zu erreichen.</summary>
    public static readonly TimeSpan VerbindungsTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Prüft die Eingaben. Liefert Textschlüssel (mit Werten) statt fertiger Texte, damit die
    /// Oberfläche sie in der eingestellten Sprache anzeigt; leer, wenn alles passt.
    /// </summary>
    public static IReadOnlyList<Pruefhinweis> Pruefen(TestConfig c, IperfVersion version)
    {
        var fehler = new List<Pruefhinweis>();
        if (string.IsNullOrWhiteSpace(c.Host) || c.Host.Any(char.IsWhiteSpace)) fehler.Add(new("PruefenHost"));
        if (c.Port is < 1 or > 65535) fehler.Add(new("PruefenPort"));
        if (c.DauerSekunden is < 1 or > 86_400) fehler.Add(new("PruefenDauer"));
        if (c.Streams is < 1 or > 128) fehler.Add(new("PruefenStreams"));
        if (c.Reverse && c.Bidirektional) fehler.Add(new("PruefenReverseBidir"));
        if (c.Bidirektional && !version.UnterstuetztBidir) fehler.Add(new("PruefenBidirVersion", IperfVersion.BidirAb.ToString()));
        if (c.Protokoll == Protokoll.Udp && c.UdpBitsProSekunde <= 0) fehler.Add(new("PruefenUdpRate"));
        if (c.PaketGroesse is <= 0 or > 1_048_576) fehler.Add(new("PruefenPaketgroesse"));
        return fehler;
    }

    /// <summary>
    /// Baut die Argumentliste (einzeln, ohne Quoting-Probleme). Neuere Versionen liefern
    /// Live-JSON, ältere Text mit sofortigem Flush.
    /// </summary>
    public static IReadOnlyList<string> Erzeugen(TestConfig c, IperfVersion version)
    {
        var inv = CultureInfo.InvariantCulture;
        var args = new List<string>
        {
            "-c", c.Host.Trim(),
            "-p", c.Port.ToString(inv),
            "-t", c.DauerSekunden.ToString(inv),
            "-i", "1",
        };

        if (c.Streams > 1) args.AddRange(["-P", c.Streams.ToString(inv)]);
        if (c.Protokoll == Protokoll.Udp) args.AddRange(["-u", "-b", c.UdpBitsProSekunde.ToString(inv)]);
        if (c.Reverse) args.Add("-R");
        if (c.Bidirektional) args.Add("--bidir");
        if (c.PaketGroesse is { } l) args.AddRange(["-l", l.ToString(inv)]);
        if (version.UnterstuetztConnectTimeout)
            args.AddRange(["--connect-timeout", ((int)VerbindungsTimeout.TotalMilliseconds).ToString(inv)]);

        args.Add(version.UnterstuetztJsonStream ? "--json-stream" : "--forceflush");
        return args;
    }
}

/// <summary>Ergebnis einer Eingabeprüfung: Textschlüssel und optionale Werte für Platzhalter.</summary>
public sealed record Pruefhinweis(string Schluessel, params string[] Werte);
