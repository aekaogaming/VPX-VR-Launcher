namespace VrTableManager.Services;

/// <summary>Shared table-list sorting and letter grouping used by My Tables, Get Tables and Couch Mode.</summary>
public static class TableNavigation
{
    public static readonly string[] Filters =
    [
        "All",
        "Recently played",
        "Most played",
        "Favourites",
        "Manufacturer",
        "Decade",
    ];

    public const string Letters = "#ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    public static string SortKey(string title)
    {
        var t = title.Trim();
        if (t.StartsWith("The ", StringComparison.OrdinalIgnoreCase) && t.Length > 4)
        {
            t = t[4..];
        }
        return LetterOf(t) == "#" ? "\u0001" + t : t;
    }

    public static string LetterOf(string title)
    {
        var t = title.Trim();
        if (t.StartsWith("The ", StringComparison.OrdinalIgnoreCase) && t.Length > 4)
        {
            t = t[4..];
        }
        var c = t.Length > 0 ? char.ToUpperInvariant(t[0]) : '#';
        return c is >= 'A' and <= 'Z' ? c.ToString() : "#";
    }
}
