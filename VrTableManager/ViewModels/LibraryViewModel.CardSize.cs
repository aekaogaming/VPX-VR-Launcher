using CommunityToolkit.Mvvm.ComponentModel;
using VrTableManager.Services;

namespace VrTableManager.ViewModels;

// My Tables → SIZE: large cards (the original), medium or small, remembered in settings.
public sealed partial class LibraryViewModel
{
    public string[] CardSizes { get; } = ["Large", "Medium", "Small"];

    [
        ObservableProperty,
        NotifyPropertyChangedFor(
            nameof(CardWidth),
            nameof(CardArtHeight),
            nameof(ShowCardArt),
            nameof(ShowCardDetails),
            nameof(BadgesOnArt),
            nameof(BadgesInText),
            nameof(PlayLabel)
        )
    ]
    public partial string CardSize { get; set; } = "Large";

    partial void OnCardSizeChanged(string value)
    {
        if (!CardSizes.Contains(value))
        {
            CardSize = "Large";
            return;
        }
        foreach (var i in _allInstalled)
            i.Compact = IsCompactCards;
        if (Settings.CardSize == value)
            return;
        Settings.CardSize = value;
        Settings.Save();
    }

    internal override void LoadSettings(AppSettings s)
    {
        CardSize = s.CardSize;
        // Restore the last My Tables filter before collections are loaded. The collection list validates
        // the saved name after it is read; suppress the normal change handler until then.
        _refillingChoices = true;
        try
        {
            InstalledFilter = string.IsNullOrWhiteSpace(s.LibraryFilter) ? "All" : s.LibraryFilter;
        }
        finally
        {
            _refillingChoices = false;
        }
    }

    /// <summary>Below Large, a card's buttons are just Play and MORE; the rest move into MORE's menu (narrow cards got tall otherwise).</summary>
    public bool IsCompactCards => CardSize != "Large";

    /// <summary>Card width in px. Card width in px.</summary>
    public double CardWidth =>
        CardSize switch
        {
            "Medium" => 480,
            "Small" => 360,
            _ => 620,
        };
    public double CardArtHeight =>
        CardSize switch
        {
            "Medium" => 180,
            "Small" => 150,
            _ => 220,
        };
    public bool ShowCardArt => true;

    /// <summary>Large cards keep their badges on the picture; on narrower ones () they would overlap, so they get a row of their own.</summary>
    // Keep engine and add-on status badges in the details column at every card size.
    // Overlaying them on the artwork in Large mode makes the icons jump position when size changes.
    public bool BadgesOnArt => false;
    public bool BadgesInText => true;

    /// <summary>Small cards leave out the longer lines (disk use, add-on versions, why a ROM can't be downloaded); the badges still say what's installed.</summary>
    public bool ShowCardDetails => CardSize != "Small";

    /// <summary>Small cards are too narrow for the full label beside the ⋯ button.</summary>
    public string PlayLabel =>
        CardSize == "Small"
            ? "▶  PLAY"
            : App.Play?.Mode switch
            {
                // Narrower cards don't fit the longer two beside the ⋯ button.
                PlayMode.Desktop => CardSize == "Medium" ? "▶  DESKTOP" : "▶  PLAY ON DESKTOP",
                PlayMode.Cabinet => CardSize == "Medium" ? "▶  CABINET" : "▶  PLAY ON CABINET",
                _ => "▶  PLAY IN VR",
            };

    internal void PlayModeChanged() => OnPropertyChanged(nameof(PlayLabel));
}
