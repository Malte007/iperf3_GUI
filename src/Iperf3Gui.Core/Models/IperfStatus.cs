namespace Iperf3Gui.Core.Models;

/// <summary>Ergebnis der iperf3-Prüfung beim Start.</summary>
public enum IperfZustand
{
    /// <summary>Gefunden, Version passt.</summary>
    Bereit,

    /// <summary>Gefunden, aber älter als empfohlen; einige Funktionen fehlen.</summary>
    Veraltet,

    /// <summary>Weder im gespeicherten Pfad noch im PATH oder in bekannten Ordnern.</summary>
    NichtGefunden,

    /// <summary>Gespeicherter Pfad existiert nicht mehr und auch sonst nichts gefunden.</summary>
    PfadUngueltig,
}

/// <summary>Zustand, gefundener Pfad und Version.</summary>
public sealed record IperfStatus(IperfZustand Zustand, string? Pfad = null, IperfVersion? Version = null)
{
    /// <summary>iperf3 ist nutzbar (auch wenn veraltet).</summary>
    public bool Nutzbar => Zustand is IperfZustand.Bereit or IperfZustand.Veraltet;
}
