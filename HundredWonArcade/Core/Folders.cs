using System.ComponentModel;
using System.Linq;
using System.Collections.Generic;

namespace HundredWonArcade.Core;

/// <summary>One entry of the left folder tree.</summary>
public sealed class FolderNode : INotifyPropertyChanged
{
    public string Key { get; init; } = "";
    public string Label { get; set; } = "";
    public int Count { get; set; }
    /// <summary>Games in this folder; null means "every game".</summary>
    public List<GameInfo>? Members { get; set; }
    public List<FolderNode> Children { get; } = new();
    /// <summary>Keep the folder's own order instead of sorting by name (recently played).</summary>
    public bool KeepOrder { get; init; }
    /// <summary>Full user-folder name for nodes under "My folders" (e.g. "1.Custom / Shooting").</summary>
    public string? UserPath { get; init; }
    /// <summary>True when UserPath is a real saved folder (not just a parent made from "a / b").</summary>
    public bool IsRealUserFolder { get; set; }
    public bool IsUserRoot { get; init; }

    bool _expanded, _selected;
    public bool IsExpanded { get => _expanded; set { _expanded = value; Raise(nameof(IsExpanded)); } }
    public bool IsSelected { get => _selected; set { _selected = value; Raise(nameof(IsSelected)); } }

    public IEnumerable<FolderNode> SelfAndDescendants()
    {
        yield return this;
        foreach (var c in Children)
            foreach (var d in c.SelfAndDescendants()) yield return d;
    }

    void Raise(string n) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    public event PropertyChangedEventHandler? PropertyChanged;
}

public static class FolderBuilder
{
    public static string MakerOf(GameInfo g)
    {
        var m = g.Manufacturer;
        int p = m.IndexOf(" (", StringComparison.Ordinal);
        if (p > 0) m = m.Substring(0, p);
        int s = m.IndexOf(" / ", StringComparison.Ordinal);
        if (s > 0) m = m.Substring(0, s);
        m = m.Trim().TrimEnd('?').Trim();
        return m.Length == 0 ? "?" : m;
    }

    public static List<FolderNode> Build(IReadOnlyList<GameInfo> all, UserData ud, IReadOnlyDictionary<string, string>? catver, string lang, bool ownedOnly, NameTable? names = null)
    {
        string T(string key) => Strings.Get(lang, key);
        int Cnt(IEnumerable<GameInfo> m) => ownedOnly ? m.Count(g => g.Owned) : m.Count();
        var byName = new Dictionary<string, GameInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var g in all) byName[g.Name] = g;
        List<GameInfo> Lookup(IEnumerable<string> names) => names.Select(n => byName.TryGetValue(n, out var g) ? g : null).Where(g => g != null).Cast<GameInfo>().ToList();

        FolderNode Leaf(string key, string label, List<GameInfo> members, bool keepOrder = false) =>
            new() { Key = key, Label = label, Members = members, Count = Cnt(members), KeepOrder = keepOrder };

        FolderNode Group(string key, string label, IEnumerable<IGrouping<string, GameInfo>> groups, Func<string, string>? name = null, Func<IGrouping<string, GameInfo>, string>? sortKey = null)
        {
            var node = new FolderNode { Key = key, Label = label };
            var members = new List<GameInfo>();
            foreach (var gr in sortKey == null ? groups.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase) : groups.OrderBy(sortKey, StringComparer.Ordinal))
            {
                var list = gr.ToList();
                members.AddRange(list);
                var child = Leaf(key + "/" + gr.Key, name?.Invoke(gr.Key) ?? gr.Key, list);
                if (child.Count > 0) node.Children.Add(child);
            }
            node.Members = members;
            node.Count = Cnt(members);
            return node;
        }

        var roots = new List<FolderNode>();

        // ★ Favourites and recently played
        roots.Add(Leaf("fav", "★ " + T("fFav"), Lookup(ud.Favorites)));
        roots.Add(Leaf("recent", T("fRecent"), Lookup(ud.Plays.OrderByDescending(p => p.Value.Last).Take(50).Select(p => p.Key)), keepOrder: true));

        // Genre from catver.ini: Main -> Sub
        if (catver == null || catver.Count == 0)
        {
            roots.Add(new FolderNode { Key = "genre", Label = T("fGenre") + " · " + T("fNoCatver"), Members = new List<GameInfo>() });
        }
        else
        {
            var genre = new FolderNode { Key = "genre", Label = T("fGenre") };
            var withCat = all.Where(g => catver.ContainsKey(g.Name)).ToList();
            foreach (var main in withCat.GroupBy(g => catver[g.Name].Split(" / ")[0].Trim()).OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            {
                var subs = main.GroupBy(g => { var c = catver[g.Name]; int i = c.IndexOf(" / ", StringComparison.Ordinal); return i < 0 ? "" : c.Substring(i + 3).Trim(); });
                var mainKey = main.Key;
                var mainNode = Group("genre/" + main.Key, names?.TranslateCategory(main.Key, false) ?? main.Key, subs.Where(s => s.Key.Length > 0),
                    sub => names?.TranslateCategory(mainKey + " / " + sub, true) ?? sub);
                mainNode.Members = main.ToList();
                mainNode.Count = Cnt(mainNode.Members);
                if (mainNode.Count > 0) genre.Children.Add(mainNode);
            }
            genre.Members = withCat;
            genre.Count = Cnt(withCat);
            roots.Add(genre);
        }

        // Manufacturer: makers with 5+ games get their own folder, the rest go to "Other"
        var makers = all.GroupBy(MakerOf).ToList();
        var bigMakers = makers.Where(m => m.Count() >= 5);
        var maker = Group("maker", T("fMaker"), bigMakers, m => names != null && names.MakerNames.Count > 0 ? names.TranslateMaker(m) : m);
        var small = makers.Where(m => m.Count() < 5).SelectMany(m => m).ToList();
        if (small.Count > 0)
        {
            var other = Leaf("maker/~other", T("fOther"), small);
            if (other.Count > 0) maker.Children.Add(other);
        }
        maker.Members = all.ToList();
        maker.Count = Cnt(all);
        roots.Add(maker);

        // Year: decades -> years
        var year = new FolderNode { Key = "year", Label = T("fYear") };
        foreach (var dec in all.GroupBy(g => g.Year.Length >= 3 && char.IsDigit(g.Year[0]) && char.IsDigit(g.Year[1]) && char.IsDigit(g.Year[2]) ? g.Year.Substring(0, 3) + "0" : "?").OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            FolderNode decNode;
            if (dec.Key == "?") decNode = Leaf("year/?", T("fYearUnknown"), dec.ToList());
            else
            {
                decNode = Group("year/" + dec.Key, Strings.Format(lang, "fDecade", dec.Key), dec.GroupBy(g => g.Year));
            }
            if (decNode.Count > 0) year.Children.Add(decNode);
        }
        year.Members = all.ToList();
        year.Count = Cnt(all);
        roots.Add(year);

        // Players
        roots.Add(Group("players", T("fPlayers"),
            all.Where(g => g.Players > 0).GroupBy(g => g.Players >= 4 ? "4+" : g.Players.ToString()),
            k => Strings.Format(lang, "players", k)));

        // Screen orientation
        var orient = new FolderNode { Key = "orient", Label = T("fOrient") };
        var horiz = Leaf("orient/h", T("fHoriz"), all.Where(g => !g.IsVertical).ToList());
        var vert = Leaf("orient/v", T("fVert"), all.Where(g => g.IsVertical).ToList());
        if (horiz.Count > 0) orient.Children.Add(horiz);
        if (vert.Count > 0) orient.Children.Add(vert);
        orient.Members = all.ToList();
        orient.Count = Cnt(all);
        roots.Add(orient);

        // Controls
        roots.Add(Group("ctl", T("fControls"), all.GroupBy(g => g.Controls.Length == 0 ? "buttons" : g.Controls),
            k => { var t = Strings.Get(lang, "ctl_" + k); return t == "ctl_" + k ? k : t; }));

        // My folders ("a / b" names nest)
        var my = new FolderNode { Key = "my", Label = T("fMy"), IsUserRoot = true, IsExpanded = true };
        var nodes = new Dictionary<string, FolderNode>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, games) in ud.Folders)
        {
            var parts = name.Split(" / ");
            var parent = my;
            for (int i = 0; i < parts.Length; i++)
            {
                var path = string.Join(" / ", parts.Take(i + 1));
                if (!nodes.TryGetValue(path, out var n))
                {
                    n = new FolderNode { Key = "my/" + path, Label = parts[i], UserPath = path, Members = new List<GameInfo>() };
                    nodes[path] = n;
                    parent.Children.Add(n);
                }
                parent = n;
            }
            parent.IsRealUserFolder = true;
            parent.Members = Lookup(games);
        }
        // a parent folder also shows everything inside its sub-folders
        List<GameInfo> Union(FolderNode n)
        {
            var set = new HashSet<GameInfo>(n.Members ?? new List<GameInfo>());
            foreach (var c in n.Children) set.UnionWith(Union(c));
            n.Members = set.ToList();
            n.Count = Cnt(n.Members);
            return n.Members;
        }
        Union(my);
        roots.Add(my);

        return roots;
    }
}
