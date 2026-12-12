using System.Globalization;
using System.Text.RegularExpressions;
using Iperf3Gui.Core.Models;

namespace Iperf3Gui.Core.Services;

/// <summary>
/// Liest die menschenlesbare Ausgabe (mit <c>--forceflush</c>) für iperf3-Versionen ohne <c>--json-stream</c>.
/// </summary>
public sealed partial class TextParser : IIperfParser
{
    private int _streams;
    private bool _verbunden;
    private bool _reverse;
    private bool _udp;
    private readonly List<Messpunkt> _ende = [];

    // z. B. "[  5]   0.00-1.00   sec  2.38 GBytes  20.5 Gbits/sec    0    767 KBytes"
    //       "[SUM][RX-C]   1.00-2.00   sec  ..."
    [GeneratedRegex(@"^\[\s*(?<id>\d+|SUM)\](?:\[(?<rolle>TX|RX)-[CS]\])?\s+(?<von>[\d.]+)-\s*(?<bis>[\d.]+)\s+sec\s+[\d.]+\s+\S*Bytes\s+(?<rate>[\d.]+)\s+(?<einheit>[KMGT]?)bits/sec(?<rest>.*)$")]
    private static partial Regex IntervallMuster();

    // UDP-Empfänger: "0.031 ms  0/115 (0%)"
    [GeneratedRegex(@"(?<jitter>[\d.]+)\s+ms\s+\d+/\d+\s+\((?<verlust>[\d.eE+-]+)%\)")]
    private static partial Regex UdpMuster();

    // TCP-Sender: "    4    767 KBytes" (Retr, Cwnd) oder in der Zusammenfassung nur Retr
    [GeneratedRegex(@"^\s+(?<retr>\d+)(?:\s+[\d.]+\s+\S*Bytes)?\s*(?:sender)?\s*$")]
    private static partial Regex RetrMuster();

    public IperfEreignis? Zeile(string zeile)
    {
        if (zeile.Contains("error - ", StringComparison.Ordinal))
            return FehlerEreignis.AusText(zeile);

        if (zeile.StartsWith("Reverse mode", StringComparison.Ordinal))
            _reverse = true;

        // Kopfzeile verrät das Protokoll: bei UDP ist die Zahl hinter der Rate ein Datagramm-Zähler
        if (zeile.StartsWith("[ ID]", StringComparison.Ordinal) && zeile.Contains("Datagrams", StringComparison.Ordinal))
            _udp = true;

        if (zeile.Contains(" connected to ", StringComparison.Ordinal))
        {
            _streams++;
            if (!_verbunden)
            {
                _verbunden = true;
                return new VerbundenEreignis(null);
            }
            return null;
        }

        if (zeile.StartsWith("iperf Done", StringComparison.Ordinal))
            return new EndeEreignis(_ende.ToList());

        var m = IntervallMuster().Match(zeile);
        if (!m.Success)
            return null;

        // Bei mehreren Streams zählt die Summenzeile, sonst die Zeile des einzigen Streams.
        // Bei Bidirektional gibt es je Richtung einen Stream.
        var istSumme = m.Groups["id"].Value == "SUM";
        var bidir = m.Groups["rolle"].Success;
        var streamsJeRichtung = bidir ? Math.Max(1, _streams / 2) : _streams;
        var mehrere = streamsJeRichtung > 1;
        var punkt = Punkt(m, bidir);

        // Zusammenfassung an "sender"/"receiver" erkennen: Die Trennlinie "- - -" steht bei mehreren Streams
        // auch zwischen den Intervallen und taugt daher nicht als Merkmal.
        var rest = m.Groups["rest"].Value;
        if (rest.Contains("sender", StringComparison.Ordinal) || rest.Contains("receiver", StringComparison.Ordinal))
        {
            if (istSumme != mehrere)
                return null;
            // Empfängerzeile zählt (tatsächlich angekommen), Retransmits stehen in der Senderzeile
            if (rest.Contains("receiver", StringComparison.Ordinal))
                _ende.Add(punkt);
            else if (punkt.Retransmits is not null)
                _retransmitsEnde[punkt.Richtung] = punkt.Retransmits.Value;
            AbschlussRetransmits();
            return null;
        }

        if (mehrere && !istSumme)
        {
            // Einzelwert merken, die folgende Summenzeile derselben Richtung nimmt ihn mit
            if (!_streamWerte.TryGetValue(punkt.Richtung, out var liste))
                _streamWerte[punkt.Richtung] = liste = [];
            liste.Add(punkt.BitsProSekunde);
            return null;
        }
        if (istSumme != mehrere)
            return null;

        if (mehrere && _streamWerte.Remove(punkt.Richtung, out var werte) && werte.Count > 1)
            punkt = punkt with { StreamBits = werte };

        return new IntervallEreignis([punkt]);
    }

    private readonly Dictionary<Richtung, int> _retransmitsEnde = [];
    private readonly Dictionary<Richtung, List<double>> _streamWerte = [];

    /// <summary>Überträgt Retransmits der Senderzeilen auf die Empfängerzeilen der Zusammenfassung.</summary>
    private void AbschlussRetransmits()
    {
        for (var i = 0; i < _ende.Count; i++)
            if (_retransmitsEnde.TryGetValue(_ende[i].Richtung, out var r))
                _ende[i] = _ende[i] with { Retransmits = r };
    }

    private Messpunkt Punkt(Match m, bool bidir)
    {
        var inv = CultureInfo.InvariantCulture;
        var faktor = m.Groups["einheit"].Value switch
        {
            "K" => 1e3, "M" => 1e6, "G" => 1e9, "T" => 1e12, _ => 1d,
        };
        var richtung = bidir
            ? (m.Groups["rolle"].Value == "TX" ? Richtung.Senden : Richtung.Empfangen)
            : (_reverse ? Richtung.Empfangen : Richtung.Senden);

        var rest = m.Groups["rest"].Value;
        var udp = UdpMuster().Match(rest);
        var retr = RetrMuster().Match(rest);

        return new Messpunkt(double.Parse(m.Groups["bis"].Value, inv), double.Parse(m.Groups["rate"].Value, inv) * faktor)
        {
            Richtung = richtung,
            JitterMs = udp.Success ? double.Parse(udp.Groups["jitter"].Value, inv) : null,
            VerlustProzent = udp.Success ? double.Parse(udp.Groups["verlust"].Value, inv) : null,
            Retransmits = !_udp && retr.Success ? int.Parse(retr.Groups["retr"].Value, inv) : null,
        };
    }
}
