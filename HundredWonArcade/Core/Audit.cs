using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;

namespace HundredWonArcade.Core;

public sealed class AuditResult
{
    public string Status { get; set; } = "";     // good / bad / missing
    public List<string> Problems { get; set; } = new();
    public DateTime When { get; set; }
}

/// <summary>Reads the text that "mame -verifyroms &lt;game&gt;" prints.</summary>
public static class RomAudit
{
    public static AuditResult Parse(string output, string game)
    {
        var r = new AuditResult { When = DateTime.Now, Status = "missing" };
        foreach (var raw in output.Split('\n'))
        {
            var line = raw.Trim().TrimEnd('\r');
            if (line.Length == 0) continue;
            if (line.StartsWith("romset ", StringComparison.OrdinalIgnoreCase))
            {
                // "romset sf2 [parent] is good" / "is best available" / "is bad" / "romset foo not found!"
                var rest = line.Substring(7);
                var name = rest.Split(' ')[0];
                if (!name.Equals(game, StringComparison.OrdinalIgnoreCase)) continue;
                if (rest.Contains(" is good") || rest.Contains(" is best available")) r.Status = "good";
                else if (rest.Contains(" is bad")) r.Status = "bad";
                else if (rest.Contains("not found")) r.Status = "missing";
                continue;
            }
            int colon = line.IndexOf(" : ", StringComparison.Ordinal);
            if (colon < 0) colon = line.IndexOf(": ", StringComparison.Ordinal);
            if (colon > 0 && (line.Contains("NOT FOUND") || line.Contains("INCORRECT") || line.Contains("NEEDS REDUMP") || line.Contains("NO GOOD DUMP")))
            {
                var detail = line.Substring(colon + 1).Trim().TrimStart(':').Trim();
                if (detail.Length > 0 && !r.Problems.Contains(detail)) r.Problems.Add(detail);
            }
        }
        if (r.Status == "good") r.Problems.RemoveAll(p => !p.Contains("NOT FOUND") && !p.Contains("INCORRECT"));
        return r;
    }

    /// <summary>Short reason a person can act on: which BIOS / parent / file is missing.</summary>
    public static string Summary(AuditResult r, int max = 3)
    {
        var shown = r.Problems.Take(max).Select(p =>
        {
            // "sp-s2.sp1 (131072 bytes) - NOT FOUND (BIOS)" -> "sp-s2.sp1 - NOT FOUND (BIOS)"
            int b = p.IndexOf(" (", StringComparison.Ordinal);
            int dash = p.IndexOf(" - ", StringComparison.Ordinal);
            return b > 0 && dash > b ? p.Substring(0, b) + p.Substring(dash) : p;
        });
        var text = string.Join("\n", shown);
        if (r.Problems.Count > max) text += $"\n… +{r.Problems.Count - max}";
        return text;
    }
}

/// <summary>Saved audit results: audit.json in the app folder.</summary>
public sealed class AuditStore
{
    public Dictionary<string, AuditResult> Results { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    static string FilePath => Path.Combine(Storage.AppDir, "audit.json");

    public static AuditStore Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var s = JsonSerializer.Deserialize<AuditStore>(File.ReadAllText(FilePath)) ?? new AuditStore();
                s.Results = new Dictionary<string, AuditResult>(s.Results, StringComparer.OrdinalIgnoreCase);
                return s;
            }
        }
        catch (Exception) { }
        return new AuditStore();
    }

    public void Save()
    {
        try { File.WriteAllText(FilePath, JsonSerializer.Serialize(this)); } catch (Exception) { }
    }

    public void ApplyTo(IEnumerable<GameInfo> games)
    {
        foreach (var g in games) g.Audit = Results.TryGetValue(g.Name, out var r) ? r.Status : "";
    }
}
