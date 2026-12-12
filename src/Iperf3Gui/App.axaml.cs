using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Iperf3Gui.Core.Services;
using Iperf3Gui.Services;
using Iperf3Gui.ViewModels;
using Iperf3Gui.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Iperf3Gui;

public partial class App : Application
{
    /// <summary>DI-Container der Anwendung; steht nach dem Start zur Verfügung.</summary>
    public IServiceProvider Services { get; private set; } = null!;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        Services = ConfigureServices();

        // Gespeicherte Sprache und Darstellung vor dem ersten Fenster setzen
        var einstellungen = Services.GetRequiredService<ISettingsService>().Einstellungen;
        Lokalisierung.Instanz.Setzen(einstellungen.Sprache);
        MainViewModel.ThemeAnwenden(einstellungen.Theme);

        // Hauptfenster aus dem Container holen, ViewModel wird injiziert
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = Services.GetRequiredService<MainWindow>();
            // Beim Beenden kein iperf3 zurücklassen, auch bei Abbruch über das System
            desktop.Exit += (_, _) => IperfRunner.AlleBeenden();
        }
        AppDomain.CurrentDomain.ProcessExit += (_, _) => IperfRunner.AlleBeenden();
        AppDomain.CurrentDomain.UnhandledException += (_, _) => IperfRunner.AlleBeenden();

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Registriert Services, ViewModels und Views.</summary>
    /// <param name="anpassen">Optional: Registrierungen ersetzen (z. B. Fakes in Tests).</param>
    internal static ServiceProvider ConfigureServices(Action<IServiceCollection>? anpassen = null)
    {
        var services = new ServiceCollection();

        // Core-Services
        services.AddSingleton<ISettingsService>(_ => new JsonSettingsService());
        services.AddSingleton<IUmgebung, SystemUmgebung>();
        services.AddSingleton<IProzessStarter, ProzessStarter>();
        services.AddSingleton<IIperfLocator, IperfLocator>();
        services.AddSingleton<IVerlaufSpeicher>(_ => new JsonVerlaufSpeicher());
        services.AddTransient<IIperfRunner, IperfRunner>();
        services.AddTransient<IIperfTestService, IperfTestService>(); // eigener Runner je Test

        // UI-Services: Dateiauswahl braucht das aktuelle Hauptfenster
        services.AddSingleton<IDateiAuswahl>(_ => new DateiAuswahl(() =>
            (Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow));

        // ViewModels und Views
        services.AddSingleton<Func<IIperfTestService>>(sp => () => sp.GetRequiredService<IIperfTestService>());
        services.AddSingleton<StartViewModel>();
        services.AddSingleton<TestConfigViewModel>();
        services.AddSingleton<LiveViewModel>();
        services.AddSingleton<VerlaufViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddTransient<MainWindow>();

        anpassen?.Invoke(services);
        return services.BuildServiceProvider();
    }
}
