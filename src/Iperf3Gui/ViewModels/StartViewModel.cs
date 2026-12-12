using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Iperf3Gui.Core.Models;
using Iperf3Gui.Core.Services;
using Iperf3Gui.Services;

namespace Iperf3Gui.ViewModels;

/// <summary>
/// Start-Check: sucht iperf3 und steuert das Overlay, das bei fehlendem oder
/// veraltetem iperf3 über dem Hauptbildschirm liegt.
/// </summary>
public partial class StartViewModel : ViewModelBase
{
    private readonly IIperfLocator locator;
    private readonly IDateiAuswahl dateiAuswahl;
    private readonly IUmgebung umgebung;
    private readonly ISettingsService settings;

    public StartViewModel(IIperfLocator locator, IDateiAuswahl dateiAuswahl, IUmgebung umgebung, ISettingsService settings)
    {
        this.locator = locator;
        this.dateiAuswahl = dateiAuswahl;
        this.umgebung = umgebung;
        this.settings = settings;

        // Sprachwechsel: zusammengesetzte Texte neu melden
        L.SpracheGeaendert += () =>
        {
            OnPropertyChanged(nameof(Titel));
            OnPropertyChanged(nameof(Text));
            OnPropertyChanged(nameof(StatusZeile));
        };
    }

    private static Lokalisierung L => Lokalisierung.Instanz;

    /// <summary>Letztes Prüfergebnis; <c>null</c>, solange noch geprüft wird.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OverlaySichtbar), nameof(Titel), nameof(Text), nameof(KannFortfahren),
        nameof(ZeigeInstallHinweis), nameof(StatusZeile))]
    private IperfStatus? _status;

    /// <summary>Nutzer hat den Hinweis zur alten Version weggeklickt (für diese Version, dauerhaft gespeichert).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OverlaySichtbar))]
    private bool _hinweisBestaetigt;

    /// <summary>Prüfung läuft gerade.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Titel), nameof(Text))]
    private bool _prueftGerade;

    /// <summary>Overlay zeigen, solange iperf3 fehlt oder der Hinweis offen ist.</summary>
    public bool OverlaySichtbar => Status switch
    {
        null => false,
        { Zustand: IperfZustand.Bereit } => false,
        { Zustand: IperfZustand.Veraltet } => !HinweisBestaetigt,
        _ => true,
    };

    /// <summary>Bei alter Version darf trotzdem weitergearbeitet werden.</summary>
    public bool KannFortfahren => Status?.Zustand == IperfZustand.Veraltet;

    public bool ZeigeInstallHinweis => Status is { Nutzbar: false } or { Zustand: IperfZustand.Veraltet };

    public string Titel => PrueftGerade ? L["StartSuche"] : Status?.Zustand switch
    {
        IperfZustand.Veraltet => L["StartVeraltetTitel"],
        IperfZustand.PfadUngueltig => L["StartPfadTitel"],
        IperfZustand.NichtGefunden => L["StartFehltTitel"],
        _ => "",
    };

    public string Text => PrueftGerade ? "" : Status switch
    {
        { Zustand: IperfZustand.Veraltet, Version: var v } =>
            L.T("StartVeraltetText", v, IperfVersion.Empfohlen),
        { Zustand: IperfZustand.PfadUngueltig } => L["StartPfadText"],
        { Zustand: IperfZustand.NichtGefunden } => L["StartFehltText"],
        _ => "",
    };

    /// <summary>Installationsbefehle für das laufende Betriebssystem.</summary>
    public string InstallHinweis => umgebung.Plattform switch
    {
        Plattform.Windows => "Chocolatey:  choco install iperf3\nScoop:  scoop install iperf3",
        Plattform.MacOS => "Homebrew:  brew install iperf3",
        _ => "Debian/Ubuntu:  sudo apt install iperf3\nFedora:  sudo dnf install iperf3\nArch:  sudo pacman -S iperf3",
    };

    /// <summary>Kurzinfo für die Statuszeile des Hauptfensters.</summary>
    public string StatusZeile => Status is { Nutzbar: true } s ? $"iperf3 {s.Version} · {s.Pfad}" : L["StatusNichtVerfuegbar"];

    /// <summary>Sucht iperf3 (beim Start und über „Erneut prüfen“).</summary>
    [RelayCommand]
    public async Task PruefenAsync()
    {
        PrueftGerade = true;
        try
        {
            Status = await locator.PruefenAsync();
            HinweisBestaetigt = SchonBestaetigt(Status);
        }
        finally
        {
            PrueftGerade = false;
        }
    }

    /// <summary>Lässt den Nutzer das Programm wählen und übernimmt es, wenn es iperf3 ist.</summary>
    [RelayCommand]
    private async Task PfadWaehlenAsync()
    {
        var pfad = await dateiAuswahl.Iperf3WaehlenAsync();
        if (pfad is null)
            return;

        Status = await locator.PfadUebernehmenAsync(pfad);
        HinweisBestaetigt = SchonBestaetigt(Status);
    }

    /// <summary>Hinweis zur alten Version schließen und mit eingeschränkten Funktionen weiterarbeiten.</summary>
    [RelayCommand]
    private void Fortfahren()
    {
        HinweisBestaetigt = true;
        settings.Einstellungen.VeraltetBestaetigtFuerVersion = Status?.Version?.ToString();
        settings.Speichern();
    }

    /// <summary>Wurde der Hinweis für genau diese Version schon einmal bestätigt?</summary>
    private bool SchonBestaetigt(IperfStatus status) =>
        status is { Zustand: IperfZustand.Veraltet, Version: { } v } &&
        settings.Einstellungen.VeraltetBestaetigtFuerVersion == v.ToString();
}
