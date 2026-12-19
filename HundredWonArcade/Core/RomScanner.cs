using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace HundredWonArcade.Core;

public static class RomScanner
{
    /// <summary>Reads "rompath" from mame.ini next to mame.exe. Falls back to "roms".</summary>
    public static List<string> GetRomDirs(string mameDir)
    {
        string raw = "roms";
        string ini = Path.Combine(mameDir, "mame.ini");
        if (File.Exists(ini))
        {
            foreach (var line in File.ReadLines(ini))
            {
                var t = line.Trim();
                if (!t.StartsWith("rompath", StringComparison.OrdinalIgnoreCase)) continue;
                var rest = t.Substring("rompath".Length).Trim().Trim('"');
                if (rest.Length > 0) raw = rest;
                break;
            }
        }
        var dirs = new List<string>();
        foreach (var part in raw.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = part.Trim('"');
            dirs.Add(Path.IsPathRooted(p) ? p : Path.GetFullPath(Path.Combine(mameDir, p)));
        }
        return dirs;
    }

    /// <summary>Names (lower case) of every zip / 7z / folder found in the ROM folders.</summary>
    public static HashSet<string> Scan(IEnumerable<string> dirs)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in dirs)
        {
            if (!Directory.Exists(d)) continue;
            try
            {
                foreach (var f in Directory.EnumerateFiles(d))
                {
                    var ext = Path.GetExtension(f).ToLowerInvariant();
                    if (ext == ".zip" || ext == ".7z") set.Add(Path.GetFileNameWithoutExtension(f));
                }
                foreach (var sub in Directory.EnumerateDirectories(d)) set.Add(Path.GetFileName(sub));
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }
        return set;
    }

    /// <summary>A game counts as owned when its own set is there, or (merged sets) its parent's.</summary>
    public static int MarkOwned(IEnumerable<GameInfo> games, HashSet<string> found)
    {
        int n = 0;
        foreach (var g in games)
        {
            g.Owned = found.Contains(g.Name) || (g.IsClone && found.Contains(g.CloneOf));
            if (g.Owned) n++;
        }
        return n;
    }
}
