using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json.Serialization;

namespace HundredWonArcade.Core;

/// <summary>One arcade machine read from "mame -listxml".</summary>
public sealed class GameInfo
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Year { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string CloneOf { get; set; } = "";
    public string SourceFile { get; set; } = "";
    public string Status { get; set; } = "";      // good / imperfect / preliminary
    public int Players { get; set; }
    public int Rotate { get; set; }                // 0, 90, 180, 270
    public string Controls { get; set; } = "";     // joy, stick, paddle ...
    public bool NeedsChd { get; set; }

    [JsonIgnore] public bool Owned { get; set; }
    /// <summary>Title shown on screen: translated when a name list exists, else MAME's English title.</summary>
    [JsonIgnore] public string DisplayName { get => _display ?? Description; set => _display = value; }
    [JsonIgnore] public string DisplayMaker { get => _maker ?? Manufacturer; set => _maker = value; }
    string? _display, _maker;
    /// <summary>Last ROM check: "" (not checked), good, bad, missing.</summary>
    [JsonIgnore] public string Audit { get; set; } = "";
    [JsonIgnore] public bool IsClone => CloneOf.Length > 0;
    [JsonIgnore] public bool IsVertical => Rotate == 90 || Rotate == 270;
}
