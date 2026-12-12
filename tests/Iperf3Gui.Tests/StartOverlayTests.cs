using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Iperf3Gui.Core.Models;
using Iperf3Gui.ViewModels;

namespace Iperf3Gui.Tests;

public class StartOverlayTests
{
    private static readonly IperfStatus Bereit = new(IperfZustand.Bereit, "/usr/bin/iperf3", new IperfVersion(3, 22, 1));
    private static readonly IperfStatus Veraltet = new(IperfZustand.Veraltet, "/usr/bin/iperf3", new IperfVersion(3, 16, 0));

    [AvaloniaFact]
    public void Bereit_zeigt_kein_Overlay_und_Version_in_Statuszeile()
    {
        var (fenster, services) = TestHilfe.FensterMit(new FakeLocator(Bereit));
        using var _ = services;

        Assert.False(fenster.Overlay.IsVisible);
        Assert.Equal("iperf3 3.22.1 · /usr/bin/iperf3", fenster.StatusText.Text);
    }

    [AvaloniaFact]
    public void NichtGefunden_zeigt_Overlay_mit_Installationshinweis()
    {
        var (fenster, services) = TestHilfe.FensterMit(new FakeLocator(new IperfStatus(IperfZustand.NichtGefunden)));
        using var _ = services;

        Assert.True(fenster.Overlay.IsVisible);
        var vm = (StartViewModel)fenster.Overlay.DataContext!;
        Assert.Equal("iperf3 nicht gefunden", vm.Titel);
        Assert.Contains("apt install iperf3", vm.InstallHinweis);
        Assert.False(vm.KannFortfahren);

        using var frame = fenster.CaptureRenderedFrame()!;
        Screenshot.Speichern(frame, "overlay-nicht-gefunden.png");
    }

    [AvaloniaFact]
    public void PfadUngueltig_hat_eigenen_Titel()
    {
        var (fenster, services) = TestHilfe.FensterMit(new FakeLocator(new IperfStatus(IperfZustand.PfadUngueltig)));
        using var _ = services;

        Assert.True(fenster.Overlay.IsVisible);
        Assert.Equal("Gespeicherter iperf3-Pfad ist ungültig", ((StartViewModel)fenster.Overlay.DataContext!).Titel);
    }

    [AvaloniaFact]
    public void Veraltet_laesst_sich_wegklicken()
    {
        var (fenster, services) = TestHilfe.FensterMit(new FakeLocator(Veraltet));
        using var _ = services;
        var vm = (StartViewModel)fenster.Overlay.DataContext!;

        Assert.True(fenster.Overlay.IsVisible);
        Assert.True(vm.KannFortfahren);
        Assert.Contains("3.17", vm.Text);
        using (var frame = fenster.CaptureRenderedFrame()!)
            Screenshot.Speichern(frame, "overlay-veraltet.png");

        vm.FortfahrenCommand.Execute(null);
        TestHilfe.Rendern();

        Assert.False(fenster.Overlay.IsVisible);
    }

    [AvaloniaFact]
    public void Ausgewaehltes_iperf3_schliesst_Overlay()
    {
        var locator = new FakeLocator(new IperfStatus(IperfZustand.NichtGefunden)) { NachAuswahl = Bereit };
        var (fenster, services) = TestHilfe.FensterMit(locator, auswahl: "/opt/iperf3");
        using var _ = services;
        var vm = (StartViewModel)fenster.Overlay.DataContext!;

        vm.PfadWaehlenCommand.Execute(null);
        TestHilfe.Rendern();

        Assert.False(fenster.Overlay.IsVisible);
    }

    [AvaloniaFact]
    public void Bestaetigung_wird_gespeichert_und_beim_naechsten_Start_beachtet()
    {
        var settings = new FakeSettings();
        var (fenster, services) = TestHilfe.FensterMit(new FakeLocator(Veraltet), settings: settings);
        ((StartViewModel)fenster.Overlay.DataContext!).FortfahrenCommand.Execute(null);
        services.Dispose();

        Assert.Equal("3.16.0", settings.Einstellungen.VeraltetBestaetigtFuerVersion);
        Assert.Equal(1, settings.Gespeichert);

        // Zweiter Start mit denselben Einstellungen: kein Hinweis mehr
        var (fenster2, services2) = TestHilfe.FensterMit(new FakeLocator(Veraltet), settings: settings);
        using var _ = services2;
        Assert.False(fenster2.Overlay.IsVisible);
    }

    [AvaloniaFact]
    public void Andere_alte_Version_zeigt_Hinweis_erneut()
    {
        var settings = new FakeSettings();
        settings.Einstellungen.VeraltetBestaetigtFuerVersion = "3.9.0";
        var (fenster, services) = TestHilfe.FensterMit(new FakeLocator(Veraltet), settings: settings);
        using var _ = services;

        Assert.True(fenster.Overlay.IsVisible);
    }
}
