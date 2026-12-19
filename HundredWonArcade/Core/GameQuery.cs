using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace HundredWonArcade.Core;

public static class GameQuery
{
    public static List<GameInfo> Filter(IEnumerable<GameInfo> games, string text, bool ownedOnly, bool parentsOnly, bool sort = true)
    {
        var words = (text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var list = new List<GameInfo>();
        foreach (var g in games)
        {
            if (ownedOnly && !g.Owned) continue;
            if (parentsOnly && g.IsClone) continue;
            bool ok = true;
            foreach (var w in words)
            {
                if (g.Description.Contains(w, StringComparison.OrdinalIgnoreCase)) continue;
                if (g.DisplayName.Contains(w, StringComparison.OrdinalIgnoreCase)) continue;
                if (g.DisplayMaker.Contains(w, StringComparison.OrdinalIgnoreCase)) continue;
                if (g.Name.Contains(w, StringComparison.OrdinalIgnoreCase)) continue;
                if (g.Manufacturer.Contains(w, StringComparison.OrdinalIgnoreCase)) continue;
                if (g.Year == w) continue;
                ok = false; break;
            }
            if (ok) list.Add(g);
        }
        if (sort) list.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.CurrentCultureIgnoreCase));
        return list;
    }

    /// <summary>Groups a list into rows of N for the virtualised card view.</summary>
    public static List<GameInfo[]> ToRows(IReadOnlyList<GameInfo> games, int perRow)
    {
        var rows = new List<GameInfo[]>((games.Count + perRow - 1) / perRow);
        for (int i = 0; i < games.Count; i += perRow)
        {
            int n = Math.Min(perRow, games.Count - i);
            var row = new GameInfo[n];
            for (int k = 0; k < n; k++) row[k] = games[i + k];
            rows.Add(row);
        }
        return rows;
    }
}
