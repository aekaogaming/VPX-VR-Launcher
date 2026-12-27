using VrTableManager.Services;

namespace VrTableManager.Services;

public static class HighScoreText
{
    public static IReadOnlyList<string> HighScoreLines(IReadOnlyList<HighScore> scores, int max = 5)
    {
        var top = scores.Where(s => s.Score > 0).Take(max).ToList();
        if (top.Count == 0)
        {
            return [];
        }

        var lines = new List<string> { Join(top[0].Label.ToUpperInvariant(), top[0], "  ") };
        // After a champion the rest are 1st–4th; otherwise the top entry was #1 and the rest follow on.
        var rank = top[0].Label.Contains("champ", StringComparison.OrdinalIgnoreCase) ? 1 : 2;
        if (top.Count > 1)
        {
            lines.Add(
                string.Join(
                    "  ·  ",
                    top.Skip(1).Select((s, k) => Join((rank + k).ToString(), s, " "))
                )
            );
        }

        return lines;

        static string Join(string label, HighScore s, string gap) =>
            string.Join(
                gap,
                new[]
                {
                    label,
                    s.Initials.Trim().ToUpperInvariant(),
                    s.Score.ToString("N0", System.Globalization.CultureInfo.InvariantCulture),
                }.Where(x => x != "")
            );
    }

 }
