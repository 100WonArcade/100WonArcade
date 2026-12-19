using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HundredWonArcade.Core;

namespace HundredWonArcade;

/// <summary>The game picked right now; cards watch it to draw their highlight.</summary>
public sealed class Selection : INotifyPropertyChanged
{
    public static Selection I { get; } = new();
    GameInfo? _current;
    public GameInfo? Current
    {
        get => _current;
        set { _current = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Current))); }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
}

static class Hash
{
    // Stable across runs (string.GetHashCode is randomised per process).
    public static int Of(string s)
    {
        unchecked
        {
            int h = 17;
            foreach (var c in s) h = h * 31 + c;
            return h & 0x7fffffff;
        }
    }
}

/// <summary>Slight sticker tilt per card, always the same for the same game.</summary>
public sealed class TiltConverter : IValueConverter
{
    static readonly double[] Angles = { -1.2, 0.8, -0.5, 1.0, -0.8, 0.6 };
    public object Convert(object value, Type t, object p, CultureInfo c) => Angles[Hash.Of(value as string ?? "") % Angles.Length];
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>Dark tint behind a card while it has no picture.</summary>
public sealed class TintConverter : IValueConverter
{
    static readonly Brush[] Tints = Make("#3B2A55", "#0A1630", "#4A2B22", "#24402B", "#403A1E", "#2E2A4A");
    static Brush[] Make(params string[] hex) => hex.Select(h => { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(h)); b.Freeze(); return (Brush)b; }).ToArray();
    public object Convert(object value, Type t, object p, CultureInfo c) => Tints[Hash.Of(value as string ?? "") % Tints.Length];
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>Loads a small snapshot for a game (or null). Pass a width as parameter.</summary>
public sealed class SnapConverter : IValueConverter
{
    public object? Convert(object value, Type t, object p, CultureInfo c)
    {
        int w = p is string s && int.TryParse(s, out var n) ? n : 0;
        return Pictures.FromBytes(Artwork.Image(value as GameInfo, "snap"), w);
    }
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>[card game, selected game] -> accent shadow when they match.</summary>
public sealed class SelectedShadowConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type t, object p, CultureInfo c)
    {
        bool on = values.Length == 2 && values[0] != null && ReferenceEquals(values[0], values[1]);
        return Application.Current.Resources[on ? "Accent" : "Ink"];
    }
    public object[] ConvertBack(object value, Type[] t, object p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>Owned games full strength, missing ones faded.</summary>
public sealed class OwnedOpacityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value is true ? 1.0 : 0.75;
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public static class Pictures
{
    public static BitmapImage? FromBytes(byte[]? bytes, int decodeWidth = 0)
    {
        if (bytes == null || bytes.Length == 0) return null;
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = new System.IO.MemoryStream(bytes);
            if (decodeWidth > 0) bmp.DecodePixelWidth = decodeWidth;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch (Exception) { return null; }
    }
}

/// <summary>ROM check result -> coloured dot (nothing until a game has been checked).</summary>
public sealed class AuditDotConverter : IValueConverter
{
    static readonly Brush Good = Freeze(Color.FromRgb(0x2E, 0x9E, 0x5B));
    static readonly Brush Bad = Freeze(Color.FromRgb(0xE0, 0x8A, 0x00));
    static readonly Brush Missing = Freeze(Color.FromRgb(0xC7, 0x1F, 0x37));
    static Brush Freeze(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    public object Convert(object value, Type t, object p, CultureInfo c) => (value as string) switch
    {
        "good" => Good, "bad" => Bad, "missing" => Missing, _ => Brushes.Transparent,
    };
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}
