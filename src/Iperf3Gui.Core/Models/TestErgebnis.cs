namespace Iperf3Gui.Core.Models;

/// <summary>Ein abgeschlossener Testlauf, wie er im Verlauf gespeichert und exportiert wird.</summary>
public sealed record TestErgebnis
{
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>Startzeitpunkt des Tests (lokale Zeit mit Offset).</summary>
    public DateTimeOffset Zeitpunkt { get; init; }

    /// <summary>Eingestellte Testoptionen.</summary>
    public TestConfig Konfiguration { get; init; } = new();

    /// <summary>Genutzte iperf3-Version in Kurzform, z. B. „3.22.1“.</summary>
    public string? IperfVersion { get; init; }

    /// <summary>Messwerte je Intervall und Richtung.</summary>
    public IReadOnlyList<Messpunkt> Punkte { get; init; } = [];

    /// <summary>Zusammenfassung am Testende je Richtung.</summary>
    public IReadOnlyList<Messpunkt> Zusammenfassung { get; init; } = [];

    /// <summary>Durchschnitt einer Richtung laut Zusammenfassung; <c>null</c>, wenn nicht gemessen.</summary>
    public double? Schnitt(Richtung r) =>
        Zusammenfassung.FirstOrDefault(p => p.Richtung == r)?.BitsProSekunde;

    /// <summary>Kurzbeschreibung der Optionen, z. B. „TCP · Bidir“ oder „UDP · Reverse“.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Kurzinfo
    {
        get
        {
            var teile = new List<string> { Konfiguration.Protokoll == Protokoll.Udp ? "UDP" : "TCP" };
            if (Konfiguration.Reverse) teile.Add("Reverse");
            if (Konfiguration.Bidirektional) teile.Add("Bidir");
            if (Konfiguration.Streams > 1) teile.Add($"{Konfiguration.Streams} Streams");
            return string.Join(" · ", teile);
        }
    }
}
