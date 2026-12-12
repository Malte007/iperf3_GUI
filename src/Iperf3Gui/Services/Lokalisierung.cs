using System.ComponentModel;
using System.Globalization;
using System.Text.Json;

namespace Iperf3Gui.Services;

/// <summary>
/// Texte der Oberfläche in Deutsch und Englisch. XAML bindet über den Indexer
/// (<c>{l:T Schluessel}</c>); bei Sprachwechsel aktualisieren sich alle Bindungen.
/// </summary>
public sealed class Lokalisierung : INotifyPropertyChanged
{
    /// <summary>Unterstützte Sprachen.</summary>
    public static readonly string[] Sprachen = ["de", "en"];

    /// <summary>Gemeinsame Instanz für XAML und ViewModels.</summary>
    public static Lokalisierung Instanz { get; } = new();

    private readonly Dictionary<string, Dictionary<string, string>> _texte = [];
    private Dictionary<string, string> _aktiv;

    private Lokalisierung()
    {
        foreach (var code in Sprachen)
            _texte[code] = Laden(code);
        _aktiv = _texte["de"];
    }

    /// <summary>Aktive Sprache („de“ oder „en“).</summary>
    public string Sprache { get; private set; } = "de";

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Sprache wurde gewechselt (für Texte, die ViewModels selbst zusammensetzen).</summary>
    public event Action? SpracheGeaendert;

    /// <summary>Text zu einem Schlüssel; fehlt er, deutscher Text, sonst der Schlüssel selbst.</summary>
    public string this[string schluessel] =>
        _aktiv.TryGetValue(schluessel, out var t) || _texte["de"].TryGetValue(schluessel, out t) ? t : schluessel;

    /// <summary>Text mit Platzhaltern {0}, {1} … in der aktiven Kultur.</summary>
    public string T(string schluessel, params object?[] werte) =>
        werte.Length == 0 ? this[schluessel] : string.Format(CultureInfo.CurrentCulture, this[schluessel], werte);

    /// <summary>
    /// Setzt die Sprache; <c>null</c> = Systemsprache (Deutsch, wenn das System Deutsch ist, sonst Englisch).
    /// Zahlen- und Datumsformat folgen der Sprache.
    /// </summary>
    public void Setzen(string? code)
    {
        code = code is not null && _texte.ContainsKey(code) ? code : SystemSprache();
        var kultur = CultureInfo.GetCultureInfo(code == "de" ? "de-DE" : "en-US");
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = kultur;
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = kultur;

        if (code == Sprache) return;
        Sprache = code;
        _aktiv = _texte[code];
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Sprache)));
        SpracheGeaendert?.Invoke();
    }

    // Systemsprache beim Programmstart merken, bevor Setzen die Kultur ändert
    private static readonly CultureInfo SystemKultur = CultureInfo.CurrentUICulture;

    private static string SystemSprache() => SpracheFuer(SystemKultur);

    /// <summary>Vorauswahl beim ersten Start: Deutsch bei deutscher Systemsprache, sonst Englisch.</summary>
    public static string SpracheFuer(CultureInfo kultur) => kultur.TwoLetterISOLanguageName == "de" ? "de" : "en";

    /// <summary>Alle Schlüssel einer Sprache (für Tests auf Vollständigkeit).</summary>
    public IReadOnlyCollection<string> Schluessel(string code) => _texte[code].Keys;

    private static Dictionary<string, string> Laden(string code)
    {
        using var strom = typeof(Lokalisierung).Assembly.GetManifestResourceStream($"Iperf3Gui.Sprachen.{code}.json")
            ?? throw new InvalidOperationException($"Sprachdatei {code}.json fehlt.");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(strom) ?? [];
    }
}
