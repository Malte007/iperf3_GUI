using System.Runtime.CompilerServices;
using Iperf3Gui.Core.Models;
using Iperf3Gui.Core.Services;

namespace Iperf3Gui.Core.Tests;

public class IperfTestServiceTests
{
    /// <summary>Spielt eine Testdatei als Prozessausgabe ab.</summary>
    private sealed class DateiRunner(string datei, string[]? stderr = null, int exitCode = 0) : IIperfRunner
    {
        public IReadOnlyList<string>? Argumente { get; private set; }
        public int? LetzterExitCode { get; private set; }

        public async IAsyncEnumerable<AusgabeZeile> AusfuehrenAsync(string programm, IReadOnlyList<string> argumente, [EnumeratorCancellation] CancellationToken ct = default)
        {
            Argumente = argumente;
            foreach (var z in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Testdaten", datei)))
            {
                ct.ThrowIfCancellationRequested();
                await Task.Yield();
                yield return new AusgabeZeile(z, false);
            }
            foreach (var z in stderr ?? [])
                yield return new AusgabeZeile(z, true);
            LetzterExitCode = exitCode;
        }
    }

    private static async Task<List<IperfEreignis>> Sammeln(IIperfRunner runner, IperfVersion v, TestConfig c, CancellationToken ct)
    {
        var liste = new List<IperfEreignis>();
        await foreach (var e in new IperfTestService(runner).StartenAsync("/usr/local/bin/iperf3", v, c, ct))
            liste.Add(e);
        return liste;
    }

    [Fact]
    public async Task Kompletter_Lauf_mit_json_stream()
    {
        var runner = new DateiRunner("3.22.1/tcp.jsonl");
        var e = await Sammeln(runner, new IperfVersion(3, 22, 1), new TestConfig { Host = "h", DauerSekunden = 3 }, TestContext.Current.CancellationToken);

        Assert.Contains("--json-stream", runner.Argumente!);
        Assert.IsType<VerbundenEreignis>(e[0]);
        Assert.Equal(3, e.OfType<IntervallEreignis>().Count());
        Assert.IsType<EndeEreignis>(e[^1]);
    }

    [Fact]
    public async Task Fehler_wird_letztes_Ereignis()
    {
        var e = await Sammeln(new DateiRunner("3.22.1/fehler-belegt.jsonl"), new IperfVersion(3, 22, 1), new TestConfig { Host = "h" }, TestContext.Current.CancellationToken);
        Assert.Equal(FehlerArt.ServerBelegt, Assert.IsType<FehlerEreignis>(Assert.Single(e)).Art);
    }

    [Fact]
    public async Task Textmodus_Fehler_auf_stderr()
    {
        var e = await Sammeln(new StderrRunner("iperf3: error - unable to connect to server: Connection refused"),
            new IperfVersion(3, 16, 0), new TestConfig { Host = "h" }, TestContext.Current.CancellationToken);
        Assert.Equal(FehlerArt.NichtErreichbar, Assert.IsType<FehlerEreignis>(Assert.Single(e)).Art);
    }

    [Fact]
    public async Task Ungueltige_Konfiguration_startet_keinen_Prozess()
    {
        var runner = new DateiRunner("3.22.1/tcp.jsonl");
        var e = await Sammeln(runner, new IperfVersion(3, 22, 1), new TestConfig { Host = "" }, TestContext.Current.CancellationToken);
        Assert.Null(runner.Argumente);
        Assert.IsType<FehlerEreignis>(Assert.Single(e));
    }

    [Fact]
    public async Task Stopp_meldet_Gestoppt()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var liste = new List<IperfEreignis>();
        await foreach (var ev in new IperfTestService(new DateiRunner("3.22.1/tcp.jsonl"))
            .StartenAsync("x", new IperfVersion(3, 22, 1), new TestConfig { Host = "h" }, cts.Token))
        {
            liste.Add(ev);
            if (ev is IntervallEreignis) cts.Cancel();
        }

        Assert.Equal(FehlerArt.Gestoppt, Assert.IsType<FehlerEreignis>(liste[^1]).Art);
    }

    /// <summary>Prozess, der nur eine Fehlerzeile auf stderr schreibt (wie iperf3 im Textmodus).</summary>
    private sealed class StderrRunner(string zeile) : IIperfRunner
    {
        public int? LetzterExitCode => 1;
        public async IAsyncEnumerable<AusgabeZeile> AusfuehrenAsync(string programm, IReadOnlyList<string> argumente, [EnumeratorCancellation] CancellationToken ct = default)
        {
            await Task.Yield();
            yield return new AusgabeZeile(zeile, true);
        }
    }

    /// <summary>Liefert die angegebenen Zeilen und hängt danach, bis abgebrochen wird.</summary>
    private sealed class HaengenderRunner(params string[] zeilen) : IIperfRunner
    {
        public bool Abgebrochen { get; private set; }
        public int? LetzterExitCode => null;

        public async IAsyncEnumerable<AusgabeZeile> AusfuehrenAsync(string programm, IReadOnlyList<string> argumente, [EnumeratorCancellation] CancellationToken ct = default)
        {
            foreach (var z in zeilen)
                yield return new AusgabeZeile(z, false);
            try { await Task.Delay(Timeout.Infinite, ct); }
            finally { Abgebrochen = true; }
        }
    }

    [Fact]
    public async Task Stille_Verbindung_meldet_Zeitueberschreitung()
    {
        var start = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Testdaten", "3.22.1/tcp.jsonl")).First();
        var runner = new HaengenderRunner(start);
        var liste = new List<IperfEreignis>();
        await foreach (var e in new IperfTestService(runner, TimeSpan.FromMilliseconds(200))
                           .StartenAsync("/x/iperf3", new IperfVersion(3, 22, 1), new TestConfig { Host = "h" }, TestContext.Current.CancellationToken))
            liste.Add(e);

        Assert.IsType<VerbundenEreignis>(liste[0]);
        Assert.Equal(FehlerArt.Zeitueberschreitung, Assert.IsType<FehlerEreignis>(liste[^1]).Art);
        Assert.True(runner.Abgebrochen); // Prozess wurde beendet
    }

    [Fact]
    public async Task Nutzerstopp_bleibt_Gestoppt_trotz_Waechter()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cts.CancelAfter(100);
        var liste = new List<IperfEreignis>();
        await foreach (var e in new IperfTestService(new HaengenderRunner(), TimeSpan.FromSeconds(30))
                           .StartenAsync("/x/iperf3", new IperfVersion(3, 22, 1), new TestConfig { Host = "h" }, cts.Token))
            liste.Add(e);

        Assert.Equal(FehlerArt.Gestoppt, Assert.IsType<FehlerEreignis>(Assert.Single(liste)).Art);
    }
}
