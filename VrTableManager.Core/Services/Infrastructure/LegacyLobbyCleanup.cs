namespace VrTableManager.Services;

/// <summary>Removes files owned by the former separate VR Lobby after its state has been migrated.</summary>
public static class LegacyLobbyCleanup
{
    public static void Run()
    {
        var data = AppSettings.DataDir;
        DeleteDirectory(Path.Combine(AppContext.BaseDirectory, "VrLobby"));
        DeleteDirectory(Path.Combine(AppContext.BaseDirectory, "DofBridge"));
        DeleteDirectory(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "VrTableManager",
            "godot"
        ));
        DeleteDirectory(Path.Combine(data, "vr-lobby"));
        DeleteDirectory(Path.Combine(data, "cabinet-cache"));
        DeleteDirectory(Path.Combine(data, "attract-audio"));

        // These prefixes were only used for images extracted for the old Lobby. Keep the catalog images used by
        // My Tables and Couch Mode, and all user artwork in each table's artwork folder.
        try
        {
            if (Directory.Exists(AppSettings.ArtworkCacheDir))
            {
                foreach (var file in Directory.EnumerateFiles(AppSettings.ArtworkCacheDir))
                {
                    var name = Path.GetFileName(file);
                    if (new[] { "vpx-", "bgvpx-", "bpvpx-", "b2s-" }
                        .Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                    {
                        try { File.Delete(file); }
                        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
                    }
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    static void DeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
