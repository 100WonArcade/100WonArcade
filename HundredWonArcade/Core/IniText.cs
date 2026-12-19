using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HundredWonArcade.Core;

/// <summary>Reads old ini files that may be UTF-8 (with or without BOM), UTF-16 or Korean CP949.</summary>
public static class IniText
{
    static bool _registered;

    public static string Read(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        try
        {
            return new UTF8Encoding(false, true).GetString(bytes);   // strict: throws if not UTF-8
        }
        catch (DecoderFallbackException)
        {
            if (!_registered) { Encoding.RegisterProvider(CodePagesEncodingProvider.Instance); _registered = true; }
            return Encoding.GetEncoding(949).GetString(bytes);
        }
    }

    /// <summary>Yields (section, line) for every non-empty, non-comment line.</summary>
    public static IEnumerable<(string Section, string Line)> Lines(string text)
    {
        string section = "";
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim().TrimEnd('\r');
            if (line.Length == 0 || line.StartsWith(';') || line.StartsWith('#')) continue;
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line.Substring(1, line.Length - 2).Trim();
                continue;
            }
            yield return (section, line);
        }
    }
}

/// <summary>catver.ini: [Category] name=Main / Sub. Gives each game its genre.</summary>
public static class Catver
{
    public static Dictionary<string, string> Parse(string text)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (section, line) in IniText.Lines(text))
        {
            if (!section.Equals("Category", StringComparison.OrdinalIgnoreCase)) continue;
            int eq = line.IndexOf('=');
            if (eq <= 0) continue;
            var cat = line.Substring(eq + 1).Replace("* Mature *", "").Trim();
            if (cat.Length > 0) map[line.Substring(0, eq).Trim()] = cat;
        }
        return map;
    }

    /// <summary>Looks next to mame.exe, in its folders/ sub-folder, then next to the launcher.</summary>
    public static string? Find(string mameDir)
    {
        foreach (var d in new[] { mameDir, Path.Combine(mameDir, "folders"), Path.Combine(mameDir, "ini"), AppContext.BaseDirectory })
        {
            if (d.Length == 0) continue;
            var f = Path.Combine(d, "catver.ini");
            if (File.Exists(f)) return f;
        }
        return null;
    }
}

/// <summary>MAMEUI / M+GUI folder files: [ROOT_FOLDER] and other sections, one game per line.</summary>
public static class FolderIni
{
    /// <summary>Returns folder name -> games. ROOT_FOLDER goes to the file's own name, other sections become "file / section".</summary>
    public static List<(string Folder, List<string> Games)> Read(string path)
    {
        var baseName = UserData.CleanName(Path.GetFileNameWithoutExtension(path));
        var result = new List<(string, List<string>)>();
        var index = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (section, line) in IniText.Lines(IniText.Read(path)))
        {
            if (section.Equals("FOLDER_SETTINGS", StringComparison.OrdinalIgnoreCase)) continue;
            if (line.Contains('=') || line.Contains(' ')) continue;   // settings lines, not game names
            var name = section.Length == 0 || section.Equals("ROOT_FOLDER", StringComparison.OrdinalIgnoreCase)
                ? baseName
                : baseName + " / " + UserData.CleanName(section);
            if (!index.TryGetValue(name, out var list))
            {
                index[name] = list = new List<string>();
                result.Add((name, list));
            }
            if (!list.Contains(line, StringComparer.OrdinalIgnoreCase)) list.Add(line);
        }
        return result;
    }
}
