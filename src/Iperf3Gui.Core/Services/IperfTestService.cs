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

/// <param name="runner">Startet den iperf3-Prozess.</param>
/// <param name="stilleGrenze">
/// Kommt so lange keine Ausgabe, gilt die Verbindung als hängend: Prozess beenden und
/// <see cref="FehlerArt.Zeitueberschreitung"/> melden. Standard: 15 s.
/// </param>
public sealed class IperfTestService(IIperfRunner runner, TimeSpan? stilleGrenze = null) : IIperfTestService
{
    public static readonly TimeSpan StandardStille = TimeSpan.FromSeconds(15);
    private readonly TimeSpan _stille = stilleGrenze ?? StandardStille;

    public async IAsyncEnumerable<IperfEreignis> StartenAsync(
        string iperfPfad, IperfVersion version, TestConfig config, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var fehler = IperfArgumente.Pruefen(config, version);
        if (fehler.Count > 0)
        {
            yield return new FehlerEreignis(FehlerArt.Sonstiges, string.Join(" ", fehler.Select(f => f.Schluessel)));
            yield break;
        }

        var parser = IperfParser.Erzeugen(version.UnterstuetztJsonStream);
        var args = IperfArgumente.Erzeugen(config, version);
        var stderr = new List<string>();
        IperfEreignis? abschluss = null;

        // Wächter: bricht ab, wenn zu lange keine Zeile kommt; wird bei jeder Zeile neu gestellt
        using var waechter = CancellationTokenSource.CreateLinkedTokenSource(ct);
        waechter.CancelAfter(_stille);

        // Abbruch nicht als Ausnahme durchreichen, sondern als "Gestoppt" melden
        await using var zeilen = runner.AusfuehrenAsync(iperfPfad, args, waechter.Token).GetAsyncEnumerator(CancellationToken.None);
        while (true)
        {
            bool weiter;
            try { weiter = await zeilen.MoveNextAsync(); }
            catch (OperationCanceledException) { weiter = false; }
            if (!weiter) break;

            var zeile = zeilen.Current;
            waechter.CancelAfter(_stille);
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
        else if (waechter.IsCancellationRequested)
            yield return new FehlerEreignis(FehlerArt.Zeitueberschreitung, "Keine Antwort vom Server.");
        else if (stderr.Count > 0)
            yield return FehlerEreignis.AusText(string.Join(" ", stderr));
        else
            yield return new FehlerEreignis(FehlerArt.UnerwartetBeendet, runner.LetzterExitCode?.ToString() ?? "?");
    }
}
