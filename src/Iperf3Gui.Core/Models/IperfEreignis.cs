namespace Iperf3Gui.Core.Models;

/// <summary>Art eines Fehlers, damit die Oberfläche passend reagieren kann.</summary>
public enum FehlerArt
{
    /// <summary>Server nicht erreichbar (Verbindung abgelehnt, Zeitüberschreitung, Host unbekannt).</summary>
    NichtErreichbar,

    /// <summary>Server bedient gerade einen anderen Test; erneuter Versuch sinnvoll.</summary>
    ServerBelegt,

    /// <summary>Verbindung brach während des Tests ab.</summary>
    Abbruch,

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
        var art =
            klein.Contains("server is busy") ? FehlerArt.ServerBelegt :
            klein.Contains("unable to connect") || klein.Contains("unable to resolve") ||
            klein.Contains("no route to host") || klein.Contains("name or service not known") ? FehlerArt.NichtErreichbar :
            klein.Contains("control socket has closed") || klein.Contains("connection reset") ||
            klein.Contains("broken pipe") ? FehlerArt.Abbruch :
            FehlerArt.Sonstiges;
        return new FehlerEreignis(art, t);
    }
}
