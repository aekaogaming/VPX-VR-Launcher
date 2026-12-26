using Avalonia.Controls;
using CommunityToolkit.Mvvm.Input;
using VrTableManager.Lobby;
using VrTableManager.Models;
using VrTableManager.Services;

namespace VrTableManager.ViewModels;

/// <summary>A line of a card's ⋯ → Collections submenu: a collection (ticked when the table is in it) or "New collection…".</summary>
public sealed record CollectionChoice(InstalledItem Item, string? Name, bool IsIn)
{
    public bool IsNew => Name == null;
    public string Header => Name ?? "New collection…";
    public MenuItemToggleType ToggleType =>
        IsNew ? MenuItemToggleType.None : MenuItemToggleType.CheckBox;
}

/// <summary>Table collections are shared with the VR lobby; My Tables cards can add or remove tables from them.</summary>
public sealed partial class LibraryViewModel
{
    const string AnyCollection = "Any collection";
    static readonly string[] ReservedNames = [.. LobbyNav.Filters, AnyCollection];

    TableCollections _collections = new();

    SmartTable SmartTableOf(InstalledItem item) =>
        SmartTable.From(item.Table, CatalogGameOf(item), _stats, SearchEntryOf(item));

    /// <summary>Re-reads collections.json (the lobby never writes it, but another manager window could).</summary>
    void LoadCollections()
    {
        _collections = TableCollections.Load();
        ShowCollections();
    }

    /// <summary>Refreshes each card's collection submenu.</summary>
    void ShowCollections()
    {
        foreach (var item in _allInstalled)
        {
            item.CollectionChoices =
            [
                .. _collections.Collections.Select(c => new CollectionChoice(
                    item,
                    c.Name,
                    c.Contains(item.Table.TablePath)
                )),
                new CollectionChoice(item, null, false),
            ];
        }
    }

    /// <summary>Saves a collection change and refreshes the card menus.</summary>
    bool ChangeCollections(Action<TableCollections> change)
    {
        try
        {
            _collections = TableCollections.Mutate(change);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            App.Status.Text = "Couldn't save your collections: " + e.Message;
            ShowCollections();
            return false;
        }
        ShowCollections();
        return true;
    }

    [RelayCommand]
    async Task ChooseCollection(CollectionChoice choice)
    {
        var path = choice.Item.Table.TablePath;
        if (!choice.IsNew)
        {
            ChangeCollections(c => c.Set(choice.Name!, path, !choice.IsIn));
            return;
        }

        if (
            await AskCollectionNameAsync(
                "New collection",
                "",
                $"Name the new collection. {choice.Item.Title} goes in it, and the VR lobby shows it as a filter (B / Tab)."
            )
            is not { } name
        )
        {
            return;
        }

        string? made = null;
        var saved = ChangeCollections(c =>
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

    async Task<string?> AskCollectionNameAsync(string title, string initial, string message)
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
            else if (_collections.IsTaken(name, null, null))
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
