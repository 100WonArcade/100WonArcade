using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HundredWonArcade.Core;

namespace HundredWonArcade;

public partial class BackgroundWindow : Window
{
    readonly AppSettings _s;
    readonly Action _apply;
    bool _ready;

    public BackgroundWindow(AppSettings settings, Action apply)
    {
        InitializeComponent();
        _s = settings;
        _apply = apply;
        (_s.BgMode switch { "fill" => ModeFill, "stretch" => ModeStretch, _ => ModeTile }).IsChecked = true;
        DimSlider.Value = _s.BgDim;
        Fill();
        _ready = true;
    }

    void Fill()
    {
        Thumbs.Children.Clear();
        Thumbs.Children.Add(MakeThumb("", Loc.I["bgNone"], null));
        foreach (var f in Backgrounds.List())
            Thumbs.Children.Add(MakeThumb(Path.GetFileName(f), Path.GetFileName(f), Backgrounds.Load(f, 240)));
    }

    UIElement MakeThumb(string file, string label, ImageSource? img)
    {
        bool on = string.Equals(file, _s.Background, StringComparison.OrdinalIgnoreCase);
        var picture = new Grid { Width = 150, Height = 92, Background = (Brush)FindResource("Bg"), ClipToBounds = true };
        if (img != null)
            picture.Children.Add(new Border { Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill } });
        else
            picture.Children.Add(new TextBlock
            {
                Text = "—", FontSize = 28, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Foreground = (Brush)FindResource("Muted"),
            });
        var stack = new StackPanel();
        stack.Children.Add(picture);
        stack.Children.Add(new TextBlock
        {
            Text = label, FontSize = 12, Margin = new Thickness(0, 6, 0, 0), Width = 150,
            TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = on ? FontWeights.Black : FontWeights.Normal,
        });
        var b = new Button
        {
            Style = (Style)FindResource("Sticker"),
            Content = stack,
            Padding = new Thickness(6),
            Margin = new Thickness(0, 0, 12, 12),
            Background = on ? (Brush)FindResource("Hl") : (Brush)FindResource("Card"),
            Foreground = on ? (Brush)FindResource("HlInk") : (Brush)FindResource("Ink"),
            Tag = file,
            ToolTip = label,
        };
        b.Click += (_, _) =>
        {
            _s.Background = file;
            _apply();
            Fill();
        };
        return b;
    }

    void Mode_Checked(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not string mode) return;
        _s.BgMode = mode;
        if (_ready) _apply();
    }

    void DimSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        _s.BgDim = Math.Round(e.NewValue, 2);
        if (_ready) _apply();
    }

    void Open_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + Backgrounds.Folder + "\"") { UseShellExecute = true }); }
        catch (Exception) { }
    }

    void Reload_Click(object sender, RoutedEventArgs e) => Fill();

    void Close_Click(object sender, RoutedEventArgs e) => Close();
}
