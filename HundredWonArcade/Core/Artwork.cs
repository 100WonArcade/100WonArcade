using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;

namespace HundredWonArcade.Core;

/// <summary>
/// Finds pictures and preview videos in the usual MAME / M+GUI folders:
/// snap, titles, cabinets, flyers, marquees, pcb, cpanel (folder or .zip), and videosnaps (mp4).
/// </summary>
public static class Artwork
{
    public static readonly string[] Types = { "snap", "titles", "cabinets", "flyers", "marquees", "pcb", "cpanel" };
    static readonly string[] ImageExts = { ".png", ".jpg", ".jpeg" };

    /// <summary>Extra root picked by the user (e.g. old M+GUI folder); MAME's folder is always searched.</summary>
    public static string ExtraRoot { get; set; } = "";

    static IEnumerable<string> Roots()
    {
        if (Snaps.MameDir.Length > 0) yield return Snaps.MameDir;
        if (ExtraRoot.Length > 0 && Directory.Exists(ExtraRoot)) yield return ExtraRoot;
    }

    static IEnumerable<string> Names(GameInfo g)
    {
        yield return g.Name;
        if (g.IsClone) yield return g.CloneOf;
    }

    /// <summary>Image bytes for a game and art type, or null. Folder first, then type.zip.</summary>
    public static byte[]? Image(GameInfo? g, string type)
    {
        if (g == null) return null;
        foreach (var root in Roots())
        {
            var dir = Path.Combine(root, type);
            foreach (var n in Names(g))
            {
                foreach (var ext in ImageExts)
                {
                    var f = Path.Combine(dir, n + ext);
                    if (File.Exists(f)) return SafeRead(f);
                }
                var mameSnap = Path.Combine(dir, n, "0000.png");    // MAME's own F12 snapshots
                if (File.Exists(mameSnap)) return SafeRead(mameSnap);
            }
            var zip = Path.Combine(root, type + ".zip");
            if (File.Exists(zip))
            {
                var bytes = FromZip(zip, Names(g));
                if (bytes != null) return bytes;
            }
        }
        return null;
    }

    public static string? Video(GameInfo? g)
    {
        if (g == null) return null;
        foreach (var root in Roots())
            foreach (var folder in new[] { "videosnaps", "videos", "video" })
                foreach (var n in Names(g))
                {
                    var f = Path.Combine(root, folder, n + ".mp4");
                    if (File.Exists(f)) return f;
                }
        return null;
    }

    static byte[]? SafeRead(string f)
    {
        try { return File.ReadAllBytes(f); } catch (Exception) { return null; }
    }

    static readonly Dictionary<string, ZipArchive> OpenZips = new(StringComparer.OrdinalIgnoreCase);

    static byte[]? FromZip(string zipPath, IEnumerable<string> names)
    {
        try
        {
            lock (OpenZips)
            {
                if (!OpenZips.TryGetValue(zipPath, out var zip))
                    OpenZips[zipPath] = zip = ZipFile.OpenRead(zipPath);
                foreach (var n in names)
                    foreach (var ext in ImageExts)
                    {
                        var e = zip.GetEntry(n + ext) ?? zip.Entries.FirstOrDefault(x => x.FullName.EndsWith("/" + n + ext, StringComparison.OrdinalIgnoreCase));
                        if (e == null) continue;
                        using var s = e.Open();
                        using var ms = new MemoryStream();
                        s.CopyTo(ms);
                        return ms.ToArray();
                    }
            }
        }
        catch (Exception) { }
        return null;
    }
}
