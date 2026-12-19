using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;

namespace HundredWonArcade.Core;

public sealed class ParseResult
{
    public string Build { get; set; } = "";
    public int MachinesSeen { get; set; }
    public List<GameInfo> Games { get; set; } = new();
}

/// <summary>
/// Streams the (very large) output of "mame -listxml" and keeps only real
/// coin-operated arcade games: no BIOS, no devices, no mechanical machines
/// (pinball, fruit machines), nothing marked not runnable, and at least one coin slot.
/// </summary>
public static class MameXmlParser
{
    public static ParseResult Parse(Stream stream, IProgress<int>? progress = null, CancellationToken ct = default)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Ignore,
            IgnoreWhitespace = true,
            IgnoreComments = true,
            XmlResolver = null,
        };
        var result = new ParseResult();
        using var r = XmlReader.Create(stream, settings);
        while (r.Read())
        {
            if (r.NodeType != XmlNodeType.Element) continue;
            if (r.Depth == 0)
            {
                result.Build = r.GetAttribute("build") ?? "";
                continue;
            }
            if (r.Depth == 1 && (r.Name == "machine" || r.Name == "game"))
            {
                result.MachinesSeen++;
                var g = ReadMachine(r);
                if (g != null) result.Games.Add(g);
                if (result.MachinesSeen % 2000 == 0)
                {
                    progress?.Report(result.MachinesSeen);
                    ct.ThrowIfCancellationRequested();
                }
            }
        }
        progress?.Report(result.MachinesSeen);
        return result;
    }

    static GameInfo? ReadMachine(XmlReader r)
    {
        bool isBios = r.GetAttribute("isbios") == "yes";
        bool isDevice = r.GetAttribute("isdevice") == "yes";
        bool isMech = r.GetAttribute("ismechanical") == "yes";
        bool runnable = r.GetAttribute("runnable") != "no";
        var g = new GameInfo
        {
            Name = r.GetAttribute("name") ?? "",
            CloneOf = r.GetAttribute("cloneof") ?? "",
            SourceFile = r.GetAttribute("sourcefile") ?? "",
        };
        int coins = 0;
        bool haveDisplay = false;

        using (var sub = r.ReadSubtree())
        {
            sub.Read();          // the <machine> element itself
            if (sub.IsEmptyElement) return null;
            sub.Read();          // first child
            while (!sub.EOF)
            {
                if (sub.NodeType == XmlNodeType.Element && sub.Depth == 1)
                {
                    switch (sub.Name)
                    {
                        case "description": g.Description = sub.ReadElementContentAsString().Trim(); continue;
                        case "year": g.Year = sub.ReadElementContentAsString().Trim(); continue;
                        case "manufacturer": g.Manufacturer = sub.ReadElementContentAsString().Trim(); continue;
                        case "input":
                            int.TryParse(sub.GetAttribute("coins"), out coins);
                            int.TryParse(sub.GetAttribute("players"), out var p);
                            g.Players = p;
                            break;
                        case "display":
                            if (!haveDisplay)
                            {
                                int.TryParse(sub.GetAttribute("rotate"), out var rot);
                                g.Rotate = rot;
                                haveDisplay = true;
                            }
                            break;
                        case "driver": g.Status = sub.GetAttribute("status") ?? ""; break;
                        case "disk": g.NeedsChd = true; break;
                    }
                }
                else if (sub.NodeType == XmlNodeType.Element && sub.Depth == 2 && sub.Name == "control" && g.Controls.Length == 0)
                {
                    g.Controls = sub.GetAttribute("type") ?? "";
                }
                sub.Read();
            }
        }

        if (isBios || isDevice || isMech || !runnable) return null;
        if (coins <= 0) return null;
        if (g.Name.Length == 0) return null;
        if (g.Description.Length == 0) g.Description = g.Name;
        return g;
    }
}
