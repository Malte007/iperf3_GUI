using Iperf3Gui.Core.Models;

namespace Iperf3Gui.Core.Tests;

public class FehlerEreignisTests
{
    [Theory]
    [InlineData("iperf3: error - the server is busy running a test. try again later", FehlerArt.ServerBelegt)]
    [InlineData("iperf3: error - unable to connect to server - server may have stopped running or use a different port, firewall issue, etc.: Connection refused", FehlerArt.NichtErreichbar)]
    [InlineData("iperf3: error - unable to resolve host: Name or service not known", FehlerArt.HostUnbekannt)]
    [InlineData("unable to connect to server - server may have stopped running or use a different port, firewall issue, etc.: Name or service not known", FehlerArt.HostUnbekannt)]
    [InlineData("unable to connect to server - server may have stopped running or use a different port, firewall issue, etc.: Operation now in progress", FehlerArt.Zeitueberschreitung)]
    [InlineData("unable to connect to server: Connection timed out", FehlerArt.Zeitueberschreitung)]
    [InlineData("unable to connect to server: No route to host", FehlerArt.NichtErreichbar)]
    [InlineData("iperf3: error - control socket has closed unexpectedly", FehlerArt.Abbruch)]
    [InlineData("iperf3: error - something new", FehlerArt.Sonstiges)]
    public void Fehlertexte_werden_zugeordnet(string text, FehlerArt art) =>
        Assert.Equal(art, FehlerEreignis.AusText(text).Art);
}
