using System.Globalization;
using Iperf3Gui.Core.Models;

namespace Iperf3Gui.Core.Services;

/// <summary>Übersetzt eine <see cref="TestConfig"/> in iperf3-Parameter und prüft sie vorher.</summary>
public static class IperfArgumente
{
    /// <summary>So lange versucht iperf3, den Server zu erreichen.</summary>
    public static readonly TimeSpan VerbindungsTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Kurze, verständliche Fehlertexte; leer, wenn alles passt.</summary>
    public static IReadOnlyList<string> Pruefen(TestConfig c, IperfVersion version)
    {
        var fehler = new List<string>();
        if (string.IsNullOrWhiteSpace(c.Host) || c.Host.Any(char.IsWhiteSpace)) fehler.Add("Host fehlt oder ist ungültig.");
        if (c.Port is < 1 or > 65535) fehler.Add("Port muss zwischen 1 und 65535 liegen.");
        if (c.DauerSekunden is < 1 or > 86_400) fehler.Add("Dauer muss zwischen 1 s und 24 h liegen.");
        if (c.Streams is < 1 or > 128) fehler.Add("Streams: 1 bis 128.");
        if (c.Reverse && c.Bidirektional) fehler.Add("Reverse und Bidirektional gehen nicht zusammen.");
        if (c.Bidirektional && !version.UnterstuetztBidir) fehler.Add($"Bidirektional braucht iperf3 {IperfVersion.BidirAb}.");
        if (c.Protokoll == Protokoll.Udp && c.UdpBitsProSekunde <= 0) fehler.Add("UDP-Bandbreite muss größer 0 sein.");
        if (c.PaketGroesse is <= 0 or > 1_048_576) fehler.Add("Paketgröße: 1 Byte bis 1 MByte.");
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
