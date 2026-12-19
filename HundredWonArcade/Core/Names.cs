using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;

namespace HundredWonArcade.Core;

/// <summary>
/// Translated game titles (and maker names) per language.
/// Stored as %LOCALAPPDATA%\100WonArcade\names_ko.txt: one "rom&lt;TAB&gt;title&lt;TAB&gt;maker" per line.
/// Also read from a "lang" folder next to the launcher.
/// </summary>
public sealed class NameTable
{
    public Dictionary<string, string> Titles { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Makers { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>English maker name -> translated (from manufact.mmo).</summary>
    public Dictionary<string, string> MakerNames { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>English catver category -> translated (from Category.mmo), e.g. "Fighter / Versus".</summary>
    public Dictionary<string, string> Categories { get; } = new(StringComparer.OrdinalIgnoreCase);
    public int Count => Titles.Count + MakerNames.Count + Categories.Count;

    /// <summary>"Capcom / Mitchell" -> "캡콤 / 미첼"; unknown parts stay as they are.</summary>
    public string TranslateMaker(string english)
    {
        if (english.Length == 0) return english;
        if (MakerNames.TryGetValue(english, out var t)) return t;
        int paren = english.IndexOf(" (", StringComparison.Ordinal);
        string head = paren > 0 ? english.Substring(0, paren) : english, tail = paren > 0 ? english.Substring(paren) : "";
        var parts = head.Split(" / ").Select(x => MakerNames.TryGetValue(x.Trim(), out var y) ? y : x.Trim());
        return string.Join(" / ", parts) + tail;
    }

    /// <summary>Category label: whole path first ("Fighter / Versus"), then the single part.</summary>
    public string TranslateCategory(string path, bool lastPartOnly)
    {
        if (Categories.TryGetValue(path, out var t))
        {
            if (!lastPartOnly) return t;
            int i = t.LastIndexOf(" / ", StringComparison.Ordinal);
            return i < 0 ? t : t.Substring(i + 3);
        }
        var last = lastPartOnly && path.Contains(" / ") ? path.Substring(path.LastIndexOf(" / ", StringComparison.Ordinal) + 3) : path;
        if (Categories.TryGetValue(last, out var l)) return l;
        if (!path.Contains(" / "))
        {
            // a main genre on its own: take it from any "Main / Sub" entry ("Shooter / Flying" -> "슈팅 / 비행" -> "슈팅")
            foreach (var kv in Categories)
                if (kv.Key.StartsWith(path + " / ", StringComparison.OrdinalIgnoreCase) && kv.Value.Contains(" / "))
                    return kv.Value.Substring(0, kv.Value.IndexOf(" / ", StringComparison.Ordinal));
        }
        return last;
    }

    static bool LooksLikeRom(string s) => s.Length is > 0 and <= 40 && s.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');

    /// <summary>
    /// Understands several layouts so old lists can be imported as they are:
    ///   rom TAB title [TAB maker ...]    (and M+GUI / MAME Plus style lists with the English title in between)
    ///   rom=title
    ///   $rom  (title on the next line)
    /// </summary>
    public static NameTable Parse(string text)
    {
        var t = new NameTable();
        string? pending = null;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith("//") || trimmed.StartsWith("#") || trimmed.StartsWith(";")) continue;

            if (pending != null)
            {
                if (!trimmed.StartsWith("$")) { t.Titles[pending] = trimmed; pending = null; continue; }
                pending = null;
            }
            if (trimmed.StartsWith("$") && LooksLikeRom(trimmed.Substring(1)))
            {
                pending = trimmed.Substring(1);
                continue;
            }
            if (line.StartsWith("@maker\t") || line.StartsWith("@category\t"))
            {
                var f = line.Split('\t');
                if (f.Length >= 3 && f[1].Length > 0 && f[2].Length > 0)
                    (f[0] == "@maker" ? t.MakerNames : t.Categories)[f[1].Trim()] = f[2].Trim();
                continue;
            }
            if (line.Contains('\t'))
            {
                var f = line.Split('\t').Select(x => x.Trim()).ToArray();
                if (!LooksLikeRom(f[0]) || f.Length < 2 || f[1].Length == 0) continue;
                // rom, title, maker  — or rom, english title, translated title, translated maker
                if (f.Length >= 4 && IsMostlyAscii(f[1]) && !IsMostlyAscii(f[2]))
                {
                    t.Titles[f[0]] = f[2];
                    if (f[3].Length > 0) t.Makers[f[0]] = f[3];
                }
                else
                {
                    t.Titles[f[0]] = f[1];
                    if (f.Length >= 3 && f[2].Length > 0) t.Makers[f[0]] = f[2];
                }
                continue;
            }
            int eq = line.IndexOf('=');
            if (eq > 0 && LooksLikeRom(line.Substring(0, eq).Trim()))
            {
                var title = line.Substring(eq + 1).Trim();
                if (title.Length > 0) t.Titles[line.Substring(0, eq).Trim()] = title;
            }
        }
        return t;
    }

    static bool IsMostlyAscii(string s) => s.Length == 0 || s.Count(c => c < 128) * 10 >= s.Length * 9;

    public void Merge(NameTable other)
    {
        foreach (var kv in other.Titles) Titles[kv.Key] = kv.Value;
        foreach (var kv in other.Makers) Makers[kv.Key] = kv.Value;
        foreach (var kv in other.MakerNames) MakerNames[kv.Key] = kv.Value;
        foreach (var kv in other.Categories) Categories[kv.Key] = kv.Value;
    }

    // ---------- M+GUI .mmo lists (keyed by English text, not by ROM name) ----------

    static string Norm(string s) => new string(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    static string Head(string s) { int i = s.IndexOf(" (", StringComparison.Ordinal); return i < 0 ? s : s.Substring(0, i); }
    static string Tail(string s) { int i = s.IndexOf(" (", StringComparison.Ordinal); return i < 0 ? "" : s.Substring(i); }

    /// <summary>
    /// Matches old English titles (e.g. from MAME Plus 0.168) to today's games:
    /// exact title, then the same title ignoring spaces / punctuation, then the same main title
    /// (the set label in brackets is kept in English, e.g. "스트리트 파이터 II (World 910522)").
    /// </summary>
    public static NameTable FromTitlePairs(IEnumerable<(string English, string Translated)> pairs, IEnumerable<GameInfo> games)
    {
        var exact = new Dictionary<string, string>(StringComparer.Ordinal);
        var norm = new Dictionary<string, string>(StringComparer.Ordinal);
        var head = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (en, tr) in pairs)
        {
            if (en.Length == 0 || tr.Length == 0) continue;
            exact.TryAdd(en, tr);
            norm.TryAdd(Norm(en), tr);
            var h = Norm(Head(en));
            var trHead = Head(tr);
            if (h.Length > 0 && trHead.Length > 0 && !head.ContainsKey(h)) head[h] = trHead;
        }
        var t = new NameTable();
        foreach (var g in games)
        {
            if (exact.TryGetValue(g.Description, out var a)) t.Titles[g.Name] = a;
            else if (norm.TryGetValue(Norm(g.Description), out var b)) t.Titles[g.Name] = b;
            else if (head.TryGetValue(Norm(Head(g.Description)), out var c)) t.Titles[g.Name] = c + Tail(g.Description);
        }
        return t;
    }

    /// <summary>Reads one file chosen by the user: .mmo (titles, makers or categories, told apart by file name) or a text list.</summary>
    public static NameTable ReadAny(string path, IEnumerable<GameInfo> games)
    {
        var bytes = File.ReadAllBytes(path);
        if (MmoFile.LooksLikeMmo(bytes) && path.EndsWith(".mmo", StringComparison.OrdinalIgnoreCase))
        {
            var pairs = MmoFile.Read(bytes);
            var file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            var t = new NameTable();
            if (file.Contains("manufact") || file.Contains("maker"))
            {
                foreach (var (en, tr) in pairs) if (en.Length > 0 && tr.Length > 0) t.MakerNames[en] = tr;
            }
            else if (file.Contains("categ") || file.Contains("genre"))
            {
                foreach (var (en, tr) in pairs) if (en.Length > 0 && tr.Length > 0) t.Categories[en.Replace("*Mature*", "").Trim()] = tr.Replace("*성인*", "").Trim();
            }
            else return FromTitlePairs(pairs, games);
            return t;
        }
        return Parse(IniText.Read(path));
    }

    public string ToText()
    {
        var sb = new StringBuilder();
        foreach (var kv in Titles.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
            sb.Append(kv.Key).Append('\t').Append(kv.Value).Append('\t').Append(Makers.TryGetValue(kv.Key, out var m) ? m : "").Append('\n');
        foreach (var kv in MakerNames.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
            sb.Append("@maker\t").Append(kv.Key).Append('\t').Append(kv.Value).Append('\n');
        foreach (var kv in Categories.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
            sb.Append("@category\t").Append(kv.Key).Append('\t').Append(kv.Value).Append('\n');
        return sb.ToString();
    }

    // ---------- per-language storage ----------

    static string UserFile(string lang) => Path.Combine(Storage.AppDir, $"names_{lang}.txt");

    public static NameTable Load(string lang)
    {
        var t = new NameTable();
        foreach (var f in new[] { Path.Combine(AppContext.BaseDirectory, "lang", lang + ".txt"), UserFile(lang) })
        {
            try { if (File.Exists(f)) t.Merge(Parse(IniText.Read(f))); } catch (Exception) { }
        }
        return t;
    }

    /// <summary>Adds an imported list to this language's saved names. Returns how many titles it brought.</summary>
    public static int Import(string lang, string path, IEnumerable<GameInfo>? games = null)
    {
        var incoming = ReadAny(path, games ?? Enumerable.Empty<GameInfo>());
        var mine = new NameTable();
        try { if (File.Exists(UserFile(lang))) mine = Parse(IniText.Read(UserFile(lang))); } catch (Exception) { }
        mine.Merge(incoming);
        File.WriteAllText(UserFile(lang), mine.ToText(), new UTF8Encoding(true));
        return incoming.Count;
    }

    /// <summary>Sets DisplayName / DisplayMaker on every game for the chosen language.</summary>
    public static void Apply(IEnumerable<GameInfo> games, NameTable? table)
    {
        foreach (var g in games)
        {
            string? title = null, maker = null;
            if (table != null)
            {
                if (!table.Titles.TryGetValue(g.Name, out title) && g.IsClone && table.Titles.TryGetValue(g.CloneOf, out var parent))
                    title = parent + Suffix(g.Description);
                if (!table.Makers.TryGetValue(g.Name, out maker) && table.MakerNames.Count > 0) maker = table.TranslateMaker(g.Manufacturer);
            }
            g.DisplayName = title ?? g.Description;
            g.DisplayMaker = maker ?? g.Manufacturer;
        }
    }

    /// <summary>"Street Fighter II (World 910522)" -> " (World 910522)" so clones keep their set label.</summary>
    static string Suffix(string description)
    {
        int i = description.IndexOf(" (", StringComparison.Ordinal);
        return i < 0 ? "" : description.Substring(i);
    }
}
