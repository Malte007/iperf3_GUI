using Avalonia;
using Avalonia.Headless;
using Iperf3Gui;

[assembly: AvaloniaTestApplication(typeof(Iperf3Gui.Tests.TestAppBuilder))]

namespace Iperf3Gui.Tests;

/// <summary>Startet die App headless mit Skia, damit Frames gerendert werden.</summary>
public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
