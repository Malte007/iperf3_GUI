using System.Diagnostics;

namespace Iperf3Gui.Core.Services;

/// <summary>Ausgabe eines beendeten Prozesses.</summary>
public sealed record ProzessAusgabe(int ExitCode, string StdOut, string StdErr);

/// <summary>Startet kurze Prozesse und liefert deren Ausgabe (z. B. <c>iperf3 --version</c>).</summary>
public interface IProzessStarter
{
    /// <returns><c>null</c>, wenn der Prozess nicht startet oder das Zeitlimit überschreitet.</returns>
    Task<ProzessAusgabe?> AusfuehrenAsync(string datei, string argumente, TimeSpan zeitlimit, CancellationToken ct = default);
}

/// <summary>Echte Umsetzung über <see cref="Process"/>.</summary>
public sealed class ProzessStarter : IProzessStarter
{
    public async Task<ProzessAusgabe?> AusfuehrenAsync(string datei, string argumente, TimeSpan zeitlimit, CancellationToken ct = default)
    {
        using var prozess = new Process
        {
            StartInfo = new ProcessStartInfo(datei, argumente)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };

        try
        {
            if (!prozess.Start())
                return null;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // Datei ist kein ausführbares Programm oder fehlt die Berechtigung
            return null;
        }

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(zeitlimit);
        try
        {
            var stdout = prozess.StandardOutput.ReadToEndAsync(cts.Token);
            var stderr = prozess.StandardError.ReadToEndAsync(cts.Token);
            await prozess.WaitForExitAsync(cts.Token);
            return new ProzessAusgabe(prozess.ExitCode, await stdout, await stderr);
        }
        catch (OperationCanceledException)
        {
            // Zeitlimit oder Abbruch: Prozess nicht weiterlaufen lassen
            try { prozess.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            ct.ThrowIfCancellationRequested();
            return null;
        }
    }
}
