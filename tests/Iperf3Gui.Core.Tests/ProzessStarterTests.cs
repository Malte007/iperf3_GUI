using Iperf3Gui.Core.Services;

namespace Iperf3Gui.Core.Tests;

public class ProzessStarterTests
{
    [Fact]
    public async Task Liest_Ausgabe_eines_echten_Programms()
    {
        // "dotnet" ist überall vorhanden, wo die Tests laufen
        var ausgabe = await new ProzessStarter().AusfuehrenAsync("dotnet", "--version", TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        Assert.NotNull(ausgabe);
        Assert.Equal(0, ausgabe.ExitCode);
        Assert.Matches(@"^\d+\.\d+", ausgabe.StdOut.Trim());
    }

    [Fact]
    public async Task Fehlendes_Programm_liefert_null() =>
        Assert.Null(await new ProzessStarter().AusfuehrenAsync("/gibt/es/nicht/iperf3", "--version", TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
}
