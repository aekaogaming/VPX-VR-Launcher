using VrTableManager.Models;

namespace VrTableManager.Services;

/// <summary>An installed table whose VPS entry now lists a newer version.</summary>
public sealed record TableUpdate(InstalledTable Table, VpsGame Game, VpsTableFile File)
{
    public string Label => $"v{Table.Manifest.Version ?? "?"} → v{File.Version ?? "?"}";
}

public static class TableUpdates
{
    /// <summary>
    /// Compares each installed table with the VPS entry it was installed from (same table file id).
    /// VPS edits an entry in place when an author releases a new version, so a different version
    /// string means there's an update. Metadata-only edits (new artwork, links) change UpdatedAt
    /// but not the version, so UpdatedAt is only used when neither side has a version.
    /// </summary>
    public static List<TableUpdate> Find(
        IEnumerable<InstalledTable> installed,
        IReadOnlyList<VpsGame> games
    )
    {
        var byId = games.ToDictionary(g => g.Id);
        var result = new List<TableUpdate>();
        foreach (var t in installed)
        {
            var m = t.Manifest;
            if (
                !m.TrackUpdates
                || m.GameId == ""
                || m.TableFileId == ""
                || !byId.TryGetValue(m.GameId, out var game)
            )
            {
                continue;
            }

            var tf = game.TableFiles?.FirstOrDefault(f => f.Id == m.TableFileId);
            if (tf == null)
            {
                continue;
            }

            var newer = !string.IsNullOrWhiteSpace(tf.Version)
                ? !SameVersion(tf.Version, m.Version)
                : string.IsNullOrWhiteSpace(m.Version)
                    && tf.UpdatedAt > (m.SourceUpdatedAt ?? long.MaxValue);
            if (newer && tf.Urls?.Any(u => !u.Broken) == true)
            {
                result.Add(new TableUpdate(t, game, tf));
            }
        }
        return result;
    }

    public static bool SameVersion(string? a, string? b) => Normalize(a) == Normalize(b);

    static string Normalize(string? v) =>
        (v ?? "").Trim().TrimStart('v', 'V').Trim().ToLowerInvariant();
}
