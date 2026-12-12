using Avalonia.Data;

namespace Iperf3Gui.Services;

/// <summary>
/// Kurzschreibweise für übersetzte Texte in XAML: <c>Text="{l:T Durchsatz}"</c>.
/// Liefert eine Bindung an <see cref="Lokalisierung"/>, damit ein Sprachwechsel sofort wirkt.
/// </summary>
public sealed class T(string schluessel)
{
    public string Schluessel { get; set; } = schluessel;

    public object ProvideValue(IServiceProvider _) => new ReflectionBinding($"[{Schluessel}]")
    {
        Source = Lokalisierung.Instanz,
        Mode = BindingMode.OneWay,
    };
}
