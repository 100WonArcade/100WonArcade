using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Xml;

namespace HundredWonArcade.Core;

/// <summary>
/// Reads the classic MAME "dat" text files:
///   $info=game1,game2,
///   $bio | $cmd | $story | $mame
///   ...text...
///   $end
/// history.xml (newer Arcade-History format) is read too.
/// </summary>
public static class DatFile
{
    public static Dictionary<string, string> Parse(string text, string tag)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var names = new List<string>();
        StringBuilder? body = null;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (body == null)
            {
                if (line.StartsWith("$info=", StringComparison.OrdinalIgnoreCase))
                {
                    names = line.Substring(6).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
                }
                else if (line.Trim().Equals("$" + tag, StringComparison.OrdinalIgnoreCase) && names.Count > 0)
                {
                    body = new StringBuilder();
                }
                continue;
            }
            if (line.Trim().Equals("$end", StringComparison.OrdinalIgnoreCase))
            {
                var t = body.ToString().Trim('\n', '\r', ' ');
                foreach (var n in names)
                    map[n] = map.TryGetValue(n, out var old) && old.Length > 0 ? old + "\n\n" + t : t;
                body = null;   // names stay: command.dat has several $cmd blocks per $info
                continue;
            }
            body.Append(line).Append('\n');
        }
        return map;
    }

    /// <summary>Arcade-History's history.xml: &lt;entry&gt;&lt;systems&gt;&lt;system name=.../&gt;&lt;/systems&gt;&lt;text&gt;...&lt;/text&gt;&lt;/entry&gt;</summary>
    public static Dictionary<string, string> ParseHistoryXml(Stream s)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var r = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, IgnoreWhitespace = true });
        var names = new List<string>();
        while (r.Read())
        {
            if (r.NodeType != XmlNodeType.Element) continue;
            if (r.Name == "entry") names.Clear();
            else if (r.Name == "system")
            {
                var n = r.GetAttribute("name");
                if (!string.IsNullOrEmpty(n)) names.Add(n);
            }
            else if (r.Name == "text")
            {
                var t = r.ReadElementContentAsString().Trim();
                foreach (var n in names) map[n] = t;
            }
        }
        return map;
    }

    /// <summary>command.dat button codes to symbols that read well on screen.</summary>
    static readonly (string Code, string Symbol)[] CommandCodes =
    {
        ("_1", "↙"), ("_2", "↓"), ("_3", "↘"), ("_4", "←"), ("_5", "•"), ("_6", "→"), ("_7", "↖"), ("_8", "↑"), ("_9", "↗"),
        ("_A", "Ⓐ"), ("_B", "Ⓑ"), ("_C", "Ⓒ"), ("_D", "Ⓓ"), ("_E", "Ⓔ"), ("_F", "Ⓕ"),
        ("_P", "Ⓟ"), ("_K", "Ⓚ"), ("_S", "Ⓢ"), ("_G", "Ⓖ"),
        ("_+", "+"), ("_.", "…"), ("_N", "(N)"),
        ("_a", "①"), ("_b", "②"), ("_c", "③"), ("_d", "④"), ("_e", "⑤"), ("_f", "⑥"), ("_g", "⑦"), ("_h", "⑧"), ("_i", "⑨"), ("_j", "⑩"),
        ("_H", "Ⓗ"), ("_Z", "Ⓩ"), ("_L", "Ⓛ"), ("_M", "Ⓜ"), ("_O", "Ⓞ"), ("_Q", "Ⓠ"), ("_R", "Ⓡ"), ("__", "_"),
        ("_)", "○"), ("_(", "●"), ("_@", "◎"), ("_*", "☆"), ("_&", "★"), ("_%", "△"), ("_$", "▲"), ("_#", "□"), ("_]", "■"), ("_[", "▽"), ("_{", "▼"), ("_}", "◇"), ("_<", "◆"), ("_>", "▷"), ("_?", "▶"),
        ("^1", "↙"), ("^2", "↓"), ("^3", "↘"), ("^4", "←"), ("^6", "→"), ("^7", "↖"), ("^8", "↑"), ("^9", "↗"),
    };

    public static string PrettyCommand(string text)
    {
        var sb = new StringBuilder(text);
        foreach (var (code, sym) in CommandCodes) sb.Replace(code, sym);
        return sb.ToString();
    }
}

/// <summary>All the info texts found next to MAME, keyed by game name.</summary>
public sealed class InfoTexts
{
    public Dictionary<string, string> History { get; private set; } = new();
    /// <summary>Translated history files by language code: ko = history.kr.dat, ja = history.jp.dat, ...</summary>
    public Dictionary<string, Dictionary<string, string>> LocalHistory { get; } = new();

    static readonly (string Lang, string[] Files)[] LocalFiles =
    {
        ("ko", new[] { "history.kr.dat", "history.ko.dat", "history_kr.dat", "history_ko.dat" }),
        ("ja", new[] { "history.jp.dat", "history.ja.dat", "history_jp.dat", "history_ja.dat" }),
        ("zh", new[] { "history.cn.dat", "history.zh.dat" }),
        ("ru", new[] { "history.ru.dat" }), ("es", new[] { "history.es.dat" }),
        ("fr", new[] { "history.fr.dat" }), ("pt", new[] { "history.pt.dat", "history.br.dat" }),
    };

    public Dictionary<string, Dictionary<string, string>> LocalCommands { get; } = new();

    static readonly (string Lang, string[] Prefixes)[] LocalCommandPrefixes =
    {
        ("ko", new[] { "command.kr", "command.ko", "command_kr", "command_ko" }),
        ("ja", new[] { "command.jp", "command.ja", "command_jp", "command_ja" }),
        ("zh", new[] { "command.cn", "command.zh" }),
    };

    /// <summary>Move list for the chosen language when there is one (e.g. "command.kr(v1.2).dat"), else the default.</summary>
    public string? CommandsFor(GameInfo g, string lang)
    {
        if (LocalCommands.TryGetValue(lang, out var local))
        {
            var t = For(local, g);
            if (t != null) return t;
        }
        return For(Commands, g);
    }

    static string? FindByPrefix(string mameDir, string prefix)
    {
        foreach (var d in Dirs(mameDir))
        {
            if (!Directory.Exists(d)) continue;
            try
            {
                var f = Directory.EnumerateFiles(d, prefix + "*.dat").OrderBy(x => x.Length).FirstOrDefault();
                if (f != null) return f;
            }
            catch (Exception) { }
        }
        return null;
    }

    /// <summary>History for the chosen language when there is a translated entry, else the English one.</summary>
    public string? HistoryFor(GameInfo g, string lang)
    {
        if (LocalHistory.TryGetValue(lang, out var local))
        {
            var t = For(local, g);
            if (t != null) return t;
        }
        return For(History, g);
    }
    public Dictionary<string, string> Commands { get; private set; } = new();
    public Dictionary<string, string> Story { get; private set; } = new();

    static IEnumerable<string> Dirs(string mameDir) => new[]
    {
        mameDir, Path.Combine(mameDir, "dats"), Path.Combine(mameDir, "dat"), Path.Combine(mameDir, "history"),
        Path.Combine(mameDir, "folders"), Path.Combine(AppContext.BaseDirectory, "dats"),
        Artwork.ExtraRoot, Artwork.ExtraRoot.Length > 0 ? Path.Combine(Artwork.ExtraRoot, "dats") : "",
    }.Where(d => d.Length > 0);

    public static string? Find(string mameDir, string file) =>
        Dirs(mameDir).Select(d => Path.Combine(d, file)).FirstOrDefault(File.Exists);

    public static InfoTexts Load(string mameDir)
    {
        var info = new InfoTexts();
        try
        {
            var hx = Find(mameDir, "history.xml");
            if (hx != null) { using var s = File.OpenRead(hx); info.History = DatFile.ParseHistoryXml(s); }
            else
            {
                var hd = Find(mameDir, "history.dat");
                if (hd != null) info.History = DatFile.Parse(IniText.Read(hd), "bio");
            }
        }
        catch (Exception) { }
        foreach (var (lang, files) in LocalFiles)
        {
            try
            {
                var f = files.Select(x => Find(mameDir, x)).FirstOrDefault(x => x != null);
                if (f != null) info.LocalHistory[lang] = DatFile.Parse(IniText.Read(f), "bio");
            }
            catch (Exception) { }
        }
        foreach (var (lang, prefixes) in LocalCommandPrefixes)
        {
            try
            {
                var f = prefixes.Select(x => FindByPrefix(mameDir, x)).FirstOrDefault(x => x != null);
                if (f != null) info.LocalCommands[lang] = DatFile.Parse(IniText.Read(f), "cmd");
            }
            catch (Exception) { }
        }
        try
        {
            var cd = Find(mameDir, "command.dat");
            if (cd != null) info.Commands = DatFile.Parse(IniText.Read(cd), "cmd");
        }
        catch (Exception) { }
        try
        {
            var sd = Find(mameDir, "story.dat");
            if (sd != null) info.Story = DatFile.Parse(IniText.Read(sd), "story");
        }
        catch (Exception) { }
        return info;
    }

    /// <summary>Text for a game, falling back to its parent set.</summary>
    public static string? For(Dictionary<string, string> map, GameInfo g) =>
        map.TryGetValue(g.Name, out var t) ? t : g.IsClone && map.TryGetValue(g.CloneOf, out var p) ? p : null;
}
