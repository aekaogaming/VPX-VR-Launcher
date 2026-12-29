using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VrTableManager.Models;
using VrTableManager.Services;

namespace VrTableManager.ViewModels;

// My Tables: table update checks, catalog metadata and rule sheets.
public sealed partial class LibraryViewModel
{
    [ObservableProperty]
    public partial int TableUpdateCount { get; set; }

    [ObservableProperty]
    public partial string TableUpdateText { get; set; } = "Table updates are checked after the catalog loads.";

    /// <summary>Compare installed, catalog-linked tables with the latest VPS versions.</summary>
    internal void ApplyTableUpdates()
    {
        var games = App.Catalog.AllGames;
        if (games.Count == 0)
        {
            TableUpdateCount = 0;
            TableUpdateText = "Table updates are checked after the catalog loads.";
            foreach (var item in _allInstalled)
            {
                item.Update = null;
            }
            return;
        }

        var updates = TableUpdates
            .Find(_allInstalled.Select(i => i.Table), games)
            .ToDictionary(u => u.Table.TablePath, StringComparer.OrdinalIgnoreCase);

        foreach (var item in _allInstalled)
        {
            item.Update = updates.GetValueOrDefault(item.Table.TablePath);
        }

        TableUpdateCount = updates.Count;
        TableUpdateText = updates.Count switch
        {
            0 => "All catalog-linked tables are up to date.",
            1 => $"{updates.Values.First().Table.Manifest.GameName} has a newer version.",
            _ => $"{updates.Count} tables have newer versions.",
        };
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    async Task UpdateTableAsync(InstalledItem item)
    {
        if (item.Update is not { } update || item.IsBusy)
        {
            return;
        }

        await App.Catalog.InstallAsync(update.Game, update.File, update.Table);
    }

    [RelayCommand]
    async Task UpdateAllTablesAsync()
    {
        // Snapshot the updates before starting: each install refreshes the cards and their update state.
        var updates = _allInstalled
            .Select(i => i.Update)
            .OfType<TableUpdate>()
            .ToList();

        // Start all updates together so each appears in the bottom activity panel immediately.
        // Downloads are still throttled by the shared download queue; each table has its own busy guard.
        await Task.WhenAll(
            updates.Select(update => App.Catalog.InstallAsync(update.Game, update.File, update.Table))
        );
    }

    /// <summary>Refreshes catalog metadata, add-on choices and rules.</summary>
    internal void ApplyLibraryMetadata()
    {
        if (App.Catalog.AllGames.Count == 0)
        {
            return;
        }

        foreach (var item in _allInstalled)
        {
            item.RomSource = App.Roms.FindRomSource(item.Table);
            item.HasSternSource = App.Roms.IsSternTable(item.Table);
            item.RemixChoices = App.Catalog.RemixChoicesFor(item);
        }
        UnlinkedCount = _allInstalled.Count(IsUnlinked);
        AutoLinkableCount = _allInstalled.Count(i => IsUnlinked(i) && i.Table.IsVpx && i.CanRename);
        App.Addons.ApplyAddons();
        ApplyRules();
        ApplyTableUpdates();
    }

    // ---- AUTO-LINK: tables that didn't come from the catalog (Import tables, copied in by hand) ----

    /// <summary>VPX tables that still need a catalog match.</summary>
    [ObservableProperty]
    public partial int UnlinkedCount { get; set; }

    /// <summary>The unlinked tables AUTO-LINK can try (VPX with a vrtm.json of their own): shows its button.</summary>
    [ObservableProperty]
    public partial int AutoLinkableCount { get; set; }

    [ObservableProperty]
    public partial bool IsAutoLinking { get; set; }

    /// <summary>What AUTO-LINK is doing ("Linking 120 of 450…"), shown beside its button while it runs.</summary>
    [ObservableProperty]
    public partial string AutoLinkProgress { get; set; } = "";

    static bool IsUnlinked(InstalledItem i) =>
        i.Table.Manifest.TableFileId == "" && i.Table.IsVpx;

    /// <summary>
    /// Links every table it can to its catalog version (<see cref="CatalogLink.AutoLink"/>), then says how many
    /// are left and offers to list them, to link by hand with ⋯ → Fix table match….
    /// </summary>
    [RelayCommand]
    internal async Task AutoLinkTablesAsync()
    {
        var games = App.Catalog.AllGames;
        if (games.Count == 0)
        {
            await Ui.ChoiceAsync(
                "The catalog hasn't loaded",
                "AUTO-LINK needs the catalog. Try again once Get Tables has loaded it.",
                ["OK"]
            );
            return;
        }

        if (IsAutoLinking)
        {
            return;
        }

        IsAutoLinking = true;
        AutoLinkProgress = "Getting ready…";
        List<InstalledItem> toFix = [];
        try
        {
            await _gameLinking;
            // Tables with a job running (add-on, ROM, Fix table match) are left alone: the job saves
            // vrtm.json from what it read at its start, and would undo the link, or this would undo its work.
            var tables = _allInstalled
                .Select(i => i.Table)
                .Where(t => !App.Status.IsBusy(t.TablePath))
                .ToList();
            // Progress<T> posts back to the UI thread; shown as a count, as a big library takes a while.
            var linking = true; // a report still queued when the run ends mustn't overwrite what comes next
            var progress = new Progress<int>(done =>
            {
                if (linking)
                {
                    AutoLinkProgress = $"Linking {done} of {tables.Count}…";
                }
            });
            IProgress<int> report = progress;
            AutoLinkProgress = $"Linking 0 of {tables.Count}…";
            var (linked, changed) = await Task.Run(() =>
            {
                var n = 0;
                var done = 0;
                var lastReport = Environment.TickCount64;
                var touched = new List<InstalledTable>();
                foreach (var scanned in tables)
                {
                    if (Environment.TickCount64 - lastReport >= 200)
                    {
                        lastReport = Environment.TickCount64;
                        report.Report(done);
                    }
                    done++;
                    try
                    {
                        var t = TableInstaller.Fresh(scanned);
                        var r = CatalogLink.AutoLink(t, games);
                        if (
                            r
                            is CatalogLink.AutoLinkResult.Skipped
                                or CatalogLink.AutoLinkResult.NoGame
                        )
                        {
                            continue;
                        }
                        TableInstaller.SaveManifest(t);
                        touched.Add(t);
                        if (r == CatalogLink.AutoLinkResult.Linked)
                        {
                            n++;
                        }
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                    {
                        // Read-only folder or the file's in use: left for next time.
                    }
                }
                return (n, touched);
            });

            linking = false;
            AutoLinkProgress = "Reading the tables back…";
            if (changed.Count > 0)
            {
                RefreshTable([.. changed]);
            }
            ApplyLibraryMetadata();
            AutoLinkProgress = "";

            var left = _allInstalled.Where(IsUnlinked).ToList();
            var fixable = left.Count(i => i.CanRename);
            var gameOnly = left.Count(i => i.Table.Manifest.GameId != "");
            var message =
                (
                    linked == 0 ? "No more tables could be linked surely."
                    : linked == 1
                        ? "Linked 1 table to its catalog entry."
                    : $"Linked {linked} tables to their catalog entries."
                )
                + (
                    left.Count == 0
                        ? " Every table is linked."
                        : $"\\n\\n{left.Count} {(left.Count == 1 ? "table still isn't" : "tables still aren't")} linked to a catalog version. "
                            + (
                                gameOnly == 0 ? ""
                                : gameOnly == left.Count
                                    ? (left.Count == 1 ? "It's linked to its game" : "They're all linked to their game")
                                        + ", so pictures, add-ons and ROMs can be matched. "
                                : (gameOnly == 1 ? "1 of them is linked to its game" : $"{gameOnly} of them are linked to their game")
                                    + ", so pictures, add-ons and ROMs can be matched. "
                            )
                            + "AUTO-LINK only links VPX tables, and only when the author and version in the file point "
                            + "to one catalog table clearly."
                            + (
                                fixable > 0
                                    ? "\\n\\nFIX THEM NOW goes through them one at a time, the likeliest game first, "
                                        + "and you can stop whenever you like. LATER leaves them in My Tables, "
                                        + "where you can find them by name and use ⋯ → Fix table match…, or run AUTO-LINK again."
                                    : ""
                            )
                );
            var choice = await Ui.ChoiceAsync(
                "Auto-link tables",
                message,
                fixable > 0 ? ["FIX THEM NOW", "LATER"] : ["OK"]
            );
            if (fixable > 0 && choice == 0)
            {
                toFix =
                [
                    .. left.Where(i => i.CanRename)
                        .OrderBy(i => i.Title, StringComparer.OrdinalIgnoreCase),
                ];
            }
        }
        finally
        {
            IsAutoLinking = false;
            AutoLinkProgress = "";
        }

        if (toFix.Count > 0)
        {
            await FixUnlinkedNowAsync(toFix);
        }
    }

    // ---- Rules: The Pinball Primer's page for the machine and the catalog's instruction cards (My Tables → RULES) ----

    List<RuleSheets.PrimerEntry> _primer = [];

    internal async Task LoadRuleSheetsAsync()
    {
        _primer = await Task.Run(() => RuleSheets.LoadAsync());
        ApplyRules();
    }

    void ApplyRules()
    {
        foreach (var item in _allInstalled.Where(i => i.Table.IsVpx))
        {
            var m = item.Table.Manifest;
            var game = App.Catalog.CatalogGame(m.GameId);
            item.Rules = RuleSheets
                .LinksFor(game?.Name ?? m.GameName, game?.Year ?? m.Year, game, _primer)
                .Select(l => new RuleChoice(item, l.Label, l.Url))
                .ToList();
        }
    }
}
