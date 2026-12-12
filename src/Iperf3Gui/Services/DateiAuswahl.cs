using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Iperf3Gui.Services;

/// <summary>Dateiauswahl als Schnittstelle, damit ViewModels keine Avalonia-Fenster kennen.</summary>
public interface IDateiAuswahl
{
    /// <summary>Lässt den Nutzer das iperf3-Programm wählen; <c>null</c> bei Abbruch.</summary>
    Task<string?> Iperf3WaehlenAsync();

    /// <summary>Fragt nach einem Speicherort; <c>null</c> bei Abbruch.</summary>
    /// <param name="vorschlag">Dateiname ohne Endung.</param>
    /// <param name="endung">Endung ohne Punkt, z. B. „csv“.</param>
    Task<string?> SpeichernUnterAsync(string vorschlag, string endung);
}

/// <summary>Umsetzung über den StorageProvider des Hauptfensters.</summary>
public sealed class DateiAuswahl(Func<TopLevel?> fenster) : IDateiAuswahl
{
    public async Task<string?> Iperf3WaehlenAsync()
    {
        if (fenster()?.StorageProvider is not { CanOpen: true } speicher)
            return null;

        var dateien = await speicher.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Lokalisierung.Instanz["DateiIperf3Waehlen"],
            AllowMultiple = false,
        });

        // Nur lokale Dateien haben einen echten Pfad, den wir starten können
        return dateien.Count > 0 ? dateien[0].TryGetLocalPath() : null;
    }

    public async Task<string?> SpeichernUnterAsync(string vorschlag, string endung)
    {
        if (fenster()?.StorageProvider is not { CanSave: true } speicher)
            return null;

        var datei = await speicher.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Lokalisierung.Instanz["DateiExportieren"],
            SuggestedFileName = vorschlag + "." + endung,
            DefaultExtension = endung,
            FileTypeChoices = [new FilePickerFileType(endung.ToUpperInvariant()) { Patterns = ["*." + endung] }],
        });
        return datei?.TryGetLocalPath();
    }
}
