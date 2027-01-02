using Avalonia.Controls;
using CommunityToolkit.Mvvm.Input;
using VrTableManager.Services;
using VrTableManager.Models;

namespace VrTableManager.ViewModels;

/// <summary>A collection option in a table card's ADD popup.</summary>
public sealed record CollectionChoice(InstalledItem Item, string? Name, bool IsIn)
{
    public bool IsNew => Name == null;
    public string Header => Name ?? "Create New Collection…";
    public MenuItemToggleType ToggleType => IsNew ? MenuItemToggleType.None : MenuItemToggleType.CheckBox;
}

/// <summary>Table collections are managed from My Tables cards.</summary>
public sealed partial class LibraryViewModel
{
    const string AnyCollection = "Any collection";
    const string UpdatesFilter = "Updates";
    static readonly string[] ReservedNames = [.. TableNavigation.Filters, AnyCollection, UpdatesFilter];

    TableCollections _collections = new();
    readonly SemaphoreSlim _collectionWrite = new(1, 1);

    SmartTable SmartTableOf(InstalledItem item) =>
        SmartTable.From(item.Table, CatalogGameOf(item), _stats, SearchEntryOf(item));

    void LoadCollections()
    {
        _collections = TableCollections.Load();
        RefreshCollectionFilters();
        ShowCollections();
    }

    void RefreshCollectionFilters()
    {
        // Keep the selected value across the ItemsSource reset. Clearing the ListBox items can clear
        // its two-way SelectedItem binding, so restore and notify it after the choices are rebuilt.
        var selected = InstalledFilter;
        var restored = "All";
        _refillingChoices = true;
        try
        {
            // Clearing ItemsSource can push a transient null SelectedItem through the TwoWay binding.
            // Keep the guard active for the entire reset so that null cannot overwrite the saved filter.
            InstalledFilters.Clear();
            InstalledFilters.Add("All");
            InstalledFilters.Add("Favourites");
            InstalledFilters.Add("Recently played");
            // Keep Updates available even while the catalogue check is pending or has failed.
            // Hiding it at a zero count makes a detection regression impossible to inspect from the UI.
            InstalledFilters.Add(UpdatesFilter);
            foreach (var collection in _collections.Collections)
            {
                InstalledFilters.Add(collection.Name);
            }

            restored = InstalledFilters.Contains(selected, StringComparer.OrdinalIgnoreCase) ? selected : "All";
            InstalledFilter = restored;
            OnPropertyChanged(nameof(InstalledFilter));
        }
        finally
        {
            _refillingChoices = false;
        }

        // A removed/renamed collection falls back to All and must update the persisted setting too.
        if (Settings.LibraryFilter != restored)
        {
            Settings.LibraryFilter = restored;
            Settings.Save();
        }
        InstalledFilterChanged(restored);
    }

    void ShowCollections(InstalledItem? only = null)
    {
        IEnumerable<InstalledItem> items = only == null ? _allInstalled : [only];
        foreach (var item in items)
        {
            item.CollectionChoices =
            [
                .. _collections.Collections.Select(c => new CollectionChoice(
                    item, c.Name, c.Contains(item.Table.TablePath)
                )),
                new CollectionChoice(item, null, false),
            ];
        }
    }

    /// <summary>
    /// Saves collection changes away from the UI thread. A normal membership toggle refreshes only that card's
    /// choices; it deliberately does not rebuild Installed or the virtualized card rows, so scrolling stays put.
    /// </summary>
    async Task<bool> ChangeCollectionsAsync(Action<TableCollections> change, InstalledItem? onlyItem = null)
    {
        await _collectionWrite.WaitAsync();
        try
        {
            var updated = await Task.Run(() => TableCollections.Mutate(change));
            _collections = updated;

            if (onlyItem == null)
            {
                // Names changed: update the filter buttons and every card's menu. If the selected collection
                // was deleted or renamed, RefreshCollectionFilters selects All and the normal filter handler runs.
                RefreshCollectionFilters();
                ShowCollections();
            }
            else
            {
                // Membership changed: don't touch the card list or its scroll position.
                ShowCollections(onlyItem);
            }

            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            App.Status.Text = "Couldn't save your collections: " + e.Message;
            ShowCollections(onlyItem);
            return false;
        }
        finally
        {
            _collectionWrite.Release();
        }
    }

    [RelayCommand]
    async Task ChooseCollection(CollectionChoice choice)
    {
        var path = choice.Item.Table.TablePath;
        if (!choice.IsNew)
        {
            // Read the current membership inside Mutate, rather than relying on a possibly stale menu snapshot.
            // Mutate re-reads under its cross-process lock, so rapid changes stay consistent.
            await ChangeCollectionsAsync(
                c => c.Set(choice.Name!, path, !c.Contains(choice.Name!, path)),
                choice.Item
            );
            return;
        }

        if (_collections.Collections.Count >= TableCollections.MaxCollections)
        {
            App.Status.Text = $"You can create up to {TableCollections.MaxCollections} collections. Delete one before creating another.";
            return;
        }

        if (await AskCollectionNameAsync(
            "New collection", "",
            $"Name the new collection. {choice.Item.Title} goes in it, and it appears as a filter in My Tables."
        ) is not { } name)
        {
            return;
        }

        string? made = null;
        var saved = await ChangeCollectionsAsync(c =>
        {
            made = c.Create(name, ReservedNames);
            if (made != null)
            {
                c.Set(made, path, true);
            }
        });
        if (saved && made == null)
        {
            App.Status.Text = $"The name “{name}” is already taken; nothing was added.";
        }
    }

    [RelayCommand]
    async Task ManageCollections()
    {
        while (_collections.Collections.Count > 0)
        {
            var selected = await Ui.PickAsync<string>(
                "Manage Collections", "Choose a collection to rename or delete.",
                _ => _collections.Collections.Select(c => (c.Name, c.Name)).ToList(), "SELECT"
            );
            if (selected == null)
            {
                return;
            }

            var action = await Ui.ChoiceAsync(
                selected, "What would you like to do with this collection?",
                ["Rename…", "Delete", "Done"]
            );
            if (action == 0)
            {
                if (await AskCollectionNameAsync(
                    "Rename Collection", selected, "Enter a new name for this collection.", selected
                ) is { } newName)
                {
                    await ChangeCollectionsAsync(c => c.Rename(selected, newName, ReservedNames));
                }
            }
            else if (action == 1)
            {
                if (await Ui.ConfirmAsync(
                    "Delete Collection",
                    $"Delete “{selected}”? Its table memberships and navigation button will be removed. The tables themselves will not be deleted.",
                    "DELETE"
                ))
                {
                    await ChangeCollectionsAsync(c => c.Delete(selected));
                }
            }
            else
            {
                return;
            }
        }

        App.Status.Text = "You don't have any collections yet.";
    }

    async Task<string?> AskCollectionNameAsync(
        string title, string initial, string message, string? exceptCollection = null
    )
    {
        var prompt = message;
        while (true)
        {
            var typed = await Ui.AskTextAsync(title, prompt, initial, "SAVE");
            if (typed == null)
            {
                return null;
            }

            var name = TableCollections.CleanName(typed);
            if (name == null)
            {
                prompt = message + "\n\nThe name can't be blank.";
            }
            else if (
                ReservedNames.Contains(name, StringComparer.OrdinalIgnoreCase)
                || SmartCollections.FindBuiltIn(name) != null
            )
            {
                prompt = message + $"\n\n“{name}” is already reserved. Pick another name.";
            }
            else if (_collections.IsTaken(
                name, null, exceptCollection == null ? null : _collections.Find(exceptCollection)
            ))
            {
                prompt = message + $"\n\nThere's already a collection called “{name}”.";
            }
            else
            {
                return name;
            }

            initial = typed;
        }
    }
}
