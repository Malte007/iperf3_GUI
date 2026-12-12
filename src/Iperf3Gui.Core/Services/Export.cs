using System.Globalization;
using System.Text;
using System.Text.Json;
using Iperf3Gui.Core.Models;

namespace Iperf3Gui.Core.Services;

/// <summary>Exportiert einen Testlauf als CSV oder JSON.</summary>
public static class Export
{
    /// <summary>
    /// CSV mit einer Zeile je Messpunkt. Trennzeichen und Dezimalzeichen folgen der Kultur
    /// (deutsch: „;“ und „,“), damit Excel/LibreOffice die Spalten direkt erkennt.
    /// </summary>
    public static string AlsCsv(TestErgebnis e, CultureInfo? kultur = null)
    {
        kultur ??= CultureInfo.CurrentCulture;
        var t = kultur.TextInfo.ListSeparator;
        string Zahl(double? w, string format) => w?.ToString(format, kultur) ?? "";

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(t, "Sekunde", "Richtung", "Mbit/s", "Retransmits", "Jitter (ms)", "Verlust (%)"));
        foreach (var p in e.Punkte.OrderBy(p => p.Sekunde).ThenBy(p => p.Richtung))
        {
            sb.AppendLine(string.Join(t,
                Zahl(p.Sekunde, "0.###"),
                p.Richtung,
                Zahl(p.MbitProSekunde, "0.##"),
                p.Retransmits?.ToString(kultur) ?? "",
                Zahl(p.JitterMs, "0.###"),
                Zahl(p.VerlustProzent, "0.##")));
        }
        return sb.ToString();
    }

    /// <summary>Kompletter Lauf als eingerücktes JSON (gleiches Format wie im Verlauf).</summary>
    public static string AlsJson(TestErgebnis e) => JsonSerializer.Serialize(e, JsonVerlaufSpeicher.JsonOptionen);

    /// <summary>Dateiname ohne Endung, z. B. „iperf3_2026-12-12_1320_192.0.2.1“.</summary>
    public static string Dateiname(TestErgebnis e)
    {
        var host = string.Concat(e.Konfiguration.Host.Select(c => Path.GetInvalidFileNameChars().Contains(c) || c == ':' ? '_' : c));
        return $"iperf3_{e.Zeitpunkt:yyyy-MM-dd_HHmm}_{host}";
    }
}
