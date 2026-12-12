using Iperf3Gui.Core.Models;
using Iperf3Gui.Core.Services;

namespace Iperf3Gui.Core.Tests;

/// <summary>
/// Echter Lauf gegen einen iperf3-Server. Nur aktiv, wenn IPERF3_SERVER gesetzt ist
/// (z. B. <c>IPERF3_SERVER=127.0.0.1</c>), weil die CI keinen Server hat.
/// </summary>
public class IperfIntegrationTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task Echter_Lauf_liefert_jede_Sekunde_einen_Messpunkt(int streams)
    {
        var server = Environment.GetEnvironmentVariable("IPERF3_SERVER");
        Assert.SkipWhen(string.IsNullOrEmpty(server), "IPERF3_SERVER nicht gesetzt");

        var umgebung = new SystemUmgebung();
        var status = await new IperfLocator(new JsonSettingsService(Path.GetTempFileName()), new ProzessStarter(), umgebung)
            .PruefenAsync(TestContext.Current.CancellationToken);
        Assert.True(status.Nutzbar, "iperf3 nicht gefunden");

        var ereignisse = new List<IperfEreignis>();
        await foreach (var e in new IperfTestService(new IperfRunner())
            .StartenAsync(status.Pfad!, status.Version!, new TestConfig { Host = server!, DauerSekunden = 3, Streams = streams }, TestContext.Current.CancellationToken))
            ereignisse.Add(e);

        Assert.IsType<VerbundenEreignis>(ereignisse[0]);
        Assert.Equal(3, ereignisse.OfType<IntervallEreignis>().Count());
        Assert.IsType<EndeEreignis>(ereignisse[^1]);
    }
}
