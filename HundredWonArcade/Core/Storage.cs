using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;

namespace HundredWonArcade.Core;

public sealed class AppSettings
{
    public string MamePath { get; set; } = "";
    public string Language { get; set; } = "ko";
    public string Theme { get; set; } = "paper";
    public string View { get; set; } = "list";
    public bool OwnedOnly { get; set; } = true;
    public bool ParentsOnly { get; set; }
    public string LastGame { get; set; } = "";
    public string LastFolder { get; set; } = "all";
    public string ArtType { get; set; } = "video";
    public string ArtRoot { get; set; } = "";
    public string InfoTab { get; set; } = "info";
    public bool CheckUpdates { get; set; } = true;
    public DateTime LastUpdateCheck { get; set; }
    public string SkippedVersion { get; set; } = "";
    public string Background { get; set; } = "";
    public string BgMode { get; set; } = "tile";   // tile / fill / stretch
    public double BgDim { get; set; } = 0.35;
}

public static class Storage
{
    static readonly JsonSerializerOptions Opt = new() { WriteIndented = true };

    public static string AppDir
    {
        get
        {
            var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "100WonArcade");
            Directory.CreateDirectory(d);
            return d;
        }
    }

    static string SettingsFile => Path.Combine(AppDir, "settings.json");

    public static AppSettings LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsFile))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile)) ?? new AppSettings();
        }
        catch (Exception) { }
        return new AppSettings();
    }

    public static void SaveSettings(AppSettings s)
    {
        try { File.WriteAllText(SettingsFile, JsonSerializer.Serialize(s, Opt)); } catch (Exception) { }
    }

    static string CacheFile(string build)
    {
        var safe = string.Concat(build.Split(Path.GetInvalidFileNameChars()));
        if (safe.Length == 0) safe = "unknown";
        return Path.Combine(AppDir, $"games_{safe}.json");
    }

    public static List<GameInfo>? LoadCache(string build)
    {
        try
        {
            var f = CacheFile(build);
            if (!File.Exists(f)) return null;
            using var s = File.OpenRead(f);
            return JsonSerializer.Deserialize<List<GameInfo>>(s);
        }
        catch (Exception) { return null; }
    }

    public static void SaveCache(string build, List<GameInfo> games)
    {
        try
        {
            using var s = File.Create(CacheFile(build));
            JsonSerializer.Serialize(s, games);
        }
        catch (Exception) { }
    }

    public static void ClearCache()
    {
        try { foreach (var f in Directory.EnumerateFiles(AppDir, "games_*.json")) File.Delete(f); } catch (Exception) { }
    }
}
