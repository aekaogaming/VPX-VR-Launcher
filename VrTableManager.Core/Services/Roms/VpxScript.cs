using OpenMcdf;
using System.Text;

namespace VrTableManager.Services;

/// <summary>Reads the CODE record from a VPX table file.</summary>
public static class VpxScript
{
    public static string Read(string vpxPath)
    {
        using var root = RootStorage.OpenRead(vpxPath);
        using var s = root.OpenStorage("GameStg").OpenStream("GameData");
        var bytes = new byte[s.Length];
        s.ReadExactly(bytes);
        for (var i = 0; i + 8 <= bytes.Length; )
        {
            var len = BitConverter.ToInt32(bytes, i);
            if (len < 4 || len > bytes.Length - i - 4)
            {
                break;
            }

            if (Encoding.ASCII.GetString(bytes, i + 4, 4) == "CODE")
            {
                // CODE is the one record whose length field doesn't cover its data: a second length follows.
                var codeLen = BitConverter.ToInt32(bytes, i + 8);
                return Encoding.Latin1.GetString(
                    bytes,
                    i + 12,
                    Math.Min(codeLen, bytes.Length - i - 12)
                );
            }
            i += 4 + len;
        }
        return "";
    }
}
