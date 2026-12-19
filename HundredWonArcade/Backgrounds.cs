using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HundredWonArcade.Core;

namespace HundredWonArcade;

/// <summary>Pictures in the "backgrounds" folder next to the exe, drawn behind the whole window.</summary>
public static class Backgrounds
{
    static readonly string[] Exts = { ".png", ".jpg", ".jpeg", ".bmp" };

    public static string Folder
    {
        get
        {
            var d = Path.Combine(AppContext.BaseDirectory, "backgrounds");
            try { Directory.CreateDirectory(d); } catch (Exception) { }
            return d;
        }
    }

    public static List<string> List()
    {
        try
        {
            return Directory.EnumerateFiles(Folder)
                .Where(f => Exts.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception) { return new List<string>(); }
    }

    public static BitmapImage? Load(string path, int decodeWidth = 0)
    {
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(path);
            if (decodeWidth > 0) bmp.DecodePixelWidth = decodeWidth;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch (Exception) { return null; }
    }

    /// <summary>Brush for the chosen picture, or null for "no background".</summary>
    public static Brush? MakeBrush(AppSettings s)
    {
        if (s.Background.Length == 0) return null;
        var path = Path.Combine(Folder, s.Background);
        if (!File.Exists(path)) return null;
        var bmp = Load(path);
        if (bmp == null) return null;
        var brush = new ImageBrush(bmp);
        switch (s.BgMode)
        {
            case "fill":
                brush.Stretch = Stretch.UniformToFill;
                break;
            case "stretch":
                brush.Stretch = Stretch.Fill;
                break;
            default: // tile at the picture's real pixel size
                brush.Stretch = Stretch.Fill;
                brush.TileMode = TileMode.Tile;
                brush.ViewportUnits = BrushMappingMode.Absolute;
                brush.Viewport = new Rect(0, 0, bmp.PixelWidth, bmp.PixelHeight);
                break;
        }
        brush.Freeze();
        return brush;
    }
}
