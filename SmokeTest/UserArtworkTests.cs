using VrTableManager.Models;
using VrTableManager.Services;

namespace SmokeTest;

public class UserArtworkTests
{
    [Fact]
    public void CardArtworkIsKeptPerTableAndCanBeRemoved()
    {
        var root = Smoke.NewRoot();
        var folder = Path.Combine(root, "artwork table");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, TableManifest.FileName), "{}");
        var vpx = Path.Combine(folder, "t.vpx");
        File.WriteAllBytes(vpx, [1]);
        var table = new InstalledTable(
            new TableManifest
            {
                GameId = "g1",
                GameName = "Art Table",
                VpxFile = "t.vpx",
                ImgUrl = "https://example.com/card.jpg",
            },
            vpx,
            folder
        );

        var picture = Path.Combine(root, "mine.PNG");
        File.WriteAllBytes(picture, [0x89, 0x50, 0x4E, 0x47, 1, 2, 3]);
        UserArtwork.Set(table, UserArtwork.Kind.Card, picture);
        var found = UserArtwork.Find(table, UserArtwork.Kind.Card);
        var key = UserArtwork.Key(table, UserArtwork.Kind.Card);
        var path = UserArtwork.PathOf(key!);
        var backglassPicture = Path.Combine(root, "couch-backglass.PNG");
        File.WriteAllBytes(backglassPicture, [0x89, 0x50, 0x4E, 0x47, 4, 5, 6]);
        UserArtwork.Set(table, UserArtwork.Kind.Backglass, backglassPicture);
        var backglassKey = UserArtwork.Key(table, UserArtwork.Kind.Backglass);
        var backglassPath = UserArtwork.PathOf(backglassKey!);
        var backglassFound = UserArtwork.Find(table, UserArtwork.Kind.Backglass);

        // Verify both selected images were copied correctly before testing removal.
        Assert.Equal(backglassPath, backglassFound);
        Assert.Equal(File.ReadAllBytes(backglassPicture), File.ReadAllBytes(backglassPath));
        Assert.Equal(path, found);
        Assert.Equal(File.ReadAllBytes(picture), File.ReadAllBytes(path));
        Assert.NotNull(key);
        Assert.Equal(path, UserArtwork.PathOf(key!));

        UserArtwork.Remove(table, UserArtwork.Kind.Card);
        UserArtwork.Remove(table, UserArtwork.Kind.Backglass);

        Assert.Null(UserArtwork.Find(table, UserArtwork.Kind.Backglass));
        Assert.Null(UserArtwork.Find(table, UserArtwork.Kind.Card));
    }
}
