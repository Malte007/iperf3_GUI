using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Iperf3Gui.Core.Models;
using Iperf3Gui.ViewModels;

namespace Iperf3Gui.Tests;

/// <summary>Fokus- und Hover-Darstellung der Eingabefelder passend zum Theme.</summary>
public class TextfeldStilTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Fokussierte_Felder_behalten_Feldfarbe(bool dunkel)
    {
        var (f, s) = TestHilfe.FensterMit(new FakeLocator(Bereit));
        using var _ = s;
        var vm = (MainViewModel)f.DataContext!;
        try
        {
            if (dunkel) vm.ThemeDunkel = true; else vm.ThemeHell = true;
            TestHilfe.Rendern();

            var feld = f.HostEingabe;
            feld.Focus();
            var zahl = f.GetVisualDescendants().OfType<NumericUpDown>().First();
            var mitte = zahl.TranslatePoint(new Point(zahl.Bounds.Width / 2, zahl.Bounds.Height / 2), f)!.Value;
            f.MouseMove(mitte, RawInputModifiers.None);
            TestHilfe.Rendern();

            using var bild = f.CaptureRenderedFrame()!;
            Screenshot.Speichern(bild, dunkel ? "textfelder-dunkel.png" : "textfelder-hell.png");

            var erwartet = ((ISolidColorBrush)f.FindResource(f.ActualThemeVariant, "KarteFeld")!).Color;
            foreach (var box in new Control[] { feld, zahl }.SelectMany(c => c.GetVisualDescendants().OfType<TextBox>().Prepend(c as TextBox)).OfType<TextBox>())
            {
                var rahmen = box.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_BorderElement");
                Assert.Equal(erwartet, ((ISolidColorBrush)rahmen.Background!).Color);
                Assert.Equal(box.CornerRadius, rahmen.CornerRadius);
            }
        }
        finally
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        }
    }

    private static readonly IperfStatus Bereit = new(IperfZustand.Bereit, "/usr/local/bin/iperf3", new IperfVersion(3, 22, 1));
}
