namespace Iperf3Gui.Core.Services;

/// <summary>Betriebssystem, für das Pfade und Dateinamen gebildet werden.</summary>
public enum Plattform { Windows, MacOS, Linux }

/// <summary>
/// Zugriff auf Dateisystem und Umgebungsvariablen; als Schnittstelle, damit der
/// <see cref="IperfLocator"/> ohne echtes System testbar ist.
/// </summary>
public interface IUmgebung
{
    Plattform Plattform { get; }
    bool DateiExistiert(string pfad);
    string? Variable(string name);
}

/// <summary>Echte Umgebung des laufenden Prozesses.</summary>
public sealed class SystemUmgebung : IUmgebung
{
    public Plattform Plattform { get; } =
        OperatingSystem.IsWindows() ? Plattform.Windows :
        OperatingSystem.IsMacOS() ? Plattform.MacOS : Plattform.Linux;

    public bool DateiExistiert(string pfad) => File.Exists(pfad);

    public string? Variable(string name) => Environment.GetEnvironmentVariable(name);
}
