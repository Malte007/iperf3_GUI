using System.Text.Json;
using Iperf3Gui.Core.Models;

namespace Iperf3Gui.Core.Services;

/// <summary>Lädt und speichert die <see cref="AppEinstellungen"/>.</summary>
public interface ISettingsService
{
    AppEinstellungen Einstellungen { get; }
    void Speichern();
}

/// <summary>Speichert die Einstellungen als JSON im Benutzerprofil.</summary>
public sealed class JsonSettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions JsonOptionen = new() { WriteIndented = true };
    private readonly string _datei;

    /// <summary>Standardort: <c>%APPDATA%/Iperf3Gui/einstellungen.json</c> bzw. <c>~/.config/Iperf3Gui/…</c>.</summary>
    public static string StandardPfad => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Iperf3Gui", "einstellungen.json");

    public JsonSettingsService(string? datei = null)
    {
        _datei = datei ?? StandardPfad;
        Einstellungen = Laden(_datei);
    }

    public AppEinstellungen Einstellungen { get; }

    public void Speichern()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_datei)!);
        // Erst in eine Temp-Datei schreiben, dann ersetzen: kein halbes JSON bei Absturz
        var temp = _datei + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(Einstellungen, JsonOptionen));
        File.Move(temp, _datei, overwrite: true);
    }

    private static AppEinstellungen Laden(string datei)
    {
        try
        {
            return File.Exists(datei)
                ? JsonSerializer.Deserialize<AppEinstellungen>(File.ReadAllText(datei)) ?? new()
                : new();
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            // Beschädigte oder gesperrte Datei: mit Standardwerten starten
            return new();
        }
    }
}
