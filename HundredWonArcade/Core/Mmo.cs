using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;

namespace HundredWonArcade.Core;

/// <summary>
/// MAME Plus / M+GUI language files (lang\ko_KR\*.mmo): a header, four offset tables,
/// then for every entry: English (UTF-8), translation (UTF-8), English (UTF-16), translation (UTF-16).
/// </summary>
public static class MmoFile
{
    public static bool LooksLikeMmo(byte[] b) =>
        b.Length >= 16 && BitConverter.ToUInt32(b, 0) == 0 && 16L + 16L * BitConverter.ToUInt32(b, 8) <= b.Length;

    public static List<(string English, string Translated)> Read(byte[] b)
    {
        if (!LooksLikeMmo(b)) throw new InvalidDataException("not a MAME Plus .mmo file");
        int n = (int)BitConverter.ToUInt32(b, 8);
        int p = 16 + 16 * n;
        var list = new List<(string, string)>(n);
        string C8()
        {
            int e = Array.IndexOf(b, (byte)0, p);
            if (e < 0) throw new InvalidDataException("broken .mmo");
            var s = Encoding.UTF8.GetString(b, p, e - p);
            p = e + 1;
            return s;
        }
        void Skip16()
        {
            int e = p;
            while (e + 1 < b.Length && (b[e] != 0 || b[e + 1] != 0)) e += 2;
            p = e + 2;
        }
        for (int i = 0; i < n && p < b.Length; i++)
        {
            var en = C8();
            var tr = C8();
            Skip16();
            Skip16();
            list.Add((en, tr));
        }
        return list;
    }
}
