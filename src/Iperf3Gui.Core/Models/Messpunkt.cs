namespace Iperf3Gui.Core.Models;

/// <summary>
/// Ein Messwert eines iperf3-Intervalls (standardmäßig 1 s).
/// </summary>
/// <param name="Sekunde">Ende des Intervalls in Sekunden seit Teststart.</param>
/// <param name="BitsProSekunde">Gemessener Durchsatz in Bit/s.</param>
public sealed record Messpunkt(double Sekunde, double BitsProSekunde)
{
    /// <summary>Durchsatz in Mbit/s (Dezimal-Präfix wie bei iperf3).</summary>
    public double MbitProSekunde => BitsProSekunde / 1_000_000d;
}
