using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Iperf3Gui.Services;

/// <summary>Dateiauswahl als Schnittstelle, damit ViewModels keine Avalonia-Fenster kennen.</summary>
public interface IDateiAuswahl
{
    /// <summary>Lässt den Nutzer das iperf3-Programm wählen; <c>null</c> bei Abbruch.</summary>
    Task<string?> Iperf3WaehlenAsync();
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
            Title = "iperf3 auswählen",
            AllowMultiple = false,
        });

        // Nur lokale Dateien haben einen echten Pfad, den wir starten können
        return dateien.Count > 0 ? dateien[0].TryGetLocalPath() : null;
    }
}
