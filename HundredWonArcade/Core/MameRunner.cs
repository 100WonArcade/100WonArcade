using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;

namespace HundredWonArcade.Core;

/// <summary>Everything that actually runs mame.exe.</summary>
public static class MameRunner
{
    static ProcessStartInfo Info(string exe, string args, bool redirect) => new(exe, args)
    {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardOutput = redirect,
        WorkingDirectory = Path.GetDirectoryName(exe) ?? "",
    };

    /// <summary>First line of "mame -version", e.g. "0.289 (mame0289)".</summary>
    public static string GetVersion(string exe)
    {
        using var p = Process.Start(Info(exe, "-version", true)) ?? throw new InvalidOperationException("mame did not start");
        var text = p.StandardOutput.ReadToEnd();
        p.WaitForExit(15000);
        return text.Trim().Split('\n')[0].Trim();
    }

    public static ParseResult ListXml(string exe, IProgress<int>? progress, CancellationToken ct = default)
    {
        using var p = Process.Start(Info(exe, "-listxml", true)) ?? throw new InvalidOperationException("mame did not start");
        var res = MameXmlParser.Parse(p.StandardOutput.BaseStream, progress, ct);
        p.WaitForExit(30000);
        if (res.MachinesSeen == 0) throw new InvalidOperationException("mame -listxml returned nothing");
        return res;
    }

    public static Process Launch(string exe, string game) => LaunchArgs(exe, game);

    /// <summary>Starts MAME with any command line (game plus options like -record).</summary>
    public static Process LaunchArgs(string exe, string args)
    {
        var p = Process.Start(Info(exe, args, false)) ?? throw new InvalidOperationException("mame did not start");
        p.EnableRaisingEvents = true;
        return p;
    }

    /// <summary>Output of "mame -verifyroms game".</summary>
    public static async Task<string> VerifyAsync(string exe, string game, CancellationToken ct)
    {
        using var p = Process.Start(Info(exe, "-verifyroms " + game, true)) ?? throw new InvalidOperationException("mame did not start");
        try
        {
            var text = await p.StandardOutput.ReadToEndAsync(ct);
            await p.WaitForExitAsync(ct);
            return text;
        }
        catch (OperationCanceledException)
        {
            try { p.Kill(); } catch (Exception) { }
            throw;
        }
    }

    /// <summary>Places where mame.exe usually sits, best guess first.</summary>
    public static string? AutoDetect()
    {
        var bases = new List<string> { AppContext.BaseDirectory };
        var parent = Directory.GetParent(AppContext.BaseDirectory.TrimEnd('\\', '/'))?.FullName;
        if (parent != null) bases.Add(parent);
        bases.Add(@"C:\mame"); bases.Add(@"C:\MAME"); bases.Add(@"D:\mame");
        bases.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "mame"));
        foreach (var b in bases)
            foreach (var n in new[] { "mame.exe", "mame64.exe" })
            {
                var f = Path.Combine(b, n);
                if (File.Exists(f)) return f;
            }
        return null;
    }
}

/// <summary>Finds a snapshot picture for a game in MAME's snap folder.</summary>
public static class Snaps
{
    public static string MameDir { get; set; } = "";

    public static string? Find(GameInfo? g)
    {
        if (g == null || MameDir.Length == 0) return null;
        foreach (var n in new[] { g.Name, g.CloneOf })
        {
            if (n.Length == 0) continue;
            foreach (var rel in new[] { $"snap\\{n}.png", $"snap\\{n}\\0000.png", $"titles\\{n}.png" })
            {
                var f = Path.Combine(MameDir, rel);
                if (File.Exists(f)) return f;
            }
        }
        return null;
    }
}
