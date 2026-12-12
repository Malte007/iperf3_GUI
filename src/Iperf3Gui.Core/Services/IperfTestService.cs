using System.Runtime.CompilerServices;
using Iperf3Gui.Core.Models;

namespace Iperf3Gui.Core.Services;

/// <summary>Führt einen kompletten Test aus: Argumente bauen, iperf3 starten, Ausgabe parsen.</summary>
public interface IIperfTestService
{
    /// <summary>
    /// Liefert Ereignisse bis zum Testende. Endet immer mit <see cref="EndeEreignis"/> oder
    /// <see cref="FehlerEreignis"/> (bei Stopp: <see cref="FehlerArt.Gestoppt"/>).
    /// </summary>
    IAsyncEnumerable<IperfEreignis> StartenAsync(string iperfPfad, IperfVersion version, TestConfig config, CancellationToken ct = default);
}

public sealed class IperfTestService(IIperfRunner runner) : IIperfTestService
{
    public async IAsyncEnumerable<IperfEreignis> StartenAsync(
        string iperfPfad, IperfVersion version, TestConfig config, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var fehler = IperfArgumente.Pruefen(config, version);
        if (fehler.Count > 0)
        {
            yield return new FehlerEreignis(FehlerArt.Sonstiges, string.Join(" ", fehler));
            yield break;
        }

        var parser = IperfParser.Erzeugen(version.UnterstuetztJsonStream);
        var args = IperfArgumente.Erzeugen(config, version);
        var stderr = new List<string>();
        IperfEreignis? abschluss = null;

        // Abbruch nicht als Ausnahme durchreichen, sondern als "Gestoppt" melden
        await using var zeilen = runner.AusfuehrenAsync(iperfPfad, args, ct).GetAsyncEnumerator(CancellationToken.None);
        while (true)
        {
            bool weiter;
            try { weiter = await zeilen.MoveNextAsync(); }
            catch (OperationCanceledException) { weiter = false; }
            if (!weiter) break;

            var zeile = zeilen.Current;
            if (zeile.IstFehlerkanal)
            {
                stderr.Add(zeile.Text);
                continue;
            }

            var ereignis = parser.Zeile(zeile.Text);
            if (ereignis is EndeEreignis or FehlerEreignis)
                abschluss ??= ereignis; // nur das erste Abschlussereignis zählt
            else if (ereignis is not null)
                yield return ereignis;
        }

        if (ct.IsCancellationRequested)
            yield return new FehlerEreignis(FehlerArt.Gestoppt, "Test gestoppt.");
        else if (abschluss is not null)
            yield return abschluss;
        else if (stderr.Count > 0)
            yield return FehlerEreignis.AusText(string.Join(" ", stderr));
        else
            yield return new FehlerEreignis(FehlerArt.Sonstiges, $"iperf3 beendet ohne Ergebnis (Code {runner.LetzterExitCode}).");
    }
}
