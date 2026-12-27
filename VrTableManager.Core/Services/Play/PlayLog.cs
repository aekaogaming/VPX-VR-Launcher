namespace VrTableManager.Services;

/// <summary>Log for table launches and VPX integration work.</summary>
public static class PlayLog
{
    public static string LogPath => Path.Combine(AppSettings.DataDir, "play.log");

    public static void Log(string line)
    {
        try
        {
            File.AppendAllText(LogPath, $"{DateTime.Now:s} {line}{Environment.NewLine}");
        }
        catch
        { /* logging must never stop a launch */ }
    }
}
