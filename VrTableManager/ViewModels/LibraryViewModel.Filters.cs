using VrTableManager.Models;
using VrTableManager.Services;

namespace VrTableManager.ViewModels;

/// <summary>Search indexing for installed tables in My Tables.</summary>
public sealed partial class LibraryViewModel
{
    bool _refillingChoices;

    VpsGame? CatalogGameOf(InstalledItem item) => App.Catalog.CatalogGame(item.Table.Manifest.GameId);

    void InstalledFilterChanged(string? value)
    {
        if (value != null && !_refillingChoices)
        {
            FilterInstalled();
        }
    }

    // ---- Search ----

    /// <summary>
    /// Search fields per table, cleaned up once. Rebuilt when what's searched changes: the table's own details
    /// (getting a ROM can narrow its ROM list), its catalog link, or the catalog itself (themes and designers).
    /// </summary>
    readonly Dictionary<
        InstalledItem,
        (string Key, IReadOnlyList<VpsGame> Games, SearchEntry Entry)
    > _installedIndex = [];

    static string SearchKeyOf(InstalledItem i)
    {
        var m = i.Table.Manifest;
        return string.Join(
            '\n',
            [
                m.GameId,
                i.Title,
                m.Manufacturer ?? "",
                m.Year?.ToString() ?? "",
                .. m.Authors,
                "",
                .. m.RomNames,
            ]
        );
    }

    SearchEntry SearchEntryOf(InstalledItem i)
    {
        var key = SearchKeyOf(i);
        if (
            _installedIndex.TryGetValue(i, out var c)
            && c.Key == key
            && ReferenceEquals(c.Games, App.Catalog.AllGames)
        )
        {
            return c.Entry;
        }

        var entry = TableSearch.Index(i.Table.Manifest, CatalogGameOf(i));
        _installedIndex[i] = (key, App.Catalog.AllGames, entry);
        return entry;
    }

}
