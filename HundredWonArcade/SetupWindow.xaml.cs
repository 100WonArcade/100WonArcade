using System.IO;
using System.Windows;
using HundredWonArcade.Core;
using Microsoft.Win32;

namespace HundredWonArcade;

public partial class SetupWindow : Window
{
    public string MamePath { get; private set; }

    public SetupWindow(string current)
    {
        InitializeComponent();
        MamePath = File.Exists(current) ? current : MameRunner.AutoDetect() ?? "";
        Refresh();
    }

    void Refresh()
    {
        bool ok = File.Exists(MamePath);
        PathText.Text = ok ? Loc.I.F("setupFound", MamePath) : Loc.I["setupNotFound"];
        PathText.Foreground = ok ? (System.Windows.Media.Brush)FindResource("Ink") : (System.Windows.Media.Brush)FindResource("Accent");
        OkButton.IsEnabled = ok;
    }

    void Find_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter = "MAME (mame*.exe)|mame*.exe|*.exe|*.exe",
            Title = Loc.I["setupFind"],
        };
        if (File.Exists(MamePath)) dlg.InitialDirectory = Path.GetDirectoryName(MamePath);
        if (dlg.ShowDialog(this) == true)
        {
            MamePath = dlg.FileName;
            Refresh();
        }
    }

    void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(MamePath)) return;
        DialogResult = true;
    }
}
