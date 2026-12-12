using Iperf3Gui.Core.Models;

namespace Iperf3Gui.Core.Services;

/// <summary>Sucht ein installiertes iperf3 und prüft dessen Version.</summary>
public interface IIperfLocator
{
    /// <summary>Sucht in der Reihenfolge: gespeicherter Pfad, PATH, bekannte Ordner.</summary>
    Task<IperfStatus> PruefenAsync(CancellationToken ct = default);

    /// <summary>Prüft einen vom Nutzer gewählten Pfad und speichert ihn, wenn er gültig ist.</summary>
    Task<IperfStatus> PfadUebernehmenAsync(string pfad, CancellationToken ct = default);
}

public sealed class IperfLocator(ISettingsService settings, IProzessStarter prozesse, IUmgebung umgebung) : IIperfLocator
{
    private static readonly TimeSpan Zeitlimit = TimeSpan.FromSeconds(5);

    private string ProgrammName => umgebung.Plattform == Plattform.Windows ? "iperf3.exe" : "iperf3";

    public async Task<IperfStatus> PruefenAsync(CancellationToken ct = default)
    {
        var gespeichert = settings.Einstellungen.IperfPfad;
        var gespeichertUngueltig = false;

        // 1) Gespeicherter Pfad hat Vorrang
        if (!string.IsNullOrWhiteSpace(gespeichert))
        {
            var status = await KandidatPruefenAsync(gespeichert, ct);
            if (status is not null)
                return status;
            gespeichertUngueltig = true;
        }

        // 2) PATH, 3) bekannte Ordner; doppelte Einträge nur einmal prüfen
        foreach (var kandidat in Kandidaten().Distinct(VergleichFuerPlattform()))
        {
            var status = await KandidatPruefenAsync(kandidat, ct);
            if (status is not null)
                return status;
        }

        return new IperfStatus(gespeichertUngueltig ? IperfZustand.PfadUngueltig : IperfZustand.NichtGefunden);
    }

    public async Task<IperfStatus> PfadUebernehmenAsync(string pfad, CancellationToken ct = default)
    {
        var status = await KandidatPruefenAsync(pfad, ct);
        if (status is null)
            return new IperfStatus(IperfZustand.PfadUngueltig, pfad);

        settings.Einstellungen.IperfPfad = pfad;
        settings.Speichern();
        return status;
    }

    /// <summary>Liefert den Status, wenn unter dem Pfad ein lauffähiges iperf3 liegt, sonst <c>null</c>.</summary>
    private async Task<IperfStatus?> KandidatPruefenAsync(string pfad, CancellationToken ct)
    {
        if (!umgebung.DateiExistiert(pfad))
            return null;

        var ausgabe = await prozesse.AusfuehrenAsync(pfad, "--version", Zeitlimit, ct);
        var version = IperfVersion.Parse(ausgabe?.StdOut) ?? IperfVersion.Parse(ausgabe?.StdErr);
        if (version is null)
            return null;

        var zustand = version >= IperfVersion.Empfohlen ? IperfZustand.Bereit : IperfZustand.Veraltet;
        return new IperfStatus(zustand, pfad, version);
    }

    /// <summary>Alle Kandidaten aus PATH und den bekannten Ordnern des Betriebssystems.</summary>
    private IEnumerable<string> Kandidaten()
    {
        var trenner = umgebung.Plattform == Plattform.Windows ? ';' : ':';
        var pathOrdner = (umgebung.Variable("PATH") ?? "")
            .Split(trenner, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(o => o.Trim('"'));

        return pathOrdner.Concat(BekannteOrdner())
            .Where(o => !string.IsNullOrWhiteSpace(o))
            .Select(o => Verbinden(o, ProgrammName));
    }

    private IEnumerable<string> BekannteOrdner() => umgebung.Plattform switch
    {
        Plattform.Windows =>
        [
            Unter("ProgramFiles", "iperf3"),
            Unter("ProgramFiles(x86)", "iperf3"),
            Unter("USERPROFILE", @"scoop\shims"),
            Unter("ProgramData", @"chocolatey\bin"),
            Unter("LOCALAPPDATA", @"Microsoft\WinGet\Links"),
        ],
        Plattform.MacOS => ["/opt/homebrew/bin", "/usr/local/bin", "/opt/local/bin"],
        _ => ["/usr/bin", "/usr/local/bin", "/snap/bin"],
    };

    /// <summary>Ordner unterhalb einer Umgebungsvariable; leer, wenn die Variable fehlt.</summary>
    private string Unter(string variable, string unterordner) =>
        umgebung.Variable(variable) is { Length: > 0 } basis ? Verbinden(basis, unterordner) : "";

    /// <summary>Verbindet Pfade mit dem Trenner der Zielplattform (unabhängig vom Testsystem).</summary>
    private string Verbinden(string ordner, string name)
    {
        var sep = umgebung.Plattform == Plattform.Windows ? '\\' : '/';
        return ordner.TrimEnd('/', '\\') + sep + name;
    }

    private StringComparer VergleichFuerPlattform() =>
        umgebung.Plattform == Plattform.Windows ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
}
