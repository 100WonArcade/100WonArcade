using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using HundredWonArcade.Core;
using Microsoft.Win32;

namespace HundredWonArcade;

public partial class MainWindow : Window
{
    readonly AppSettings _s = Storage.LoadSettings();
    readonly UserData _ud = UserData.Load();
    readonly DispatcherTimer _searchTimer = new() { Interval = TimeSpan.FromMilliseconds(160) };
    List<GameInfo> _all = new();
    List<GameInfo> _view = new();
    List<GameInfo[]> _rows = new();
    List<FolderNode> _roots = new();
    FolderNode? _folder;
    Dictionary<string, string>? _catver;
    InfoTexts _info = new();
    readonly Dictionary<string, NameTable> _names = new();
    readonly AuditStore _audit = AuditStore.Load();
    CancellationTokenSource? _auditCts;
    readonly Random _rng = new();
    DispatcherTimer? _slotTimer;
    string _updateTag = "", _updateUrl = UpdateCheck.ReleasesPage;
    string _build = "";
    int _owned;
    int _perRow = 4;
    bool _ready;
    bool _suppress;
    bool _suppressTree;
    Point _dragStart;
    GameInfo? _dragGame;

    public MainWindow()
    {
        InitializeComponent();
        _searchTimer.Tick += (_, _) => { _searchTimer.Stop(); ApplyFilter(); };
    }

    // ================= start-up =================

    async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Loc.I.Lang = _s.Language;
        Theme.Apply(_s.Theme);
        ApplyBackground();
        UpdateLangLabel();
        Artwork.ExtraRoot = _s.ArtRoot;
        BuildArtTabs();
        BuildInfoTabs();

        (_s.Theme switch { "night" => SwNight, "mint" => SwMint, "pink" => SwPink, _ => SwPaper }).IsChecked = true;
        (_s.View == "card" ? ViewCard : ViewList).IsChecked = true;
        (_s.OwnedOnly ? OwnedChip : AllChip).IsChecked = true;
        ParentsChip.IsChecked = _s.ParentsOnly;
        ShowGame(null);

        // Blinking "INSERT 100 WON", unless Windows animations are switched off.
        if (SystemParameters.ClientAreaAnimation)
            InsertCoin.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0.15, TimeSpan.FromSeconds(0.6))
            { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });

        if (!File.Exists(_s.MamePath) && !RunSetup())
        {
            Close();
            return;
        }
        _ready = true;
        await LoadGamesAsync(false);
    }

    bool RunSetup()
    {
        var w = new SetupWindow(_s.MamePath) { Owner = this };
        if (w.ShowDialog() != true) return false;
        _s.MamePath = w.MamePath;
        Storage.SaveSettings(_s);
        return true;
    }

    async Task LoadGamesAsync(bool rebuild)
    {
        Overlay.Visibility = Visibility.Visible;
        OverlayText.Text = Loc.I["loading"];
        OverlayDetail.Text = "";
        try
        {
            var exe = _s.MamePath;
            Snaps.MameDir = Path.GetDirectoryName(exe) ?? "";
            _build = await Task.Run(() => MameRunner.GetVersion(exe));

            List<GameInfo>? games = rebuild ? null : Storage.LoadCache(_build);
            if (games == null)
            {
                var progress = new Progress<int>(n => OverlayDetail.Text = Loc.I.F("loadingCount", n));
                var res = await Task.Run(() => MameRunner.ListXml(exe, progress));
                games = res.Games;
                if (_build.Length == 0) _build = res.Build;
                var b = _build; var g = games;
                await Task.Run(() => Storage.SaveCache(b, g));
            }

            OverlayText.Text = Loc.I["scanning"];
            OverlayDetail.Text = "";
            var dir = Snaps.MameDir; var list = games;
            _owned = await Task.Run(() => RomScanner.MarkOwned(list, RomScanner.Scan(RomScanner.GetRomDirs(dir))));
            _catver = await Task.Run(() =>
            {
                var f = Catver.Find(dir);
                if (f == null) return null;
                try { return Catver.Parse(IniText.Read(f)); } catch (Exception) { return null; }
            });
            _info = await Task.Run(() => InfoTexts.Load(dir));
            _all = games;
            ApplyNames();
            _audit.ApplyTo(_all);

            RebuildTree();
            ApplyFilter();
            var last = _view.FirstOrDefault(x => x.Name == _s.LastGame);
            if (last != null) Select(last, true);
            UpdateStatus();
            Overlay.Visibility = Visibility.Collapsed;
            _ = CheckForUpdateAsync();
        }
        catch (Exception ex)
        {
            Overlay.Visibility = Visibility.Collapsed;
            MessageBox.Show(this, Loc.I["mameFail"] + "\n\n" + ex.Message, "100 Won Arcade", MessageBoxButton.OK, MessageBoxImage.Warning);
            if (RunSetup()) await LoadGamesAsync(true);
        }
    }

    // ================= folder tree =================

    /// <summary>Rebuilds the left tree (counts, labels, my folders) and keeps what was open and selected.</summary>
    void RebuildTree()
    {
        var expanded = new HashSet<string>(_roots.SelectMany(r => r.SelfAndDescendants()).Where(n => n.IsExpanded).Select(n => n.Key));
        bool first = _roots.Count == 0;

        var roots = FolderBuilder.Build(_all, _ud, _catver, Loc.I.Lang, OwnedChip.IsChecked == true, _names.TryGetValue(Loc.I.Lang, out var nt) && nt.Count > 0 ? nt : null);
        var everything = new FolderNode
        {
            Key = "all", Label = Loc.I["fEverything"], Members = null,
            Count = OwnedChip.IsChecked == true ? _owned : _all.Count,
        };
        roots.Insert(0, everything);
        var badRoms = _all.Where(g => g.Audit is "bad" or "missing").ToList();
        if (badRoms.Count > 0)
            roots.Insert(3, new FolderNode { Key = "auditbad", Label = "\u26A0 " + Loc.I["fAuditBad"], Members = badRoms, Count = badRoms.Count });

        var allNodes = roots.SelectMany(r => r.SelfAndDescendants()).ToList();
        foreach (var n in allNodes)
            if (expanded.Contains(n.Key) || (first && n.Key == "my")) n.IsExpanded = true;

        var key = _folder?.Key ?? _s.LastFolder;
        var target = allNodes.FirstOrDefault(n => n.Key == key);
        if (target == null && key.StartsWith("my/")) target = allNodes.FirstOrDefault(n => n.Key == "my");
        target ??= everything;
        foreach (var n in allNodes)
            if (n != target && target.Key.StartsWith(n.Key + "/")) n.IsExpanded = true;   // open the path to it

        _suppressTree = true;
        _roots = roots;
        FolderTree.ItemsSource = _roots;
        target.IsSelected = true;
        _folder = target;
        _suppressTree = false;
    }

    void FolderTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (_suppressTree || e.NewValue is not FolderNode node) return;
        _folder = node;
        _s.LastFolder = node.Key;
        if (_ready) ApplyFilter();
    }

    static FolderNode? NodeFrom(object? source)
    {
        var d = source as DependencyObject;
        while (d != null && d is not TreeViewItem)
            d = d is Visual || d is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
        return (d as TreeViewItem)?.DataContext as FolderNode;
    }

    void FolderTree_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        var node = NodeFrom(e.OriginalSource);
        if (node == null) return;
        node.IsSelected = true;
        var menu = new ContextMenu { PlacementTarget = FolderTree };
        if (node.IsUserRoot)
        {
            menu.Items.Add(Item(Loc.I["mNewFolder"], () => NewFolder(null)));
            menu.Items.Add(Item(Loc.I["mImport"], ImportFolders));
        }
        else if (node.UserPath != null)
        {
            var path = node.UserPath;
            menu.Items.Add(Item(Loc.I["mNewSub"], () => NewFolder(path)));
            if (node.IsRealUserFolder) menu.Items.Add(Item(Loc.I["mRename"], () => RenameFolder(path)));
            menu.Items.Add(new Separator());
            menu.Items.Add(Item(Loc.I["mDelete"], () => DeleteFolder(path)));
        }
        else return;
        menu.IsOpen = true;
        e.Handled = true;
    }

    static MenuItem Item(string header, Action click, bool isChecked = false)
    {
        var m = new MenuItem { Header = header, IsChecked = isChecked };
        m.Click += (_, _) => click();
        return m;
    }

    string? NewFolder(string? parent)
    {
        var name = InputWindow.Ask(this, Loc.I["askFolderName"]);
        if (name == null) return null;
        var full = parent == null ? name : parent + " / " + name;
        if (!_ud.CreateFolder(full))
        {
            MessageBox.Show(this, Loc.I["nameTaken"], "100 Won Arcade");
            return null;
        }
        full = UserData.CleanName(full);
        _ud.Save();
        _folder = null;
        _s.LastFolder = "my/" + full;
        RebuildTree();
        ApplyFilter();
        return full;
    }

    void RenameFolder(string path)
    {
        var parts = path.Split(" / ");
        var name = InputWindow.Ask(this, Loc.I["askFolderName"], parts[^1]);
        if (name == null) return;
        var full = string.Join(" / ", parts.Take(parts.Length - 1).Append(name));
        if (!_ud.RenameFolder(path, full))
        {
            MessageBox.Show(this, Loc.I["nameTaken"], "100 Won Arcade");
            return;
        }
        _ud.Save();
        _folder = null;
        _s.LastFolder = "my/" + UserData.CleanName(full);
        RebuildTree();
        ApplyFilter();
    }

    void DeleteFolder(string path)
    {
        if (MessageBox.Show(this, Loc.I.F("askDelete", path), "100 Won Arcade", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        _ud.DeleteFolder(path);
        _ud.Save();
        _folder = null;
        _s.LastFolder = "my";
        RebuildTree();
        ApplyFilter();
    }

    void ImportFolders()
    {
        var dlg = new OpenFileDialog { Filter = "Folder ini (*.ini)|*.ini", Multiselect = true, Title = Loc.I["mImport"] };
        if (dlg.ShowDialog(this) != true) return;
        int folders = 0, games = 0;
        foreach (var file in dlg.FileNames)
        {
            try
            {
                foreach (var (folder, list) in FolderIni.Read(file))
                {
                    _ud.CreateFolder(folder);
                    folders++;
                    foreach (var g in list) if (_ud.AddToFolder(folder, g)) games++;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Path.GetFileName(file) + "\n" + ex.Message, "100 Won Arcade");
            }
        }
        _ud.Save();
        RebuildTree();
        ApplyFilter();
        MessageBox.Show(this, Loc.I.F("imported", folders, games), "100 Won Arcade");
    }

    // ---------- drag a game onto a folder ----------

    void GameList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(this);
        _dragGame = (e.OriginalSource is DependencyObject d ? ItemsControl.ContainerFromElement(GameList, d) as ListBoxItem : null)?.DataContext as GameInfo;
    }

    void GameList_PreviewMouseMove(object sender, MouseEventArgs e) => TryStartDrag(e, GameList);

    void CardList_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) { _dragGame = null; return; }
        TryStartDrag(e, CardList);   // _dragGame is set when a card is pressed
    }

    void TryStartDrag(MouseEventArgs e, DependencyObject from)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _dragGame == null) return;
        var p = e.GetPosition(this);
        if (Math.Abs(p.X - _dragStart.X) < SystemParameters.MinimumHorizontalDragDistance * 2 &&
            Math.Abs(p.Y - _dragStart.Y) < SystemParameters.MinimumVerticalDragDistance * 2) return;
        var g = _dragGame;
        _dragGame = null;
        DragDrop.DoDragDrop(from, new DataObject(typeof(GameInfo), g), DragDropEffects.Copy);
    }

    void FolderTree_DragOver(object sender, DragEventArgs e)
    {
        var node = NodeFrom(e.OriginalSource);
        bool ok = e.Data.GetDataPresent(typeof(GameInfo)) && node != null && (node.UserPath != null || node.Key == "fav");
        e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    void FolderTree_Drop(object sender, DragEventArgs e)
    {
        var node = NodeFrom(e.OriginalSource);
        if (node == null || e.Data.GetData(typeof(GameInfo)) is not GameInfo g) return;
        if (node.Key == "fav")
        {
            if (!_ud.IsFavorite(g.Name)) _ud.ToggleFavorite(g.Name);
        }
        else if (node.UserPath != null) _ud.AddToFolder(node.UserPath, g.Name);
        else return;
        _ud.Save();
        RebuildTree();
        ShowGame(Selection.I.Current);
        StatusBar.Text = Loc.I.F("addedTo", g.DisplayName, node.Label);
    }

    // ---------- right-click on a game ----------

    ContextMenu GameMenu(GameInfo g, UIElement target)
    {
        var menu = new ContextMenu { PlacementTarget = target };
        bool fav = _ud.IsFavorite(g.Name);
        menu.Items.Add(Item((fav ? "\u2605 " : "\u2606 ") + Loc.I[fav ? "mFavRemove" : "mFavAdd"], () => ToggleFavorite(g)));

        var addTo = new MenuItem { Header = Loc.I["mAddTo"] };
        foreach (var name in _ud.Folders.Keys)
        {
            var n = name;
            bool inside = _ud.Folders[n].Contains(g.Name, StringComparer.OrdinalIgnoreCase);
            addTo.Items.Add(Item(n, () =>
            {
                _ud.AddToFolder(n, g.Name);
                _ud.Save();
                RebuildTree();
                StatusBar.Text = Loc.I.F("addedTo", g.DisplayName, n);
            }, inside));
        }
        if (_ud.Folders.Count > 0) addTo.Items.Add(new Separator());
        addTo.Items.Add(Item(Loc.I["mNewFolder"], () =>
        {
            var name = InputWindow.Ask(this, Loc.I["askFolderName"]);
            if (name == null) return;
            name = UserData.CleanName(name);
            _ud.AddToFolder(name, g.Name);
            _ud.Save();
            RebuildTree();
            StatusBar.Text = Loc.I.F("addedTo", g.DisplayName, name);
        }));
        menu.Items.Add(addTo);

        if (_folder?.UserPath != null && _folder.IsRealUserFolder)
        {
            var path = _folder.UserPath;
            menu.Items.Add(Item(Loc.I["mRemoveFrom"], () =>
            {
                _ud.RemoveFromFolder(path, g.Name);
                _ud.Save();
                RebuildTree();
                ApplyFilter();
            }));
        }
        menu.Items.Add(Item(Loc.I["auditOne"], async () => await AuditAsync(new List<GameInfo> { g })));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item(Loc.I["playStart"], () => StartSelected(false)));
        menu.Items.Add(Item(Loc.I["recStart"], () => StartSelected(true)));
        return menu;
    }

    void GameList_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject d || ItemsControl.ContainerFromElement(GameList, d) is not ListBoxItem item) return;
        if (item.DataContext is not GameInfo g) return;
        Select(g, false);
        GameMenu(g, GameList).IsOpen = true;
        e.Handled = true;
    }

    void Card_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not GameInfo g) return;
        Select(g, false);
        GameMenu(g, CardList).IsOpen = true;
        e.Handled = true;
    }

    void ToggleFavorite(GameInfo g)
    {
        _ud.ToggleFavorite(g.Name);
        _ud.Save();
        RebuildTree();
        if (_folder?.Key == "fav") ApplyFilter();
        else ShowGame(Selection.I.Current);
    }

    void FavButton_Click(object sender, RoutedEventArgs e)
    {
        if (Selection.I.Current is GameInfo g) ToggleFavorite(g);
        else FavButton.IsChecked = false;
    }

    // ================= list, filter, selection =================

    void ApplyFilter()
    {
        var keep = Selection.I.Current;
        var source = (IEnumerable<GameInfo>?)_folder?.Members ?? _all;
        _view = GameQuery.Filter(source, SearchBox.Text, OwnedChip.IsChecked == true, ParentsChip.IsChecked == true, sort: !(_folder?.KeepOrder ?? false));
        _suppress = true;
        GameList.ItemsSource = _view;
        _suppress = false;
        RebuildCards();
        ResultCount.Text = Loc.I.F("results", _view.Count);
        if (keep != null && _view.Contains(keep)) Select(keep, true);
        else Select(_view.Count > 0 ? _view[0] : null, true);
    }

    void RebuildCards()
    {
        if (CardList.Visibility != Visibility.Visible)
        {
            CardList.ItemsSource = null;
            return;
        }
        _rows = GameQuery.ToRows(_view, _perRow);
        CardList.ItemsSource = _rows;
        ScrollCardsTo(Selection.I.Current);
    }

    void ScrollCardsTo(GameInfo? g)
    {
        if (g == null || _rows.Count == 0) return;
        int i = _view.IndexOf(g);
        if (i >= 0) CardList.ScrollIntoView(_rows[i / _perRow]);
    }

    void Select(GameInfo? g, bool scroll)
    {
        _suppress = true;
        GameList.SelectedItem = g;
        _suppress = false;
        if (g != null && scroll)
        {
            if (ListPanel.Visibility == Visibility.Visible) GameList.ScrollIntoView(g);
            else ScrollCardsTo(g);
        }
        ShowGame(g);
    }

    void ShowGame(GameInfo? g)
    {
        Selection.I.Current = g;
        if (g == null)
        {
            TitleText.Text = Loc.I["noSelection"];
            InfoText.Text = "";
            PlayText.Text = "";
            AuditText.Visibility = Visibility.Collapsed;
            StatusText.Text = "";
            StatusDot.Fill = Brushes.Transparent;
            WarnText.Text = "";
            WarnText.Visibility = Visibility.Collapsed;
            ShowArt(null);
            ShowInfoTab(null);
            StartButton.IsEnabled = false;
            FavButton.IsEnabled = false;
            UpdateFavButton(false);
            return;
        }

        _s.LastGame = g.Name;
        TitleText.Text = g.DisplayName;

        var parts = new List<string>();
        if (g.DisplayName != g.Description) parts.Add(g.Description);
        if (g.DisplayMaker.Length > 0) parts.Add(g.DisplayMaker);
        if (g.Year.Length > 0) parts.Add(g.Year);
        if (g.Players > 0) parts.Add(Loc.I.F("players", g.Players));
        if (g.IsVertical) parts.Add(Loc.I["vertical"]);
        parts.Add(g.Name);
        InfoText.Text = string.Join("  ·  ", parts);

        if (g.Audit.Length == 0) AuditText.Visibility = Visibility.Collapsed;
        else
        {
            AuditText.Visibility = Visibility.Visible;
            var detail = _audit.Results.TryGetValue(g.Name, out var ar) && g.Audit != "good" ? RomAudit.Summary(ar) : "";
            AuditText.Text = Loc.I["audit_" + g.Audit] + (detail.Length > 0 ? "\n" + detail : "");
            AuditText.Foreground = (Brush)new AuditDotConverter().Convert(g.Audit, typeof(Brush), "", CultureInfo.InvariantCulture);
        }
        PlayText.Text = _ud.Plays.TryGetValue(g.Name, out var ps)
            ? Loc.I.F("playStats", ps.Count, ps.Last.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
            : Loc.I["neverPlayed"];

        var status = g.Status is "imperfect" or "preliminary" ? g.Status : "good";
        StatusText.Text = Loc.I["status_" + status];
        StatusDot.Fill = new SolidColorBrush(status switch
        {
            "imperfect" => Color.FromRgb(0xE0, 0xA1, 0x00),
            "preliminary" => Color.FromRgb(0xC7, 0x1F, 0x37),
            _ => Color.FromRgb(0x2E, 0x9E, 0x5B),
        });

        var warns = new List<string>();
        if (!g.Owned) warns.Add(Loc.I["notOwned"]);
        if (g.NeedsChd) warns.Add(Loc.I["needsChd"]);
        WarnText.Text = string.Join("\n", warns);
        WarnText.Visibility = warns.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        ShowArt(g);
        ShowInfoTab(g);
        StartButton.IsEnabled = true;
        FavButton.IsEnabled = true;
        UpdateFavButton(_ud.IsFavorite(g.Name));
    }

    void UpdateFavButton(bool on)
    {
        FavButton.IsChecked = on;
        FavIcon.Text = on ? "\u2605" : "\u2606";
        FavButton.Background = on ? (Brush)FindResource("Hl") : (Brush)FindResource("Card");
        FavButton.Foreground = on ? (Brush)FindResource("HlInk") : (Brush)FindResource("Ink");
    }

    void UpdateStatus() => StatusBar.Text = Loc.I.F("ready", _all.Count, _owned, _build);

    /// <summary>Draws the chosen picture from the backgrounds folder behind everything.</summary>
    void ApplyBackground()
    {
        var brush = Backgrounds.MakeBrush(_s);
        BgImage.Fill = brush;
        BgDim.Opacity = brush == null ? 0 : _s.BgDim;
        Dots.Visibility = brush == null ? Visibility.Visible : Visibility.Collapsed;
    }

    async Task RecheckRomsAsync()
    {
        Overlay.Visibility = Visibility.Visible;
        OverlayText.Text = Loc.I["scanning"];
        OverlayDetail.Text = "";
        var dir = Snaps.MameDir; var list = _all;
        _owned = await Task.Run(() => RomScanner.MarkOwned(list, RomScanner.Scan(RomScanner.GetRomDirs(dir))));
        Overlay.Visibility = Visibility.Collapsed;
        RebuildTree();
        ApplyFilter();
        UpdateStatus();
    }

    // ================= launching =================

    void StartSelected() => StartSelected(false);

    void StartSelected(bool record)
    {
        var g = Selection.I.Current;
        if (g == null) return;
        try
        {
            string? inp = null;
            if (record)
            {
                inp = Recordings.NewFileName(g.Name, DateTime.Now);
                var meta = Recordings.LoadMeta();
                meta.Add(new Recording { File = inp, Game = g.Name, When = DateTime.Now, MameBuild = _build });
                Recordings.SaveMeta(meta);
            }
            var p = inp == null ? MameRunner.Launch(_s.MamePath, g.Name) : MameRunner.LaunchArgs(_s.MamePath, Recordings.RecordArgs(g.Name, inp));
            Video.Pause();
            StatusBar.Text = inp == null ? Loc.I.F("running", g.DisplayName) : Loc.I.F("recording", g.DisplayName);
            _ud.RecordPlay(g.Name, DateTime.Now);
            _ud.Save();
            ShowGame(g);
            p.Exited += (_, _) =>
            {
                int code = p.ExitCode;
                p.Dispose();
                Dispatcher.InvokeAsync(() =>
                {
                    StatusBar.Text = code != 0 ? Loc.I.F("launchFail", g.DisplayName) + $"  [{code}]"
                        : inp != null ? Loc.I.F("recSaved", inp) : Loc.I.F("exited", g.DisplayName);
                    RebuildTree();
                    if (_folder?.Key == "recent") ApplyFilter();
                    else ShowArt(Selection.I.Current);
                });
            };
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, Loc.I["mameFail"] + "\n\n" + ex.Message, "100 Won Arcade", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    void Start_Click(object sender, RoutedEventArgs e) => StartSelected();

    void GameList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        if (e.OriginalSource is DependencyObject d && ItemsControl.ContainerFromElement(GameList, d) is ListBoxItem) StartSelected();
    }

    void Card_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not GameInfo g) return;
        Select(g, false);
        _dragGame = g;
        _dragStart = e.GetPosition(this);
        if (e.ClickCount == 2) { _dragGame = null; StartSelected(); }
    }

    // ================= controls =================

    void GameList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress) return;
        ShowGame(GameList.SelectedItem as GameInfo);
    }

    void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (!_ready) return;
        _searchTimer.Stop();
        _searchTimer.Start();
    }

    void SourceChip_Checked(object sender, RoutedEventArgs e)
    {
        _s.OwnedOnly = OwnedChip.IsChecked == true;
        if (!_ready) return;
        RebuildTree();
        ApplyFilter();
    }

    void ParentsChip_Click(object sender, RoutedEventArgs e)
    {
        _s.ParentsOnly = ParentsChip.IsChecked == true;
        if (_ready) ApplyFilter();
    }

    void ViewList_Checked(object sender, RoutedEventArgs e)
    {
        _s.View = "list";
        ListPanel.Visibility = Visibility.Visible;
        CardList.Visibility = Visibility.Collapsed;
        RebuildCards();
        var g = Selection.I.Current;
        if (g != null) GameList.ScrollIntoView(g);
    }

    void ViewCard_Checked(object sender, RoutedEventArgs e)
    {
        _s.View = "card";
        ListPanel.Visibility = Visibility.Collapsed;
        CardList.Visibility = Visibility.Visible;
        RebuildCards();
    }

    void CardList_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        int per = Math.Max(2, (int)((CardList.ActualWidth - 30) / 216));
        if (per == _perRow) return;
        _perRow = per;
        RebuildCards();
    }

    void Swatch_Checked(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not string code) return;
        _s.Theme = code;
        Theme.Apply(code);
        if (!_ready) return;
        ApplyBackground();
        ShowGame(Selection.I.Current);
        if (CardList.Visibility == Visibility.Visible) CardList.Items.Refresh();
    }

    void UpdateLangLabel() =>
        LangLabel.Text = Strings.Languages.FirstOrDefault(l => l.Code == _s.Language).Label ?? "English";

    void LangButton_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = LangButton, Placement = PlacementMode.Bottom };
        foreach (var (code, label) in Strings.Languages)
        {
            var c = code;
            menu.Items.Add(Item(label, () => SetLanguage(c), c == _s.Language));
        }
        menu.IsOpen = true;
    }

    void SetLanguage(string code)
    {
        _s.Language = code;
        Loc.I.Lang = code;
        UpdateLangLabel();
        BuildArtTabs();
        BuildInfoTabs();
        if (!_ready) return;
        ApplyNames();
        RebuildTree();
        ApplyFilter();
        UpdateStatus();
    }

    void Gear_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = GearButton, Placement = PlacementMode.Bottom };
        menu.Items.Add(Item(Loc.I["bgMenu"], () =>
        {
            new BackgroundWindow(_s, ApplyBackground) { Owner = this }.ShowDialog();
            Storage.SaveSettings(_s);
        }));
        menu.Items.Add(Item(Loc.I["rescan"], async () => await RecheckRomsAsync()));
        menu.Items.Add(Item(Loc.I["auditAll"], async () => await AuditAsync(_all.Where(x => x.Owned).ToList())));
        menu.Items.Add(Item(Loc.I["recMenu"], () =>
            new RecordingsWindow(_s.MamePath, n => _all.FirstOrDefault(x => x.Name == n)?.DisplayName ?? n, _all.Select(x => x.Name).ToHashSet()) { Owner = this }.ShowDialog()));
        menu.Items.Add(Item(Loc.I["mImport"], ImportFolders));
        menu.Items.Add(Item(Loc.I.F("mImportNames", LangLabel.Text), ImportNames));
        menu.Items.Add(Item(Loc.I["mArtRoot"], ChooseArtRoot));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item(Loc.I["rebuild"], async () => { Storage.ClearCache(); await LoadGamesAsync(true); }));
        menu.Items.Add(Item(Loc.I["settings"], async () => { if (RunSetup()) await LoadGamesAsync(true); }));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item(Loc.I[_s.CheckUpdates ? "updOn" : "updOff"], () =>
        {
            _s.CheckUpdates = !_s.CheckUpdates;
            if (!_s.CheckUpdates) UpdateBanner.Visibility = Visibility.Collapsed;
        }, _s.CheckUpdates));
        menu.IsOpen = true;
    }

    void Screen_SizeChanged(object sender, SizeChangedEventArgs e) =>
        Screen.Clip = new RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height), 12, 12);

    void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.D && Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (Selection.I.Current is GameInfo g) ToggleFavorite(g);
            e.Handled = true;
        }
        else if (e.Key == Key.R && Keyboard.Modifiers == ModifierKeys.Control)
        {
            Random_Click(this, new RoutedEventArgs());
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && SearchBox.IsKeyboardFocused)
        {
            SearchBox.Text = "";
            e.Handled = true;
        }
        else if (e.Key == Key.Down && SearchBox.IsKeyboardFocused && ListPanel.Visibility == Visibility.Visible)
        {
            var item = GameList.ItemContainerGenerator.ContainerFromItem(GameList.SelectedItem) as ListBoxItem;
            if (item != null) item.Focus(); else GameList.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && !FolderTree.IsKeyboardFocusWithin && Overlay.Visibility != Visibility.Visible)
        {
            StartSelected();
            e.Handled = true;
        }
    }

    // ================= stage 3: artwork, video, info, names =================

    static readonly string[] ArtOrder = new[] { "video" }.Concat(Artwork.Types).ToArray();
    static readonly string[] InfoOrder = { "info", "history", "cmd", "story" };

    void BuildArtTabs()
    {
        ArtTabs.Children.Clear();
        foreach (var t in ArtOrder)
        {
            var type = t;
            var chip = new RadioButton { Style = (Style)FindResource("MiniChip"), GroupName = "art", Content = Loc.I["art_" + type], IsChecked = type == _s.ArtType };
            chip.Checked += (_, _) => { _s.ArtType = type; ShowArt(Selection.I.Current); };
            ArtTabs.Children.Add(chip);
        }
    }

    void BuildInfoTabs()
    {
        InfoTabs.Children.Clear();
        foreach (var t in InfoOrder)
        {
            var tab = t;
            var chip = new RadioButton { Style = (Style)FindResource("MiniChip"), GroupName = "info", Content = Loc.I["tab_" + tab], IsChecked = tab == _s.InfoTab };
            chip.Checked += (_, _) => { _s.InfoTab = tab; ShowInfoTab(Selection.I.Current); };
            InfoTabs.Children.Add(chip);
        }
    }

    /// <summary>Shows the chosen art type on the CRT. "Video" falls back to the snapshot when there is no mp4.</summary>
    void ShowArt(GameInfo? g)
    {
        Video.Stop();
        Video.Source = null;
        Video.Visibility = Visibility.Collapsed;
        if (g == null)
        {
            SnapImage.Source = null;
            NoSignal.Visibility = Visibility.Visible;
            return;
        }
        var type = _s.ArtType;
        if (type == "video")
        {
            var path = Artwork.Video(g);
            SnapImage.Source = Pictures.FromBytes(Artwork.Image(g, "snap"), 720);   // shown until the video starts
            if (path != null)
            {
                Video.Source = new Uri(path);
                Video.Visibility = Visibility.Visible;
                Video.Play();
                NoSignal.Visibility = Visibility.Collapsed;
                return;
            }
            NoSignal.Visibility = SnapImage.Source == null ? Visibility.Visible : Visibility.Collapsed;
            return;
        }
        var img = Pictures.FromBytes(Artwork.Image(g, type), 720);
        SnapImage.Source = img;
        NoSignal.Visibility = img == null ? Visibility.Visible : Visibility.Collapsed;
    }

    void Video_MediaEnded(object sender, RoutedEventArgs e)
    {
        Video.Position = TimeSpan.Zero;
        Video.Play();
    }

    void Video_MediaFailed(object? sender, ExceptionRoutedEventArgs e) => Video.Visibility = Visibility.Collapsed;

    void ShowInfoTab(GameInfo? g)
    {
        var tab = _s.InfoTab;
        if (tab == "info" || g == null)
        {
            InfoMain.Visibility = Visibility.Visible;
            InfoScroll.Visibility = Visibility.Collapsed;
            return;
        }
        InfoMain.Visibility = Visibility.Collapsed;
        InfoScroll.Visibility = Visibility.Visible;
        var (map, file) = tab switch
        {
            "history" => (_info.History, "history.dat / history.xml"),
            "cmd" => (_info.Commands, "command.dat"),
            _ => (_info.Story, "story.dat"),
        };
        var text = tab == "history" ? _info.HistoryFor(g, Loc.I.Lang) : tab == "cmd" ? _info.CommandsFor(g, Loc.I.Lang) : InfoTexts.For(map, g);
        if (text != null && tab == "cmd") text = DatFile.PrettyCommand(text);
        InfoBody.Text = text ?? Loc.I.F("noText", file);
        InfoBody.FontFamily = new FontFamily(tab == "history" || text == null
            ? "Segoe UI, Malgun Gothic, Yu Gothic UI, Microsoft YaHei UI"
            : "Consolas, Segoe UI Symbol, Malgun Gothic, MS Gothic");
        InfoBody.TextWrapping = tab == "history" || text == null ? TextWrapping.Wrap : TextWrapping.NoWrap;
        InfoScroll.ScrollToHome();
    }

    void ApplyNames()
    {
        var lang = Loc.I.Lang;
        if (!_names.TryGetValue(lang, out var table)) _names[lang] = table = NameTable.Load(lang);
        NameTable.Apply(_all, table.Count > 0 ? table : null);
    }

    void ImportNames()
    {
        var dlg = new OpenFileDialog
        {
            Filter = "M+GUI / name lists (*.mmo;*.txt;*.lst;*.ini;*.dat)|*.mmo;*.txt;*.lst;*.ini;*.dat|*.*|*.*",
            Title = Loc.I.F("mImportNames", LangLabel.Text),
            Multiselect = true,
        };
        if (dlg.ShowDialog(this) != true) return;
        int n = 0;
        foreach (var file in dlg.FileNames)
        {
            try { n += NameTable.Import(Loc.I.Lang, file, _all); }
            catch (Exception ex) { MessageBox.Show(this, Path.GetFileName(file) + "\n" + ex.Message, "100 Won Arcade"); }
        }
        MessageBox.Show(this, n > 0 ? Loc.I.F("namesImported", n) : Loc.I["namesNone"], "100 Won Arcade");
        if (n == 0) return;
        _names.Remove(Loc.I.Lang);
        ApplyNames();
        RebuildTree();
        ApplyFilter();
    }

    async void ChooseArtRoot()
    {
        var dlg = new OpenFolderDialog { Title = Loc.I["mArtRoot"] };
        if (Directory.Exists(_s.ArtRoot)) dlg.InitialDirectory = _s.ArtRoot;
        if (dlg.ShowDialog(this) != true) return;
        _s.ArtRoot = dlg.FolderName;
        Artwork.ExtraRoot = _s.ArtRoot;
        Storage.SaveSettings(_s);
        var dir = Snaps.MameDir;
        _info = await Task.Run(() => InfoTexts.Load(dir));
        if (CardList.Visibility == Visibility.Visible) CardList.Items.Refresh();
        ShowGame(Selection.I.Current);
        StatusBar.Text = Loc.I.F("artRootSet", _s.ArtRoot);
    }

    // ================= stage 4: random, ROM check, START menu, updates =================

    void Random_Click(object sender, RoutedEventArgs e)
    {
        if (_view.Count == 0 || _slotTimer != null) return;
        var pick = _view[_rng.Next(_view.Count)];
        if (!SystemParameters.ClientAreaAnimation)
        {
            Select(pick, true);
            return;
        }
        // slot machine: titles flicker on the CRT, then stop on the pick
        int ticks = 0;
        Video.Pause();
        SnapImage.Visibility = Visibility.Hidden;
        NoSignal.Visibility = Visibility.Collapsed;
        SlotText.Visibility = Visibility.Visible;
        _slotTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(55) };
        _slotTimer.Tick += (_, _) =>
        {
            ticks++;
            if (ticks < 18)
            {
                SlotText.Text = _view[_rng.Next(_view.Count)].DisplayName;
                return;
            }
            _slotTimer!.Stop();
            _slotTimer = null;
            SlotText.Visibility = Visibility.Collapsed;
            SnapImage.Visibility = Visibility.Visible;
            Select(pick, true);
        };
        _slotTimer.Start();
    }

    void StartMenu_Click(object sender, RoutedEventArgs e)
    {
        if (Selection.I.Current == null) return;
        var menu = new ContextMenu { PlacementTarget = StartMenuButton, Placement = PlacementMode.Top };
        menu.Items.Add(Item(Loc.I["playStart"], () => StartSelected(false)));
        menu.Items.Add(Item(Loc.I["recStart"], () => StartSelected(true)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item(Loc.I["recMenu"], () =>
            new RecordingsWindow(_s.MamePath, n => _all.FirstOrDefault(x => x.Name == n)?.DisplayName ?? n, _all.Select(x => x.Name).ToHashSet()) { Owner = this }.ShowDialog()));
        menu.IsOpen = true;
    }

    /// <summary>Runs "mame -verifyroms" for each game, 4 at a time, with a stop button.</summary>
    async Task AuditAsync(List<GameInfo> games)
    {
        if (games.Count == 0 || _auditCts != null) return;
        _auditCts = new CancellationTokenSource();
        var ct = _auditCts.Token;
        AuditStopButton.Visibility = Visibility.Visible;
        int done = 0, ok = 0, bad = 0;
        StatusBar.Text = Loc.I.F("auditing", 0, games.Count);
        var exe = _s.MamePath;
        using var gate = new SemaphoreSlim(Math.Clamp(Environment.ProcessorCount / 2, 2, 4));
        var tasks = games.Select(async g =>
        {
            await gate.WaitAsync(ct);
            try
            {
                var output = await MameRunner.VerifyAsync(exe, g.Name, ct);
                var r = RomAudit.Parse(output, g.Name);
                lock (_audit) _audit.Results[g.Name] = r;
                g.Audit = r.Status;
                if (r.Status == "good") Interlocked.Increment(ref ok); else Interlocked.Increment(ref bad);
            }
            catch (OperationCanceledException) { }
            catch (Exception) { }
            finally
            {
                gate.Release();
                int n = Interlocked.Increment(ref done);
                _ = Dispatcher.InvokeAsync(() => { if (_auditCts != null) StatusBar.Text = Loc.I.F("auditing", n, games.Count); });
            }
        }).ToList();
        try { await Task.WhenAll(tasks); } catch (OperationCanceledException) { }
        _audit.Save();
        _auditCts.Dispose();
        _auditCts = null;
        AuditStopButton.Visibility = Visibility.Collapsed;
        RebuildTree();
        ApplyFilter();
        StatusBar.Text = Loc.I.F("auditDone", ok, bad);
    }

    void AuditStop_Click(object sender, RoutedEventArgs e) => _auditCts?.Cancel();

    /// <summary>Once a day: is there a newer release on GitHub?</summary>
    async Task CheckForUpdateAsync()
    {
        if (!_s.CheckUpdates || (DateTime.Now - _s.LastUpdateCheck).TotalHours < 20) return;
        try
        {
            var latest = await UpdateCheck.LatestAsync();
            _s.LastUpdateCheck = DateTime.Now;
            Storage.SaveSettings(_s);
            var current = typeof(App).Assembly.GetName().Version ?? new Version(0, 0, 0);
            if (latest is not { } l || !UpdateCheck.IsNewer(l.Tag, current) || l.Tag == _s.SkippedVersion) return;
            _updateTag = l.Tag;
            _updateUrl = l.Url;
            UpdateText.Text = Loc.I.F("updateAvail", l.Tag);
            UpdateBanner.Visibility = Visibility.Visible;
        }
        catch (Exception) { }   // offline or GitHub busy: try again next time
    }

    void UpdateGet_Click(object sender, RoutedEventArgs e)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(_updateUrl) { UseShellExecute = true }); } catch (Exception) { }
    }

    void UpdateLater_Click(object sender, RoutedEventArgs e)
    {
        _s.SkippedVersion = _updateTag;
        UpdateBanner.Visibility = Visibility.Collapsed;
    }

    void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _auditCts?.Cancel();
        Video.Close();
        Storage.SaveSettings(_s);
        _ud.Save();
    }
}
