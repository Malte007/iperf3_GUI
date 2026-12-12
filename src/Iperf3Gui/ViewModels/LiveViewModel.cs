using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Iperf3Gui.Core.Models;
using Iperf3Gui.Core.Services;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace Iperf3Gui.ViewModels;

/// <summary>Startet und stoppt Tests, füllt das Live-Diagramm und die Kennzahlen.</summary>
public partial class LiveViewModel : ViewModelBase
{
    private readonly Func<IIperfTestService> _testService;
    private readonly StartViewModel _start;
    private readonly TestConfigViewModel _config;
    private CancellationTokenSource? _cts;

    // Messwerte je Richtung für Durchschnitt und Summen
    private readonly List<Messpunkt> _senden = [];
    private readonly List<Messpunkt> _empfangen = [];
    private TestConfig _anzeigeConfig = new();
    private IReadOnlyList<TestErgebnis> _vergleich = [];

    /// <summary>Höchstzahl der Läufe, die zusätzlich im Diagramm liegen.</summary>
    public const int MaxVergleiche = 3;

    /// <summary>Linienfarben der Vergleichsläufe (vom Theme gesetzt).</summary>
    public SKColor[] VergleichsFarben { get; private set; } =
        [new(0xF5, 0x9E, 0x0B), new(0xEC, 0x48, 0x99), new(0x8B, 0x5C, 0xF6)];

    /// <summary>Ein Test ist erfolgreich beendet; Ergebnis für Verlauf und Export.</summary>
    public event Action<TestErgebnis>? ErgebnisFertig;

    /// <summary>Gerade angezeigter Lauf (zuletzt beendet oder aus dem Verlauf gewählt).</summary>
    [ObservableProperty] private TestErgebnis? _aktuellesErgebnis;

    public LiveViewModel(Func<IIperfTestService> testService, StartViewModel start, TestConfigViewModel config)
    {
        _testService = testService;
        _start = start;
        _config = config;

        Serien =
        [
            Linie("Senden", SendenPunkte),
            Linie("Empfangen", EmpfangenPunkte),
        ];

        // Start-Knopf erst aktiv, wenn iperf3 da ist und ein Host eingetragen ist
        _start.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(StartViewModel.Status)) StartStopCommand.NotifyCanExecuteChanged(); };
        _config.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(TestConfigViewModel.Host)) StartStopCommand.NotifyCanExecuteChanged(); };
    }

    public ObservableCollection<ObservablePoint> SendenPunkte { get; } = [];
    public ObservableCollection<ObservablePoint> EmpfangenPunkte { get; } = [];
    /// <summary>Index 0/1: aktueller Lauf (Senden/Empfangen), danach Vergleichsläufe.</summary>
    public ObservableCollection<ISeries> Serien { get; }

    public Axis[] XAchsen { get; } = [new Axis { Name = "Zeit (s)", MinLimit = 0, MaxLimit = 10, MinStep = 1 }];
    public Axis[] YAchsen { get; } = [new Axis { Name = "Mbit/s", MinLimit = 0 }];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StartStopText))]
    private bool _laeuft;

    public string StartStopText => Laeuft ? "Stopp" : "Start";

    /// <summary>Kurze Statusmeldung unter dem Diagramm.</summary>
    [ObservableProperty] private string _statusText = "Bereit";

    [ObservableProperty] private bool _istFehler;

    /// <summary>Fortschritt 0–100 % der Testdauer.</summary>
    [ObservableProperty] private double _fortschritt;

    // Kennzahlen
    [ObservableProperty] private string _sendenAktuell = "–";
    [ObservableProperty] private string _sendenSchnitt = "–";
    [ObservableProperty] private string _empfangenAktuell = "–";
    [ObservableProperty] private string _empfangenSchnitt = "–";
    [ObservableProperty] private bool _zeigeSenden = true;
    [ObservableProperty] private bool _zeigeEmpfangen;
    [ObservableProperty] private string? _retransmits;
    [ObservableProperty] private string? _jitter;
    [ObservableProperty] private string? _verlust;

    /// <summary>So oft wird bei „Server belegt“ automatisch neu versucht.</summary>
    public const int MaxNeueVersuche = 3;

    /// <summary>Wartezeit vor einem neuen Versuch in Sekunden (Tests setzen 0).</summary>
    public int WarteSekunden { get; set; } = 5;

    private bool KannStarten() =>
        Laeuft || (_start.Status is { Nutzbar: true } && !string.IsNullOrWhiteSpace(_config.Host));

    /// <summary>Ein Knopf für beides: startet den Test oder stoppt den laufenden.</summary>
    [RelayCommand(CanExecute = nameof(KannStarten), AllowConcurrentExecutions = true)]
    private async Task StartStopAsync()
    {
        if (Laeuft)
        {
            Stoppen();
            return;
        }

        if (_start.Status is not { Nutzbar: true, Pfad: { } pfad, Version: { } version })
            return;

        var config = _config.AlsKonfiguration();
        var fehler = IperfArgumente.Pruefen(config, version);
        if (fehler.Count > 0)
        {
            Melden(fehler[0], fehler: true);
            return;
        }

        _config.Speichern();
        Zuruecksetzen(config);
        AktuellesErgebnis = null;
        var startZeit = DateTimeOffset.Now;
        Laeuft = true;
        _config.Bearbeitbar = false;
        Melden("Verbinde …");
        _cts = new CancellationTokenSource();

        try
        {
            for (var versuch = 1; ; versuch++)
            {
                FehlerEreignis? fehlerEreignis = null;
                await foreach (var e in _testService().StartenAsync(pfad, version, config, _cts.Token))
                {
                    if (e is FehlerEreignis f) fehlerEreignis = f;
                    else Verarbeiten(e, config);

                    if (e is EndeEreignis ende)
                        Abschliessen(new TestErgebnis
                        {
                            Zeitpunkt = startZeit,
                            Konfiguration = config,
                            IperfVersion = version.ToString(),
                            Punkte = [.. _senden, .. _empfangen],
                            Zusammenfassung = ende.Zusammenfassung,
                        });
                }

                // Server belegt: kurz warten und erneut versuchen, sonst Fehler anzeigen
                if (fehlerEreignis is { Art: FehlerArt.ServerBelegt } && versuch <= MaxNeueVersuche
                    && await NeuerVersuchAsync(versuch, _cts.Token))
                    continue;

                if (fehlerEreignis is not null)
                    Verarbeiten(_cts.IsCancellationRequested ? new FehlerEreignis(FehlerArt.Gestoppt, "") : fehlerEreignis, config);
                break;
            }
        }
        finally
        {
            Laeuft = false;
            _config.Bearbeitbar = true;
            _cts.Dispose();
            _cts = null;
        }
    }

    private void Abschliessen(TestErgebnis ergebnis)
    {
        AktuellesErgebnis = ergebnis;
        ErgebnisFertig?.Invoke(ergebnis);
    }

    /// <summary>Zeigt einen gespeicherten Lauf im Diagramm und in den Kacheln.</summary>
    public void Anzeigen(TestErgebnis ergebnis)
    {
        if (Laeuft) return;
        Zuruecksetzen(ergebnis.Konfiguration);
        foreach (var p in ergebnis.Punkte.OrderBy(p => p.Sekunde))
            Hinzufuegen(p);
        KennzahlenAktualisieren();
        ZusammenfassungAnzeigen(ergebnis.Zusammenfassung);
        Fortschritt = 100;
        AktuellesErgebnis = ergebnis;
        Melden($"Lauf vom {ergebnis.Zeitpunkt:dd.MM. HH:mm}");
    }

    /// <summary>Legt bis zu <see cref="MaxVergleiche"/> Läufe gestrichelt über das Diagramm.</summary>
    public void VergleichSetzen(IReadOnlyList<TestErgebnis> laeufe)
    {
        _vergleich = [.. laeufe.Take(MaxVergleiche)];
        while (Serien.Count > 2)
            Serien.RemoveAt(Serien.Count - 1);

        for (var i = 0; i < _vergleich.Count; i++)
        {
            var lauf = _vergleich[i];
            foreach (var richtung in lauf.Punkte.Select(p => p.Richtung).Distinct().Order())
            {
                var werte = lauf.Punkte.Where(p => p.Richtung == richtung).OrderBy(p => p.Sekunde)
                    .Select(p => new ObservablePoint(Math.Round(p.Sekunde), p.MbitProSekunde));
                var linie = Linie($"{lauf.Zeitpunkt:HH:mm} {(richtung == Richtung.Senden ? "↑" : "↓")}", [.. werte]);
                linie.Stroke = new SolidColorPaint(VergleichsFarben[i], 2) { PathEffect = new LiveChartsCore.SkiaSharpView.Painting.Effects.DashEffect([6, 4]) };
                Serien.Add(linie);
            }
        }
        XAchseAnpassen();
    }

    /// <summary>X-Achse so lang wie der längste angezeigte Lauf.</summary>
    private void XAchseAnpassen() =>
        XAchsen[0].MaxLimit = _vergleich.Select(v => v.Konfiguration.DauerSekunden)
            .Append(_anzeigeConfig.DauerSekunden).Max();

    /// <summary>Countdown bis zum neuen Versuch; <c>false</c>, wenn währenddessen gestoppt wurde.</summary>
    private async Task<bool> NeuerVersuchAsync(int versuch, CancellationToken ct)
    {
        try
        {
            for (var s = WarteSekunden; s > 0; s--)
            {
                Melden($"Server belegt · neuer Versuch in {s} s ({versuch}/{MaxNeueVersuche})");
                await Task.Delay(TimeSpan.FromSeconds(1), ct);
            }
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        if (ct.IsCancellationRequested) return false;
        Melden("Verbinde …");
        return true;
    }

    /// <summary>Laufenden Test beenden (auch beim Schließen des Fensters).</summary>
    public void Stoppen() => _cts?.Cancel();

    private void Verarbeiten(IperfEreignis e, TestConfig config)
    {
        switch (e)
        {
            case VerbundenEreignis:
                Melden("Läuft …");
                break;

            case IntervallEreignis i:
                foreach (var p in i.Punkte)
                    Hinzufuegen(p);
                Fortschritt = Math.Min(100, i.Punkte.Max(p => p.Sekunde) / config.DauerSekunden * 100);
                KennzahlenAktualisieren();
                break;

            case EndeEreignis ende:
                Fortschritt = 100;
                ZusammenfassungAnzeigen(ende.Zusammenfassung);
                break;

            case FehlerEreignis f:
                Melden(Fehlertext(f), fehler: f.Art != FehlerArt.Gestoppt);
                break;
        }
    }

    private void Hinzufuegen(Messpunkt p)
    {
        var (liste, punkte) = p.Richtung == Richtung.Senden ? (_senden, SendenPunkte) : (_empfangen, EmpfangenPunkte);
        liste.Add(p);
        // Intervalle sind nominal 1 s, real etwas länger (z. B. 3,0015 s). Auf ganze Sekunden runden,
        // sonst fällt der letzte Punkt aus der festen X-Achse und die Y-Skalierung ignoriert ihn.
        punkte.Add(new ObservablePoint(Math.Round(p.Sekunde), p.MbitProSekunde));
    }

    private void KennzahlenAktualisieren()
    {
        ZeigeSenden = _senden.Count > 0;
        ZeigeEmpfangen = _empfangen.Count > 0;
        if (ZeigeSenden)
        {
            SendenAktuell = Einheiten.Rate(_senden[^1].BitsProSekunde);
            SendenSchnitt = Einheiten.Rate(_senden.Average(p => p.BitsProSekunde));
        }
        if (ZeigeEmpfangen)
        {
            EmpfangenAktuell = Einheiten.Rate(_empfangen[^1].BitsProSekunde);
            EmpfangenSchnitt = Einheiten.Rate(_empfangen.Average(p => p.BitsProSekunde));
        }

        var alle = _senden.Concat(_empfangen).ToList();
        if (alle.Any(p => p.Retransmits is not null))
            Retransmits = alle.Sum(p => p.Retransmits ?? 0).ToString();
        if (alle.LastOrDefault(p => p.JitterMs is not null) is { } j)
            Jitter = Einheiten.Millisekunden(j.JitterMs!.Value);
        if (alle.LastOrDefault(p => p.VerlustProzent is not null) is { } v)
            Verlust = Einheiten.Prozent(v.VerlustProzent!.Value);
    }

    /// <summary>Am Ende zählen die Werte der Gegenseite (tatsächlich angekommen).</summary>
    private void ZusammenfassungAnzeigen(IReadOnlyList<Messpunkt> summe)
    {
        foreach (var p in summe)
        {
            if (p.Richtung == Richtung.Senden) SendenSchnitt = Einheiten.Rate(p.BitsProSekunde);
            else EmpfangenSchnitt = Einheiten.Rate(p.BitsProSekunde);
            if (p.Retransmits is { } r) Retransmits = (summe.Sum(x => x.Retransmits ?? 0)).ToString();
            if (p.JitterMs is { } j) Jitter = Einheiten.Millisekunden(j);
            if (p.VerlustProzent is { } v) Verlust = Einheiten.Prozent(v);
        }

        var teile = summe.Select(p => (p.Richtung == Richtung.Senden ? "↑ " : "↓ ") + Einheiten.Rate(p.BitsProSekunde));
        Melden("Fertig · " + string.Join("  ", teile));
    }

    private static string Fehlertext(FehlerEreignis f) => f.Art switch
    {
        FehlerArt.NichtErreichbar => "Server nicht erreichbar.",
        FehlerArt.HostUnbekannt => "Host unbekannt.",
        FehlerArt.Zeitueberschreitung => "Server antwortet nicht.",
        FehlerArt.ServerBelegt => "Server belegt. Später erneut versuchen.",
        FehlerArt.Abbruch => "Verbindung abgebrochen.",
        FehlerArt.Gestoppt => "Gestoppt.",
        _ => f.Meldung,
    };

    /// <summary>Meldung von außen (z. B. Export) in der Statuszeile anzeigen.</summary>
    public void StatusMelden(string text, bool fehler = false) => Melden(text, fehler);

    private void Melden(string text, bool fehler = false)
    {
        StatusText = text;
        IstFehler = fehler;
    }

    private void Zuruecksetzen(TestConfig config)
    {
        _senden.Clear();
        _empfangen.Clear();
        SendenPunkte.Clear();
        EmpfangenPunkte.Clear();
        _anzeigeConfig = config;
        XAchseAnpassen();
        Fortschritt = 0;
        SendenAktuell = SendenSchnitt = EmpfangenAktuell = EmpfangenSchnitt = "–";
        ZeigeSenden = !config.Reverse;
        ZeigeEmpfangen = config.Reverse || config.Bidirektional;
        Retransmits = config.Protokoll == Protokoll.Tcp ? "–" : null;
        Jitter = Verlust = config.Protokoll == Protokoll.Udp ? "–" : null;
    }

    /// <summary>
    /// Setzt die Diagrammfarben passend zum Theme: Linie in Richtungsfarbe mit Farbverlauf darunter,
    /// Achsen und Raster dezent.
    /// </summary>
    public void FarbenSetzen(SKColor senden, SKColor empfangen, SKColor text, SKColor raster, SKColor[]? vergleich = null)
    {
        if (vergleich is { Length: >= MaxVergleiche })
        {
            VergleichsFarben = vergleich;
            VergleichSetzen(_vergleich); // Vergleichslinien in neuen Farben neu aufbauen
        }

        foreach (var (serie, farbe) in new[] { (Serien[0], senden), (Serien[1], empfangen) })
        {
            var linie = (LineSeries<ObservablePoint>)serie;
            linie.Stroke = new SolidColorPaint(farbe, 3);
            linie.Fill = new LinearGradientPaint([farbe.WithAlpha(90), farbe.WithAlpha(0)], new SKPoint(0.5f, 0), new SKPoint(0.5f, 1));
        }

        foreach (var achse in XAchsen.Concat(YAchsen))
        {
            achse.LabelsPaint = new SolidColorPaint(text);
            achse.NamePaint = new SolidColorPaint(text);
            achse.TextSize = 12;
            achse.NameTextSize = 12;
        }
        YAchsen[0].SeparatorsPaint = new SolidColorPaint(raster, 1);
        XAchsen[0].SeparatorsPaint = null;
    }

    private static LineSeries<ObservablePoint> Linie(string name, IReadOnlyCollection<ObservablePoint> werte) => new()
    {
        Name = name,
        Values = werte,
        GeometrySize = 0,
        LineSmoothness = 0.3,
        Fill = null,
        // Tooltip zeigt Werte mit Einheit statt nackter Zahlen
        XToolTipLabelFormatter = p => MainViewModel.FormatSekunden(p.Coordinate.SecondaryValue),
        YToolTipLabelFormatter = p => MainViewModel.FormatMbit(p.Coordinate.PrimaryValue),
    };
}
