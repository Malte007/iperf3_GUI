using System.Text.Json;
using Iperf3Gui.Core.Models;

namespace Iperf3Gui.Core.Services;

/// <summary>
/// Liest die Ausgabe von <c>--json-stream</c> (ab iperf3 3.17): eine JSON-Zeile je Ereignis,
/// z. B. <c>{"event":"interval","data":{...}}</c>.
/// </summary>
public sealed class JsonStreamParser : IIperfParser
{
    private bool _reverse;

    public IperfEreignis? Zeile(string zeile)
    {
        if (string.IsNullOrWhiteSpace(zeile) || zeile[0] != '{')
            return zeile.Contains("error - ", StringComparison.Ordinal) ? FehlerEreignis.AusText(zeile) : null;

        try
        {
            using var doc = JsonDocument.Parse(zeile);
            var wurzel = doc.RootElement;
            if (!wurzel.TryGetProperty("event", out var ev))
                return null;
            wurzel.TryGetProperty("data", out var data);

            return ev.GetString() switch
            {
                "start" => Start(data),
                "interval" => Intervall(data),
                "end" => Ende(data),
                "error" => FehlerEreignis.AusText(data.ValueKind == JsonValueKind.String ? data.GetString()! : data.ToString()),
                _ => null,
            };
        }
        catch (JsonException)
        {
            // Unvollständige oder fremde Zeile ignorieren
            return null;
        }
    }

    private VerbundenEreignis Start(JsonElement data)
    {
        if (data.TryGetProperty("test_start", out var ts) && ts.TryGetProperty("reverse", out var r))
            _reverse = r.ValueKind == JsonValueKind.Number ? r.GetInt32() != 0 : r.ValueKind == JsonValueKind.True;

        return new VerbundenEreignis(data.TryGetProperty("version", out var v) ? v.GetString() : null);
    }

    private IntervallEreignis? Intervall(JsonElement data)
    {
        var punkte = new List<Messpunkt>();
        if (data.TryGetProperty("sum", out var sum)) punkte.Add(MitStreams(Punkt(sum, "end"), sum, data));
        if (data.TryGetProperty("sum_bidir_reverse", out var rev)) punkte.Add(MitStreams(Punkt(rev, "end"), rev, data));
        return punkte.Count > 0 ? new IntervallEreignis(punkte) : null;
    }

    /// <summary>Hängt die Einzelwerte der Streams an, die zur selben Seite wie die Summe gehören.</summary>
    private static Messpunkt MitStreams(Messpunkt punkt, JsonElement summe, JsonElement data)
    {
        if (!data.TryGetProperty("streams", out var streams) || streams.ValueKind != JsonValueKind.Array)
            return punkt;
        var seite = summe.TryGetProperty("sender", out var s) ? s.ValueKind == JsonValueKind.True : (bool?)null;
        var werte = streams.EnumerateArray()
            .Where(st => seite is null || (st.TryGetProperty("sender", out var x) && (x.ValueKind == JsonValueKind.True) == seite))
            .Select(st => Zahl(st, "bits_per_second") ?? 0)
            .ToList();
        return werte.Count > 1 ? punkt with { StreamBits = werte } : punkt;
    }

    private EndeEreignis Ende(JsonElement data)
    {
        var punkte = new List<Messpunkt>();

        // "sum_received" = tatsächlich angekommen (bei UDP mit Jitter/Verlust), Retransmits aus "sum_sent".
        // Das Feld "sender" ist in der Zusammenfassung uneinheitlich, daher Richtung aus dem Testmodus.
        var haupt = _reverse ? Richtung.Empfangen : Richtung.Senden;
        var gegen = _reverse ? Richtung.Senden : Richtung.Empfangen;
        foreach (var (empfangen, gesendet, richtung) in new[]
                 {
                     ("sum_received", "sum_sent", haupt),
                     ("sum_received_bidir_reverse", "sum_sent_bidir_reverse", gegen),
                 })
        {
            if (!data.TryGetProperty(empfangen, out var e))
                continue;
            var p = Punkt(e, "seconds") with { Richtung = richtung };
            if (data.TryGetProperty(gesendet, out var s) && s.TryGetProperty("retransmits", out var r))
                p = p with { Retransmits = r.GetInt32() };
            punkte.Add(p);
        }

        // Ältere Versionen liefern bei UDP nur "sum"
        if (punkte.Count == 0 && data.TryGetProperty("sum", out var udp))
            punkte.Add(Punkt(udp, "seconds") with { Richtung = haupt });

        return new EndeEreignis(punkte);
    }

    /// <summary>Liest einen Summenblock; Richtung aus "sender" (true = dieser Host sendet).</summary>
    private Messpunkt Punkt(JsonElement s, string zeitFeld)
    {
        var sender = s.TryGetProperty("sender", out var snd) ? snd.ValueKind == JsonValueKind.True : !_reverse;
        return new Messpunkt(Zahl(s, zeitFeld) ?? 0, Zahl(s, "bits_per_second") ?? 0)
        {
            Richtung = sender ? Richtung.Senden : Richtung.Empfangen,
            Retransmits = s.TryGetProperty("retransmits", out var r) ? r.GetInt32() : null,
            JitterMs = Zahl(s, "jitter_ms"),
            VerlustProzent = Zahl(s, "lost_percent"),
        };
    }

    private static double? Zahl(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;
}
