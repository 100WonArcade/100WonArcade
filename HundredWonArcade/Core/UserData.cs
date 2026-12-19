using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

namespace HundredWonArcade.Core;

public sealed class PlayStat
{
    public int Count { get; set; }
    public DateTime Last { get; set; }
}

/// <summary>Favourites, play counts and the user's own folders. Saved as userdata.json.</summary>
public sealed class UserData
{
    public List<string> Favorites { get; set; } = new();
    public Dictionary<string, PlayStat> Plays { get; set; } = new();
    public SortedDictionary<string, List<string>> Folders { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public bool IsFavorite(string game) => Favorites.Contains(game);

    public bool ToggleFavorite(string game)
    {
        if (Favorites.Remove(game)) return false;
        Favorites.Add(game);
        return true;
    }

    public void RecordPlay(string game, DateTime when)
    {
        if (!Plays.TryGetValue(game, out var p)) Plays[game] = p = new PlayStat();
        p.Count++;
        p.Last = when;
    }

    public static string CleanName(string name) =>
        string.Join(" / ", (name ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    public bool CreateFolder(string name)
    {
        name = CleanName(name);
        if (name.Length == 0 || Folders.ContainsKey(name)) return false;
        Folders[name] = new List<string>();
        return true;
    }

    /// <summary>Renames a folder and every sub-folder under it ("a" also moves "a / b").</summary>
    public bool RenameFolder(string oldName, string newName)
    {
        newName = CleanName(newName);
        if (newName.Length == 0 || !Folders.ContainsKey(oldName) || Folders.ContainsKey(newName)) return false;
        foreach (var key in Folders.Keys.Where(k => k.Equals(oldName, StringComparison.OrdinalIgnoreCase) || k.StartsWith(oldName + " / ", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            var moved = newName + key.Substring(oldName.Length);
            var list = Folders[key];
            Folders.Remove(key);
            Folders[moved] = list;
        }
        return true;
    }

    /// <summary>Deletes a folder and its sub-folders. Games themselves are never touched.</summary>
    public void DeleteFolder(string name)
    {
        foreach (var key in Folders.Keys.Where(k => k.Equals(name, StringComparison.OrdinalIgnoreCase) || k.StartsWith(name + " / ", StringComparison.OrdinalIgnoreCase)).ToList())
            Folders.Remove(key);
    }

    public bool AddToFolder(string folder, string game)
    {
        if (!Folders.TryGetValue(folder, out var list)) Folders[folder] = list = new List<string>();
        if (list.Contains(game, StringComparer.OrdinalIgnoreCase)) return false;
        list.Add(game);
        return true;
    }

    public void RemoveFromFolder(string folder, string game)
    {
        if (Folders.TryGetValue(folder, out var list)) list.RemoveAll(x => x.Equals(game, StringComparison.OrdinalIgnoreCase));
    }

    // ---------- storage ----------

    static string FilePath => Path.Combine(Storage.AppDir, "userdata.json");
    static readonly JsonSerializerOptions Opt = new() { WriteIndented = true };

    public static UserData Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var d = JsonSerializer.Deserialize<UserData>(File.ReadAllText(FilePath)) ?? new UserData();
                // keep folder names case-insensitive after loading
                d.Folders = new SortedDictionary<string, List<string>>(d.Folders, StringComparer.OrdinalIgnoreCase);
                return d;
            }
        }
        catch (Exception) { }
        return new UserData();
    }

    public void Save()
    {
        try
        {
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, Opt));
            File.Move(tmp, FilePath, true);
        }
        catch (Exception) { }
    }
}
