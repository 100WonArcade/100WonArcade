using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using HundredWonArcade.Core;

namespace HundredWonArcade;

public partial class RecordingsWindow : Window
{
    sealed class Row
    {
        public Recording Rec { get; init; } = new();
        public string Title { get; init; } = "";
        public string Detail { get; init; } = "";
    }

    readonly string _mameExe;
    readonly string _mameDir;
    readonly Func<string, string> _title;
    readonly IReadOnlyCollection<string> _games;
    bool _busy;

    public RecordingsWindow(string mameExe, Func<string, string> title, IReadOnlyCollection<string> games)
    {
        InitializeComponent();
        _mameExe = mameExe;
        _mameDir = Path.GetDirectoryName(mameExe) ?? "";
        _title = title;
        _games = games;
        Fill();
    }

    void Fill()
    {
        var rows = Recordings.List(_mameDir, _games).Select(r => new Row
        {
            Rec = r,
            Title = _title(r.Game),
            Detail = $"{r.When:yyyy-MM-dd HH:mm}  ·  {r.File}" + (r.MameBuild.Length > 0 ? $"  ·  MAME {r.MameBuild}" : ""),
        }).ToList();
        RecList.ItemsSource = rows;
        EmptyText.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (rows.Count > 0) RecList.SelectedIndex = 0;
        UpdateButtons();
    }

    void UpdateButtons()
    {
        bool any = RecList.SelectedItem is Row;
        MakeButton.IsEnabled = any && !_busy;
        DeleteButton.IsEnabled = any && !_busy;
    }

    void List_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e) => UpdateButtons();

    void List_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!_busy && RecList.SelectedItem is Row) Make_Click(sender, e);
    }

    void Make_Click(object sender, RoutedEventArgs e)
    {
        if (RecList.SelectedItem is not Row row || _busy) return;
        var avi = Path.ChangeExtension(row.Rec.File, ".avi");
        try
        {
            var p = MameRunner.LaunchArgs(_mameExe, Recordings.PlaybackArgs(row.Rec.Game, row.Rec.File, avi));
            _busy = true;
            UpdateButtons();
            StatusText.Text = Loc.I["recMaking"];
            p.Exited += (_, _) =>
            {
                int code = p.ExitCode;
                p.Dispose();
                Dispatcher.InvokeAsync(() =>
                {
                    _busy = false;
                    UpdateButtons();
                    var file = Path.Combine(Recordings.SnapDir(_mameDir), avi);
                    if (code == 0 && File.Exists(file))
                    {
                        StatusText.Text = Loc.I.F("recMade", file);
                        try { Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{file}\"") { UseShellExecute = true }); } catch (Exception) { }
                    }
                    else StatusText.Text = Loc.I.F("recFail", code);
                });
            };
        }
        catch (Exception ex)
        {
            StatusText.Text = Loc.I["mameFail"] + " " + ex.Message;
        }
    }

    void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (RecList.SelectedItem is not Row row) return;
        if (MessageBox.Show(this, Loc.I.F("recAsk", row.Rec.File), "100 Won Arcade", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try { File.Delete(Path.Combine(Recordings.InpDir(_mameDir), row.Rec.File)); } catch (Exception ex) { StatusText.Text = ex.Message; }
        var meta = Recordings.LoadMeta();
        meta.RemoveAll(m => m.File.Equals(row.Rec.File, StringComparison.OrdinalIgnoreCase));
        Recordings.SaveMeta(meta);
        Fill();
    }

    void Open_Click(object sender, RoutedEventArgs e)
    {
        var dir = Recordings.SnapDir(_mameDir);
        if (!Directory.Exists(dir)) dir = _mameDir;
        try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + dir + "\"") { UseShellExecute = true }); } catch (Exception) { }
    }

    void Close_Click(object sender, RoutedEventArgs e) => Close();
}
