using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Iperf3Gui.Core.Models;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;

namespace Iperf3Gui.ViewModels;

/// <summary>
/// ViewModel des Hauptfensters. In M1 nur ein Testdiagramm mit Beispieldaten,
/// um die Kombination Avalonia 12 + LiveCharts2 zu prüfen.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    /// <summary>Start-Check für iperf3 inklusive Overlay.</summary>
    public StartViewModel Start { get; }

    /// <summary>Datenpunkte der Durchsatzkurve (X = Sekunde, Y = Mbit/s).</summary>
    public ObservableCollection<ObservablePoint> Punkte { get; } = [];

    /// <summary>Serien für das CartesianChart.</summary>
    public ISeries[] Serien { get; }

    /// <summary>X-Achse: Zeit in Sekunden.</summary>
    public Axis[] XAchsen { get; } = [new Axis { Name = "Zeit (s)", MinLimit = 0 }];

    /// <summary>Y-Achse: Durchsatz in Mbit/s.</summary>
    public Axis[] YAchsen { get; } = [new Axis { Name = "Mbit/s", MinLimit = 0 }];

    public MainViewModel(StartViewModel start)
    {
        Start = start;

        foreach (var p in BeispielMesspunkte())
            Punkte.Add(new ObservablePoint(p.Sekunde, p.MbitProSekunde));

        Serien =
        [
            new LineSeries<ObservablePoint>
            {
                Name = "Durchsatz",
                Values = Punkte,
                GeometrySize = 0,
                LineSmoothness = 0.3,
                Fill = null,
                // Tooltip zeigt Werte mit Einheit statt nackter Zahlen
                XToolTipLabelFormatter = p => FormatSekunden(p.Coordinate.SecondaryValue),
                YToolTipLabelFormatter = p => FormatMbit(p.Coordinate.PrimaryValue),
            },
        ];
    }

    /// <summary>Formatiert einen Durchsatz für Tooltips, z. B. „905,0 Mbit/s“.</summary>
    internal static string FormatMbit(double mbit) => $"{mbit:N1} Mbit/s";

    /// <summary>Formatiert einen Zeitpunkt für Tooltips, z. B. „3 s“.</summary>
    internal static string FormatSekunden(double sekunden) => $"{sekunden:0.#} s";

    /// <summary>Erzeugt 10 s künstlichen Durchsatz um 900 Mbit/s.</summary>
    private static IEnumerable<Messpunkt> BeispielMesspunkte()
    {
        double[] mbit = [850, 920, 905, 940, 880, 930, 910, 925, 895, 915];
        for (var i = 0; i < mbit.Length; i++)
            yield return new Messpunkt(i + 1, mbit[i] * 1_000_000d);
    }
}
