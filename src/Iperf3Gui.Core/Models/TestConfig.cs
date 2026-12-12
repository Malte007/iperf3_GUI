namespace Iperf3Gui.Core.Models;

public enum Protokoll { Tcp, Udp }

/// <summary>Einstellungen eines iperf3-Tests, so wie sie die Oberfläche liefert.</summary>
public sealed record TestConfig
{
    public string Host { get; init; } = "";
    public int Port { get; init; } = 5201;
    public int DauerSekunden { get; init; } = 10;
    public int Streams { get; init; } = 1;
    public Protokoll Protokoll { get; init; } = Protokoll.Tcp;

    /// <summary>Server sendet, Client empfängt (<c>-R</c>).</summary>
    public bool Reverse { get; init; }

    /// <summary>Beide Richtungen gleichzeitig (<c>--bidir</c>).</summary>
    public bool Bidirektional { get; init; }

    /// <summary>UDP-Zielrate in Bit/s. iperf3 nimmt ohne Angabe nur 1 Mbit/s, daher vorbelegt.</summary>
    public long UdpBitsProSekunde { get; init; } = 100_000_000;

    /// <summary>Puffer- bzw. Paketgröße in Byte (<c>-l</c>); <c>null</c> = iperf3-Standard.</summary>
    public int? PaketGroesse { get; init; }
}
