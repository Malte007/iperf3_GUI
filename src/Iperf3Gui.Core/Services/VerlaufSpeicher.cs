using System.Text.Json;
using System.Text.Json.Serialization;
using Iperf3Gui.Core.Models;

namespace Iperf3Gui.Core.Services;

/// <summary>Speichert abgeschlossene Testläufe, damit sie einen Neustart überstehen.</summary>
public interface IVerlaufSpeicher
{
    /// <summary>Alle Läufe, neuester zuerst.</summary>
    IReadOnlyList<TestErgebnis> Laeufe { get; }

    void Hinzufuegen(TestErgebnis ergebnis);
    void Entfernen(Guid id);

    /// <summary>Löscht den kompletten Verlauf.</summary>
    void AlleEntfernen();
}

/// <summary>Verlauf als eine JSON-Datei im Benutzerprofil, begrenzt auf die neuesten Läufe.</summary>
public sealed class JsonVerlaufSpeicher : IVerlaufSpeicher
{
    /// <summary>Höchstzahl gespeicherter Läufe; ältere fallen heraus.</summary>
    public const int MaxLaeufe = 50;

    /// <summary>JSON-Format für Verlauf und Export (Enums als Text).</summary>
    public static readonly JsonSerializerOptions JsonOptionen = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly string _datei;
    private readonly List<TestErgebnis> _laeufe;

    /// <summary>Standardort neben den Einstellungen: <c>…/Iperf3Gui/verlauf.json</c>.</summary>
    public static string StandardPfad => Path.Combine(Path.GetDirectoryName(JsonSettingsService.StandardPfad)!, "verlauf.json");

    public JsonVerlaufSpeicher(string? datei = null)
    {
        _datei = datei ?? StandardPfad;
        _laeufe = Laden(_datei);
    }

    public IReadOnlyList<TestErgebnis> Laeufe => _laeufe;

    public void Hinzufuegen(TestErgebnis ergebnis)
    {
        _laeufe.Insert(0, ergebnis);
        if (_laeufe.Count > MaxLaeufe)
            _laeufe.RemoveRange(MaxLaeufe, _laeufe.Count - MaxLaeufe);
        Speichern();
    }

    public void Entfernen(Guid id)
    {
        if (_laeufe.RemoveAll(l => l.Id == id) > 0)
            Speichern();
    }

    public void AlleEntfernen()
    {
        _laeufe.Clear();
        Speichern();
    }

    private void Speichern()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_datei)!);
        // Erst Temp-Datei, dann ersetzen: kein halbes JSON bei Absturz
        var temp = _datei + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(_laeufe, JsonOptionen));
        File.Move(temp, _datei, overwrite: true);
    }

    private static List<TestErgebnis> Laden(string datei)
    {
        try
        {
            return File.Exists(datei)
                ? JsonSerializer.Deserialize<List<TestErgebnis>>(File.ReadAllText(datei), JsonOptionen) ?? []
                : [];
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            // Beschädigte Datei: mit leerem Verlauf starten statt abzustürzen
            return [];
        }
    }
}
