namespace Iperf3Gui.Core.Models;

/// <summary>Dauerhaft gespeicherte Einstellungen der Anwendung.</summary>
public sealed class AppEinstellungen
{
    /// <summary>Vom Nutzer gewählter Pfad zu iperf3; <c>null</c> = automatisch suchen.</summary>
    public string? IperfPfad { get; set; }
}
