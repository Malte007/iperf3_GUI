using CommunityToolkit.Mvvm.ComponentModel;
using Iperf3Gui.Core.Models;
using Iperf3Gui.Core.Services;

namespace Iperf3Gui.ViewModels;

/// <summary>Testoptionen der Oberfläche; liefert daraus eine <see cref="TestConfig"/>.</summary>
public partial class TestConfigViewModel : ViewModelBase
{
    private readonly ISettingsService _settings;

    public TestConfigViewModel(ISettingsService settings)
    {
        _settings = settings;
        Uebernehmen(settings.Einstellungen.LetzteKonfiguration ?? new TestConfig());
    }

    [ObservableProperty] private string _host = "";
    [ObservableProperty] private decimal? _port = 5201;
    [ObservableProperty] private decimal? _dauer = 10;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NurSummeHinweis))]
    private decimal? _streams = 1;

    /// <summary>Mehr Streams als Einzellinien möglich: Hinweis unter dem Feld zeigen.</summary>
    public bool NurSummeHinweis => Streams > LiveViewModel.MaxStreamLinien;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IstUdp))]
    private bool _istTcp = true;

    public bool IstUdp
    {
        get => !IstTcp;
        set => IstTcp = !value;
    }

    /// <summary>Reverse und Bidirektional schließen sich aus: eins setzt das andere zurück.</summary>
    [ObservableProperty] private bool _reverse;
    [ObservableProperty] private bool _bidirektional;

    partial void OnReverseChanged(bool value) { if (value) Bidirektional = false; }
    partial void OnBidirektionalChanged(bool value) { if (value) Reverse = false; }

    /// <summary>UDP-Zielrate in Mbit/s.</summary>
    [ObservableProperty] private decimal? _udpMbit = 100;

    /// <summary>Paketgröße in Byte; leer = iperf3-Standard.</summary>
    [ObservableProperty] private decimal? _paketGroesse;

    /// <summary>Bidirektional nur, wenn das installierte iperf3 es kann.</summary>
    [ObservableProperty] private bool _bidirVerfuegbar = true;

    partial void OnBidirVerfuegbarChanged(bool value) { if (!value) Bidirektional = false; }

    /// <summary>Optionen während eines Tests sperren.</summary>
    [ObservableProperty] private bool _bearbeitbar = true;

    /// <summary>Aktuelle Eingaben als Testkonfiguration.</summary>
    public TestConfig AlsKonfiguration() => new()
    {
        Host = Host.Trim(),
        Port = (int)(Port ?? 5201),
        DauerSekunden = (int)(Dauer ?? 10),
        Streams = (int)(Streams ?? 1),
        Protokoll = IstUdp ? Protokoll.Udp : Protokoll.Tcp,
        Reverse = Reverse,
        Bidirektional = Bidirektional,
        UdpBitsProSekunde = (long)((UdpMbit ?? 100) * 1_000_000m),
        PaketGroesse = PaketGroesse is { } g ? (int)g : null,
    };

    /// <summary>Merkt sich die Eingaben für den nächsten Start.</summary>
    public void Speichern()
    {
        _settings.Einstellungen.LetzteKonfiguration = AlsKonfiguration();
        _settings.Speichern();
    }

    private void Uebernehmen(TestConfig c)
    {
        Host = c.Host;
        Port = c.Port;
        Dauer = c.DauerSekunden;
        Streams = c.Streams;
        IstTcp = c.Protokoll == Protokoll.Tcp;
        Reverse = c.Reverse;
        Bidirektional = c.Bidirektional;
        UdpMbit = c.UdpBitsProSekunde / 1_000_000m;
        PaketGroesse = c.PaketGroesse;
    }
}
