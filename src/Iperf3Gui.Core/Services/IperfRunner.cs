using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Iperf3Gui.Core.Services;

/// <summary>Eine Ausgabezeile des iperf3-Prozesses.</summary>
public sealed record AusgabeZeile(string Text, bool IstFehlerkanal);

/// <summary>Startet iperf3 als Kindprozess und liefert dessen Ausgabe zeilenweise.</summary>
public interface IIperfRunner
{
    /// <summary>
    /// Liefert stdout- und stderr-Zeilen, solange der Prozess läuft. Beim Abbruch über
    /// <paramref name="ct"/> wird der Prozess beendet. Exit-Code steht danach in <see cref="LetzterExitCode"/>.
    /// </summary>
    IAsyncEnumerable<AusgabeZeile> AusfuehrenAsync(string programm, IReadOnlyList<string> argumente, CancellationToken ct = default);

    int? LetzterExitCode { get; }
}

public sealed class IperfRunner : IIperfRunner
{
    // Alle laufenden iperf3-Prozesse, damit sie beim Beenden der App nicht übrig bleiben
    private static readonly HashSet<Process> Laufende = [];

    public int? LetzterExitCode { get; private set; }

    /// <summary>Anzahl der gerade laufenden iperf3-Prozesse.</summary>
    public static int AnzahlLaufend { get { lock (Laufende) return Laufende.Count; } }

    /// <summary>Beendet alle laufenden iperf3-Prozesse (z. B. beim Schließen der App).</summary>
    public static void AlleBeenden()
    {
        Process[] liste;
        lock (Laufende) liste = [.. Laufende];
        foreach (var p in liste)
            Beenden(p);
    }

    public async IAsyncEnumerable<AusgabeZeile> AusfuehrenAsync(
        string programm, IReadOnlyList<string> argumente, [EnumeratorCancellation] CancellationToken ct = default)
    {
        LetzterExitCode = null;
        var start = new ProcessStartInfo(programm)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var a in argumente)
            start.ArgumentList.Add(a);

        using var prozess = new Process { StartInfo = start, EnableRaisingEvents = true };

        // Beide Kanäle in eine Warteschlange, damit die Reihenfolge erhalten bleibt
        var kanal = Channel.CreateUnbounded<AusgabeZeile>(new UnboundedChannelOptions { SingleReader = true });
        var offen = 2;
        void Schliessen() { if (Interlocked.Decrement(ref offen) == 0) kanal.Writer.TryComplete(); }

        prozess.OutputDataReceived += (_, e) => { if (e.Data is null) Schliessen(); else kanal.Writer.TryWrite(new(e.Data, false)); };
        prozess.ErrorDataReceived += (_, e) => { if (e.Data is null) Schliessen(); else kanal.Writer.TryWrite(new(e.Data, true)); };

        prozess.Start();
        lock (Laufende) Laufende.Add(prozess);
        prozess.BeginOutputReadLine();
        prozess.BeginErrorReadLine();

        // Abbruch: Prozess (samt Kindern) beenden; die Kanäle schließen sich danach von selbst
        await using var registrierung = ct.Register(() => Beenden(prozess));
        try
        {
            await foreach (var zeile in kanal.Reader.ReadAllAsync(CancellationToken.None))
                yield return zeile;

            await prozess.WaitForExitAsync(CancellationToken.None);
            LetzterExitCode = prozess.ExitCode;
        }
        finally
        {
            // Auch wenn der Aufrufer die Schleife vorzeitig verlässt: kein verwaister Prozess
            Beenden(prozess);
            lock (Laufende) Laufende.Remove(prozess);
        }

        ct.ThrowIfCancellationRequested();
    }

    private static void Beenden(Process prozess)
    {
        try
        {
            if (!prozess.HasExited)
                prozess.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // Prozess war schon beendet
        }
    }
}
