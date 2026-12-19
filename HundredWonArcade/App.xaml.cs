using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace HundredWonArcade;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Optional pixel font: drop PressStart2P-Regular.ttf (and/or Galmuri11.ttf for Korean)
        // into the Fonts folder next to the exe. Without them a plain mono font is used.
        try
        {
            var dir = System.IO.Path.Combine(AppContext.BaseDirectory, "Fonts");
            var families = new List<string>();
            if (System.IO.File.Exists(System.IO.Path.Combine(dir, "PressStart2P-Regular.ttf"))) families.Add("./#Press Start 2P");
            if (System.IO.File.Exists(System.IO.Path.Combine(dir, "Galmuri11.ttf"))) families.Add("./#Galmuri11");
            if (families.Count > 0)
            {
                families.Add("Consolas");
                Resources["PixelFont"] = new FontFamily(new Uri(dir + System.IO.Path.DirectorySeparatorChar), string.Join(", ", families));
            }
        }
        catch (Exception) { }
    }
}

/// <summary>Four colour themes, swapped live through DynamicResource.</summary>
public static class Theme
{
    public static readonly string[] Codes = { "paper", "night", "mint", "pink" };

    static readonly Dictionary<string, string[]> Palette = new()
    {
        //                  Bg         Card       Ink        Muted      Accent     Line       InkOn (text on Ink)  HlBar (title marker)
        ["paper"] = new[] { "#EFE6D2", "#FFFBF0", "#1A1A1A", "#6B6252", "#E4572E", "#401A1A1A", "#FFD23F", "#FFD23F" },
        ["night"] = new[] { "#1C1A2E", "#2A2740", "#F2EEE3", "#CBC6E0", "#FF7A59", "#40F2EEE3", "#1C1A2E", "#59FFD23F" },
        ["mint"]  = new[] { "#DDEBE3", "#F7FBF8", "#1A1A1A", "#4C6156", "#23877B", "#401A1A1A", "#FFD23F", "#FFD23F" },
        ["pink"]  = new[] { "#F5D6CC", "#FFF7F3", "#1A1A1A", "#77564E", "#C71F37", "#401A1A1A", "#FFD23F", "#FFD23F" },
    };

    public static string Swatch(string code) => Palette.TryGetValue(code, out var p) ? p[0] : "#EFE6D2";

    public static void Apply(string code)
    {
        if (!Palette.TryGetValue(code, out var p)) p = Palette["paper"];
        var res = Application.Current.Resources;
        string[] keys = { "Bg", "Card", "Ink", "Muted", "Accent", "Line", "InkOn", "HlBar" };
        for (int i = 0; i < keys.Length; i++)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(p[i]));
            b.Freeze();
            res[keys[i]] = b;
        }
        // Card colour at 90% so panels stay readable over a background picture.
        var card = (Color)ColorConverter.ConvertFromString(p[1]);
        var glass = new SolidColorBrush(Color.FromArgb(0xE6, card.R, card.G, card.B));
        glass.Freeze();
        res["CardGlass"] = glass;
    }
}
