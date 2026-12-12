namespace Iperf3Gui.Core.Models;

/// <summary>Dauerhaft gespeicherte Einstellungen der Anwendung.</summary>
public sealed class AppEinstellungen
{
    /// <summary>Vom Nutzer gewählter Pfad zu iperf3; <c>null</c> = automatisch suchen.</summary>
    public string? IperfPfad { get; set; }

    /// <summary>
    /// iperf3-Version, für die der Hinweis „veraltet“ bestätigt wurde. Bei einer anderen
    /// Version erscheint der Hinweis erneut.
    /// </summary>
    public string? VeraltetBestaetigtFuerVersion { get; set; }

    /// <summary>Zuletzt genutzte Testeinstellungen (Host, Optionen), beim Start wiederhergestellt.</summary>
    public TestConfig? LetzteKonfiguration { get; set; }

    /// <summary>Darstellung: System, Hell oder Dunkel.</summary>
    public ThemeWahl Theme { get; set; } = ThemeWahl.System;

    /// <summary>Sprache der Oberfläche („de“, „en“); <c>null</c> = Systemsprache.</summary>
    public string? Sprache { get; set; }

    /// <summary>Einzellinien je Stream im Diagramm zeigen.</summary>
    public bool StreamsZeigen { get; set; }
}

/// <summary>Wahl der Darstellung.</summary>
public enum ThemeWahl { System, Hell, Dunkel }
