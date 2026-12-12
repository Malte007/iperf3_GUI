using Iperf3Gui.Core.Models;

namespace Iperf3Gui.Core.Services;

/// <summary>Wandelt iperf3-Ausgabezeilen in Ereignisse um. Ein Parser gilt für genau einen Lauf.</summary>
public interface IIperfParser
{
    /// <summary>Verarbeitet eine stdout-Zeile; liefert ein Ereignis oder <c>null</c>.</summary>
    IperfEreignis? Zeile(string zeile);
}

public static class IperfParser
{
    /// <summary>Passender Parser zur Ausgabeart (<c>--json-stream</c> oder Text).</summary>
    public static IIperfParser Erzeugen(bool jsonStream) => jsonStream ? new JsonStreamParser() : new TextParser();
}
