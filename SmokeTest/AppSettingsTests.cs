using VrTableManager.Services;

namespace SmokeTest;

public class AppSettingsTests : SmokeBase
{
    [Fact]
    public void OldLobbySettingsAreMigratedAndRemoved()
    {
        var root = Smoke.NewRoot();
        var path = Path.Combine(root, "settings.json");
        File.WriteAllText(
            path,
            """
            {
              "LobbyCabinetMode": true,
              "LobbyPlayfieldScreen": "old-screen",
              "LobbyLoadingVideos": true,
              "ManagerExe": "old-manager.exe",
              "GodotDir": "old-godot",
              "CabinetUsesVpxFrontend": true,
              "SetupSection": "updates"
            }
            """
        );

        var settings = AppSettings.LoadFrom(path);
        var saved = File.ReadAllText(path);

        Check(
            settings.CurrentPlayMode == PlayMode.Cabinet
                && new AppSettings().CurrentPlayMode == PlayMode.Vr
                && new AppSettings { LastPlayMode = PlayMode.Desktop }.CurrentPlayMode == PlayMode.Desktop
                && settings.SetupSection == "vpx"
                && !saved.Contains("Lobby", StringComparison.OrdinalIgnoreCase)
                && !saved.Contains("ManagerExe", StringComparison.Ordinal)
                && !saved.Contains("GodotDir", StringComparison.Ordinal)
                && !saved.Contains("CabinetUsesVpxFrontend", StringComparison.Ordinal),
            "legacy Lobby preferences migrate the cabinet default and are removed from settings.json"
        );
    }
}
