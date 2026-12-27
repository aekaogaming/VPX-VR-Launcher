using CommunityToolkit.Mvvm.Input;
using VrTableManager.Services;

namespace VrTableManager.ViewModels;

// My Tables card artwork: a user's own picture takes priority over catalog and table artwork.
public sealed partial class ArtworkViewModel(MainViewModel app) : ChildViewModel(app)
{
    static string Pictures => string.Join(";", UserArtwork.PictureExts.Select(e => "*" + e));
    static string PicturesFolder => Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);

    [RelayCommand]
    Task ChooseCardArt(InstalledItem item) =>
        ChooseArtAsync(item, UserArtwork.Kind.Card);

    [RelayCommand]
    Task ChooseBackglassArt(InstalledItem item) =>
        ChooseArtAsync(item, UserArtwork.Kind.Backglass);

    async Task ChooseArtAsync(InstalledItem item, UserArtwork.Kind kind)
    {
        var target = kind == UserArtwork.Kind.Card ? "My Tables card" : "Couch Mode backglass";
        if (await Ui.PickFileAsync(
                $"Choose a picture for {target} ({item.Title})",
                Pictures,
                startFolder: PicturesFolder
            ) is not { } file)
        {
            return;
        }

        try
        {
            UserArtwork.Set(item.Table, kind, file);
        }
        catch (Exception e)
        {
            App.Status.Text = $"Couldn't use that picture: {e.Message}";
            return;
        }

        RefreshArtwork(item.Table.TablePath);
        App.Status.Text = $"{item.Title} now uses your {target} picture.";
    }

    [RelayCommand]
    void RemoveUserArtwork(InstalledItem item)
    {
        try
        {
            UserArtwork.Remove(item.Table, UserArtwork.Kind.Card);
            UserArtwork.Remove(item.Table, UserArtwork.Kind.Backglass);
        }
        catch (Exception e)
        {
            App.Status.Text = "Couldn't remove your picture: " + e.Message;
            return;
        }

        RefreshArtwork(item.Table.TablePath);
        App.Status.Text = $"{item.Title} is back to the catalog's and the table's own picture.";
    }

    [RelayCommand]
    void OpenArtworkFolder(InstalledItem item) =>
        Ui.OpenExternal(Directory.CreateDirectory(UserArtwork.FolderFor(item.Table)).FullName);

    void RefreshArtwork(string tablePath)
    {
        foreach (var item in App.Library.AllInstalled.Where(i =>
            string.Equals(i.Table.TablePath, tablePath, StringComparison.OrdinalIgnoreCase)))
        {
            item.RefreshUserArtwork();
        }
    }
}
