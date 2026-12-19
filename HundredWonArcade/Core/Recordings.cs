using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;

namespace HundredWonArcade.Core;

public sealed class Recording
{
    public string File { get; set; } = "";      // name inside MAME's inp folder, e.g. sf2_20261219_1830.inp
    public string Game { get; set; } = "";
    public DateTime When { get; set; }
    public string MameBuild { get; set; } = "";
}

/// <summary>
/// Input recordings (mame -record) and turning them into video (mame -playback -aviwrite).
/// MAME keeps .inp files in its "inp" folder and writes .avi files to its "snap" folder.
/// </summary>
public static class Recordings
{
    static string MetaFile => Path.Combine(Storage.AppDir, "recordings.json");

    public static string InpDir(string mameDir) => Path.Combine(mameDir, "inp");
    public static string SnapDir(string mameDir) => Path.Combine(mameDir, "snap");

    public static string NewFileName(string game, DateTime now) => $"{game}_{now:yyyyMMdd_HHmmss}.inp";

    public static List<Recording> LoadMeta()
    {
        try
        {
            if (System.IO.File.Exists(MetaFile))
                return JsonSerializer.Deserialize<List<Recording>>(System.IO.File.ReadAllText(MetaFile)) ?? new();
        }
        catch (Exception) { }
        return new();
    }

    public static void SaveMeta(List<Recording> list)
    {
        try { System.IO.File.WriteAllText(MetaFile, JsonSerializer.Serialize(list)); } catch (Exception) { }
    }

    /// <summary>Every .inp in MAME's inp folder, newest first; game names come from our notes or the file name.</summary>
    public static List<Recording> List(string mameDir, IReadOnlyCollection<string>? knownGames = null)
    {
        var meta = LoadMeta().ToDictionary(r => r.File, StringComparer.OrdinalIgnoreCase);
        var result = new List<Recording>();
        var dir = InpDir(mameDir);
        if (!Directory.Exists(dir)) return result;
        foreach (var f in Directory.EnumerateFiles(dir, "*.inp"))
        {
            var name = Path.GetFileName(f);
            if (meta.TryGetValue(name, out var m)) { result.Add(m); continue; }
            result.Add(new Recording { File = name, Game = GuessGame(name, knownGames), When = System.IO.File.GetLastWriteTime(f) });
        }
        return result.OrderByDescending(r => r.When).ToList();
    }

    /// <summary>"sf2ce_20261219_183000.inp" -> "sf2ce" (game names may contain '_', so strip the date part).</summary>
    public static string GuessGame(string fileName, IReadOnlyCollection<string>? knownGames)
    {
        var stem = Path.GetFileNameWithoutExtension(fileName);
        var parts = stem.Split('_');
        if (parts.Length >= 3 && parts[^1].Length == 6 && parts[^2].Length == 8 && parts[^1].All(char.IsDigit) && parts[^2].All(char.IsDigit))
            return string.Join("_", parts.Take(parts.Length - 2));
        if (knownGames != null)
        {
            for (int i = parts.Length; i > 0; i--)
            {
                var guess = string.Join("_", parts.Take(i));
                if (knownGames.Contains(guess)) return guess;
            }
        }
        return parts[0];
    }

    public static string RecordArgs(string game, string inpFile) => $"{game} -record \"{inpFile}\"";

    /// <summary>Plays the recording back at full speed and writes an .avi with the same name.</summary>
    public static string PlaybackArgs(string game, string inpFile, string aviFile) =>
        $"{game} -playback \"{inpFile}\" -exit_after_playback -aviwrite \"{aviFile}\" -nothrottle -window -skip_gameinfo";
}

/// <summary>Looks for a newer version on the project's GitHub Releases page.</summary>
public static class UpdateCheck
{
    public const string LatestApi = "https://api.github.com/repos/100WonArcade/100WonArcade/releases/latest";
    public const string ReleasesPage = "https://github.com/100WonArcade/100WonArcade/releases/latest";

    /// <summary>Reads tag_name and html_url from the GitHub API answer.</summary>
    public static (string Tag, string Url)? ParseLatest(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var tag = doc.RootElement.GetProperty("tag_name").GetString() ?? "";
            var url = doc.RootElement.TryGetProperty("html_url", out var u) ? u.GetString() ?? ReleasesPage : ReleasesPage;
            return tag.Length == 0 ? null : (tag, url);
        }
        catch (Exception) { return null; }
    }

    public static bool IsNewer(string tag, Version current)
    {
        var t = tag.Trim().TrimStart('v', 'V');
        int dash = t.IndexOf('-');
        if (dash > 0) t = t.Substring(0, dash);
        if (!Version.TryParse(t, out var v)) return false;
        Version Norm(Version x) => new(x.Major, Math.Max(0, x.Minor), Math.Max(0, x.Build));
        return Norm(v) > Norm(current);
    }

    public static async Task<(string Tag, string Url)?> LatestAsync(CancellationToken ct = default)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("100WonArcade-launcher");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        var json = await http.GetStringAsync(LatestApi, ct);
        return ParseLatest(json);
    }
}
