using Iperf3Gui.Core.Models;

namespace Iperf3Gui.ViewModels;

/// <summary>ViewModel des Hauptfensters: setzt Start-Check, Optionen und Live-Anzeige zusammen.</summary>
public partial class MainViewModel : ViewModelBase
{
    public MainViewModel(StartViewModel start, TestConfigViewModel config, LiveViewModel live)
    {
        Start = start;
        Config = config;
        Live = live;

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

    /// <summary>Formatiert einen Durchsatz für Tooltips, z. B. „905,0 Mbit/s“.</summary>
    internal static string FormatMbit(double mbit) => $"{mbit:N1} Mbit/s";

    /// <summary>Formatiert einen Zeitpunkt für Tooltips, z. B. „3 s“.</summary>
    internal static string FormatSekunden(double sekunden) => $"{sekunden:0.#} s";
}
