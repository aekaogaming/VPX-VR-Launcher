using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using VrTableManager.Services;

namespace VrTableManager.ViewModels;

// My Tables' A–Z rail (see LetterRails).
public sealed partial class LibraryViewModel
{
    public ObservableCollection<LetterChoice> InstalledLetters { get; } = [];

    [ObservableProperty]
    public partial bool ShowInstalledLetters { get; set; }

    void UpdateInstalledLetters(bool alphabetical)
    {
        var isCollection = _collections.Find(InstalledFilter) != null;
        // A custom collection is an intentional, alphabetically sorted view: show its rail even
        // when it contains fewer than the usual 20-table threshold (including a single table).
        ShowInstalledLetters = alphabetical
            && (isCollection ? Installed.Count > 0 : Installed.Count >= LetterRails.From);
        LetterRails.Fill(InstalledLetters, Installed.Select(i => i.Title));
    }

    /// <summary>Lights the rail's letters for the cards on screen.</summary>
    public void SetActiveLetters(IReadOnlySet<string> letters) =>
        LetterRails.SetActive(InstalledLetters, letters);

    /// <summary>
    /// The card a letter jumps to: the letter's first table.
    /// </summary>
    public InstalledItem? FirstInstalledAt(string letter) =>
        Installed.FirstOrDefault(i => TableNavigation.LetterOf(i.Title) == letter);
}
