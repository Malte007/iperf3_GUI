using System.Text;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.Input;
using Iperf3Gui.Core.Models;
using Iperf3Gui.Core.Services;
using Iperf3Gui.Services;

namespace Iperf3Gui.ViewModels;

/// <summary>ViewModel des Hauptfensters: setzt Start-Check, Optionen und Live-Anzeige zusammen.</summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly IDateiAuswahl _auswahl;
    private readonly ISettingsService _settings;

    public MainViewModel(StartViewModel start, TestConfigViewModel config, LiveViewModel live,
        VerlaufViewModel verlauf, IDateiAuswahl auswahl, ISettingsService settings)
    {
        _settings = settings;
        Start = start;
        Config = config;
        Live = live;
        Verlauf = verlauf;
        _auswahl = auswahl;

        // Schalter „Streams“ merken
        Live.StreamsZeigen = settings.Einstellungen.StreamsZeigen;

        // Export nur, wenn ein fertiger Lauf angezeigt wird
        Live.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LiveViewModel.StreamsZeigen) && _settings.Einstellungen.StreamsZeigen != Live.StreamsZeigen)
            {
                _settings.Einstellungen.StreamsZeigen = Live.StreamsZeigen;
                _settings.Speichern();
            }
            if (e.PropertyName is nameof(LiveViewModel.AktuellesErgebnis) or nameof(LiveViewModel.Laeuft))
            {
                ExportierenCommand.NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(ExportMoeglich));
            }
        };

        // Bidirektional nur anbieten, wenn das gefundene iperf3 es unterstützt
        Start.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(StartViewModel.Status))
                Config.BidirVerfuegbar = Start.Status?.Version?.UnterstuetztBidir ?? true;
        };
    }

    /// <summary>Start-Check für iperf3 inklusive Overlay.</summary>
    public StartViewModel Start { get; }

    /// <summary>Testoptionen.</summary>
    public TestConfigViewModel Config { get; }

    /// <summary>Laufender Test, Diagramm und Kennzahlen.</summary>
    public LiveViewModel Live { get; }

    /// <summary>Gespeicherte Läufe.</summary>
    public VerlaufViewModel Verlauf { get; }

    // ---- Darstellung und Sprache (Kopfzeile) ----

    /// <summary>Aktuelle Darstellung; Änderung wirkt sofort und wird gespeichert.</summary>
    public ThemeWahl Theme
    {
        get => _settings.Einstellungen.Theme;
        set
        {
            if (value == Theme) return;
            _settings.Einstellungen.Theme = value;
            _settings.Speichern();
            ThemeAnwenden(value);
            OnPropertyChanged();
            OnPropertyChanged(nameof(ThemeSystem));
            OnPropertyChanged(nameof(ThemeHell));
            OnPropertyChanged(nameof(ThemeDunkel));
        }
    }

    /// <summary>Menüeintrag „System/Hell/Dunkel“ angeklickt.</summary>
    [RelayCommand]
    private void ThemeSetzen(ThemeWahl wahl) => Theme = wahl;

    // Für die Radio-Menüeinträge (Anzeige des Häkchens)
    public bool ThemeSystem { get => Theme == ThemeWahl.System; set { if (value) Theme = ThemeWahl.System; } }
    public bool ThemeHell { get => Theme == ThemeWahl.Hell; set { if (value) Theme = ThemeWahl.Hell; } }
    public bool ThemeDunkel { get => Theme == ThemeWahl.Dunkel; set { if (value) Theme = ThemeWahl.Dunkel; } }

    /// <summary>Setzt die Theme-Variante der Anwendung (System folgt dem Betriebssystem).</summary>
    public static void ThemeAnwenden(ThemeWahl wahl)
    {
        if (Application.Current is { } app)
            app.RequestedThemeVariant = wahl switch
            {
                ThemeWahl.Hell => ThemeVariant.Light,
                ThemeWahl.Dunkel => ThemeVariant.Dark,
                _ => ThemeVariant.Default,
            };
    }

    /// <summary>Deutsch aktiv (Segment DE/EN); Änderung wirkt sofort und wird gespeichert.</summary>
    public bool IstDeutsch
    {
        get => Lokalisierung.Instanz.Sprache == "de";
        set => SpracheSetzen(value ? "de" : "en");
    }

    public bool IstEnglisch
    {
        get => !IstDeutsch;
        set => SpracheSetzen(value ? "en" : "de");
    }

    private void SpracheSetzen(string code)
    {
        if (Lokalisierung.Instanz.Sprache == code) return;
        _settings.Einstellungen.Sprache = code;
        _settings.Speichern();
        Lokalisierung.Instanz.Setzen(code);
        OnPropertyChanged(nameof(IstDeutsch));
        OnPropertyChanged(nameof(IstEnglisch));
    }

    /// <summary>Vom Fenster gesetzt: speichert die Diagramm-Karte als PNG unter dem Pfad.</summary>
    public Action<string>? DiagrammAlsPng { get; set; }

    /// <summary>Für den Export-Knopf: es gibt einen fertigen Lauf und kein Test läuft.</summary>
    public bool ExportMoeglich => KannExportieren();

    private bool KannExportieren() => Live.AktuellesErgebnis is not null && !Live.Laeuft;

    /// <summary>Exportiert den angezeigten Lauf; Parameter „csv“, „json“ oder „png“.</summary>
    [RelayCommand(CanExecute = nameof(KannExportieren))]
    private async Task ExportierenAsync(string format)
    {
        if (Live.AktuellesErgebnis is not { } ergebnis)
            return;
        var pfad = await _auswahl.SpeichernUnterAsync(Export.Dateiname(ergebnis), format);
        if (pfad is null)
            return;

        try
        {
            switch (format)
            {
                // UTF-8 mit BOM, damit Excel Umlaute und „↑“ richtig erkennt
                case "csv": await File.WriteAllTextAsync(pfad, Export.AlsCsv(ergebnis), new UTF8Encoding(true)); break;
                case "json": await File.WriteAllTextAsync(pfad, Export.AlsJson(ergebnis)); break;
                case "png": DiagrammAlsPng?.Invoke(pfad); break;
            }
            var name = Path.GetFileName(pfad);
            Live.StatusMelden(() => Lokalisierung.Instanz.T("StatusExportiert", name));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Live.StatusMelden(() => Lokalisierung.Instanz["StatusExportFehler"], fehler: true);
        }
    }

    /// <summary>Formatiert einen Durchsatz für Tooltips, z. B. „905,0 Mbit/s“.</summary>
    internal static string FormatMbit(double mbit) => $"{mbit:N1} Mbit/s";

    /// <summary>Formatiert einen Zeitpunkt für Tooltips, z. B. „3 s“.</summary>
    internal static string FormatSekunden(double sekunden) => $"{sekunden:0.#} s";
}
