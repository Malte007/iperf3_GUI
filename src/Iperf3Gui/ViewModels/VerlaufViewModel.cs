using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Iperf3Gui.Core.Models;
using Iperf3Gui.Core.Services;
using Iperf3Gui.Services;

namespace Iperf3Gui.ViewModels;

/// <summary>Ein Lauf in der Verlaufsliste.</summary>
public partial class VerlaufEintrag(TestErgebnis ergebnis, Action geaendert) : ObservableObject
{
    public TestErgebnis Ergebnis { get; } = ergebnis;

    /// <summary>Erste Zeile, z. B. „12.12. 13:20 · 192.0.2.1“.</summary>
    public string Titel => $"{Ergebnis.Zeitpunkt.ToString(Lokalisierung.Instanz["DatumKurz"], System.Globalization.CultureInfo.InvariantCulture)} · {Ergebnis.Konfiguration.Host}";

    /// <summary>Nach Sprachwechsel: Datum und Zahlen neu formatieren.</summary>
    public void TexteAuffrischen()
    {
        OnPropertyChanged(nameof(Titel));
        OnPropertyChanged(nameof(Info));
    }

    /// <summary>Zweite Zeile, z. B. „TCP · Bidir · ↑ 238 Mbit/s ↓ 644 Mbit/s“.</summary>
    public string Info
    {
        get
        {
            var teile = new List<string> { Ergebnis.Kurzinfo };
            if (Ergebnis.Schnitt(Richtung.Senden) is { } s) teile.Add("↑ " + Einheiten.Rate(s));
            if (Ergebnis.Schnitt(Richtung.Empfangen) is { } e) teile.Add("↓ " + Einheiten.Rate(e));
            return string.Join(" · ", teile);
        }
    }

    /// <summary>Lauf liegt als Vergleich im Diagramm.</summary>
    [ObservableProperty] private bool _imVergleich;

    /// <summary>
    /// Häkchen nur möglich, solange weniger als drei Vergleiche aktiv sind und der Lauf nicht
    /// gerade selbst angezeigt wird (sonst läge er doppelt im Diagramm).
    /// </summary>
    [ObservableProperty] private bool _kannVergleichen = true;

    /// <summary>Lauf wird gerade angezeigt: Häkchen ausblenden.</summary>
    [ObservableProperty] private bool _istAngezeigt;

    /// <summary>Linienfarbe im Diagramm, solange der Lauf verglichen wird.</summary>
    [ObservableProperty] private IBrush? _markierung;

    partial void OnImVergleichChanged(bool value) => geaendert();
}

/// <summary>Liste gespeicherter Läufe: anzeigen, vergleichen, löschen.</summary>
public partial class VerlaufViewModel : ViewModelBase
{
    private readonly IVerlaufSpeicher _speicher;
    private readonly LiveViewModel _live;
    private bool _intern;

    public VerlaufViewModel(IVerlaufSpeicher speicher, LiveViewModel live)
    {
        _speicher = speicher;
        _live = live;
        foreach (var lauf in speicher.Laeufe)
            Eintraege.Add(Neu(lauf));

        Lokalisierung.Instanz.SpracheGeaendert += () =>
        {
            foreach (var e in Eintraege) e.TexteAuffrischen();
        };

        // Angezeigter Lauf darf nicht zugleich Vergleich sein
        _live.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LiveViewModel.AktuellesErgebnis))
                AngezeigtenSperren();
        };

        // Neuer Lauf: speichern, oben einfügen und als angezeigt markieren
        _live.ErgebnisFertig += ergebnis =>
        {
            _speicher.Hinzufuegen(ergebnis);
            var eintrag = Neu(ergebnis);
            Eintraege.Insert(0, eintrag);
            while (Eintraege.Count > JsonVerlaufSpeicher.MaxLaeufe)
                Eintraege.RemoveAt(Eintraege.Count - 1);
            _intern = true;
            Ausgewaehlt = eintrag;
            _intern = false;
            VergleichAktualisieren(); // neuer Eintrag wird angezeigt: Häkchen sperren
            OnPropertyChanged(nameof(IstLeer));
        };
    }

    public ObservableCollection<VerlaufEintrag> Eintraege { get; } = [];

    public bool IstLeer => Eintraege.Count == 0;

    /// <summary>Gewählter Lauf wird im Diagramm angezeigt (nicht während eines Tests).</summary>
    [ObservableProperty] private VerlaufEintrag? _ausgewaehlt;

    partial void OnAusgewaehltChanged(VerlaufEintrag? value)
    {
        if (!_intern && value is not null)
            _live.Anzeigen(value.Ergebnis);
    }

    [RelayCommand]
    private void Loeschen(VerlaufEintrag eintrag)
    {
        _speicher.Entfernen(eintrag.Ergebnis.Id);
        Eintraege.Remove(eintrag);
        if (eintrag.ImVergleich) VergleichAktualisieren();
        OnPropertyChanged(nameof(IstLeer));
    }

    /// <summary>Löscht alle Läufe (nach Rückfrage in der Oberfläche).</summary>
    [RelayCommand]
    private void AlleLoeschen()
    {
        _speicher.AlleEntfernen();
        Eintraege.Clear();
        _live.VergleichSetzen([]);
        OnPropertyChanged(nameof(IstLeer));
    }

    private VerlaufEintrag Neu(TestErgebnis e) => new(e, VergleichAktualisieren);

    /// <summary>Entfernt den angezeigten Lauf aus dem Vergleich und sperrt sein Häkchen.</summary>
    private void AngezeigtenSperren()
    {
        var angezeigt = Eintraege.FirstOrDefault(e => ReferenceEquals(e.Ergebnis, _live.AktuellesErgebnis));
        if (angezeigt is { ImVergleich: true })
            angezeigt.ImVergleich = false; // löst VergleichAktualisieren aus
        else
            VergleichAktualisieren();
    }

    /// <summary>Häkchen geändert: Vergleich im Diagramm neu setzen und Farben zuordnen.</summary>
    private void VergleichAktualisieren()
    {
        var aktiv = Eintraege.Where(e => e.ImVergleich).ToList();
        _live.VergleichSetzen([.. aktiv.Select(e => e.Ergebnis)]);
        for (var i = 0; i < Eintraege.Count; i++)
        {
            var e = Eintraege[i];
            var index = aktiv.IndexOf(e);
            var angezeigt = ReferenceEquals(e.Ergebnis, _live.AktuellesErgebnis);
            e.IstAngezeigt = angezeigt;
            e.KannVergleichen = !angezeigt && (e.ImVergleich || aktiv.Count < LiveViewModel.MaxVergleiche);
            e.Markierung = index >= 0 && index < LiveViewModel.MaxVergleiche
                ? new SolidColorBrush(Color.FromUInt32((uint)_live.VergleichsFarben[index]))
                : null;
        }
    }

    /// <summary>Nach einem Theme-Wechsel die Markierungsfarben auffrischen.</summary>
    public void FarbenAuffrischen() => VergleichAktualisieren();
}
