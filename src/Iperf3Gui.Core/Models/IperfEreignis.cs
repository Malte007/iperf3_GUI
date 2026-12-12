namespace Iperf3Gui.Core.Models;

/// <summary>Art eines Fehlers, damit die Oberfläche passend reagieren kann.</summary>
public enum FehlerArt
{
    /// <summary>Server nicht erreichbar (Verbindung abgelehnt, kein Weg zum Host).</summary>
    NichtErreichbar,

    /// <summary>Hostname lässt sich nicht auflösen.</summary>
    HostUnbekannt,

    /// <summary>Keine Antwort in der erwarteten Zeit (Verbindungsaufbau oder stille Verbindung).</summary>
    Zeitueberschreitung,

    /// <summary>Server bedient gerade einen anderen Test; erneuter Versuch sinnvoll.</summary>
    ServerBelegt,

    /// <summary>Verbindung brach während des Tests ab.</summary>
    Abbruch,

    /// <summary>iperf3 hat sich ohne Ergebnis und ohne Fehlermeldung beendet; Exit-Code in der Meldung.</summary>
    UnerwartetBeendet,

    /// <summary>Vom Nutzer gestoppt.</summary>
    Gestoppt,

    /// <summary>Sonstiger Fehler; Originaltext steht in der Meldung.</summary>
    Sonstiges,
}

/// <summary>Ein Ereignis aus der laufenden iperf3-Ausgabe.</summary>
public abstract record IperfEreignis;

/// <summary>Verbindung zum Server steht.</summary>
public sealed record VerbundenEreignis(string? ServerVersion) : IperfEreignis;

/// <summary>Neue Messwerte eines Intervalls (bei Bidirektional zwei Punkte).</summary>
public sealed record IntervallEreignis(IReadOnlyList<Messpunkt> Punkte) : IperfEreignis;

/// <summary>Zusammenfassung am Testende, je Richtung aus Sicht des Empfängers.</summary>
public sealed record EndeEreignis(IReadOnlyList<Messpunkt> Zusammenfassung) : IperfEreignis;

/// <summary>Test ist mit Fehler beendet.</summary>
public sealed record FehlerEreignis(FehlerArt Art, string Meldung) : IperfEreignis
{
    /// <summary>Ordnet einen iperf3-Fehlertext einer <see cref="FehlerArt"/> zu.</summary>
    public static FehlerEreignis AusText(string text)
    {
        var t = text.Trim();
        // Präfix "iperf3: error - " entfernen, der Rest ist die eigentliche Meldung
        var i = t.IndexOf("error - ", StringComparison.OrdinalIgnoreCase);
        if (i >= 0) t = t[(i + 8)..].Trim();

        var klein = t.ToLowerInvariant();
        bool Hat(params string[] teile) => teile.Any(klein.Contains);

        // Reihenfolge wichtig: "unable to connect … Operation now in progress" ist ein Timeout
        var art =
            Hat("server is busy") ? FehlerArt.ServerBelegt :
            Hat("unable to resolve", "name or service not known", "nodename nor servname",
                "no address associated", "no such host", "temporary failure in name resolution") ? FehlerArt.HostUnbekannt :
            Hat("operation now in progress", "timed out", "timeout") ? FehlerArt.Zeitueberschreitung :
            Hat("unable to connect", "no route to host", "network is unreachable", "connection refused") ? FehlerArt.NichtErreichbar :
            Hat("control socket has closed", "connection reset", "broken pipe") ? FehlerArt.Abbruch :
            FehlerArt.Sonstiges;
        return new FehlerEreignis(art, t);
    }
}
