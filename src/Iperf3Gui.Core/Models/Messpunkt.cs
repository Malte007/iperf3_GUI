namespace Iperf3Gui.Core.Models;

/// <summary>Richtung eines Messwerts aus Sicht des Clients.</summary>
public enum Richtung
{
    /// <summary>Client sendet (Standard).</summary>
    Senden,

    /// <summary>Client empfängt (Reverse oder Rückkanal bei Bidirektional).</summary>
    Empfangen,
}

/// <summary>
/// Ein Messwert eines iperf3-Intervalls (1 s), summiert über alle parallelen Streams.
/// </summary>
/// <param name="Sekunde">Ende des Intervalls in Sekunden seit Teststart.</param>
/// <param name="BitsProSekunde">Gemessener Durchsatz in Bit/s.</param>
public sealed record Messpunkt(double Sekunde, double BitsProSekunde)
{
    /// <summary>Durchsatz in Mbit/s (Dezimal-Präfix wie bei iperf3).</summary>
    public double MbitProSekunde => BitsProSekunde / 1_000_000d;

    public Richtung Richtung { get; init; } = Richtung.Senden;

    /// <summary>TCP: Neuübertragungen im Intervall (nur auf Senderseite bekannt).</summary>
    public int? Retransmits { get; init; }

    /// <summary>UDP: Jitter in Millisekunden (nur auf Empfängerseite bekannt).</summary>
    public double? JitterMs { get; init; }

    /// <summary>UDP: verlorene Pakete in Prozent (nur auf Empfängerseite bekannt).</summary>
    public double? VerlustProzent { get; init; }

    /// <summary>Durchsatz je Stream in Bit/s (Reihenfolge wie bei iperf3); nur bei mehreren Streams gesetzt.</summary>
    public IReadOnlyList<double>? StreamBits { get; init; }
}
