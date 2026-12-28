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

    [Fact]
    public void NamedProfilesKeepLegacyDefaultDataAndIsolateVpxAppData()
    {
        const string roaming = @"C:\Users\Player\AppData\Roaming";
        const string local = @"C:\Users\Player\AppData\Local";
        var first = AppSettings.DataDirForProfile("default", roaming);
        var second = AppSettings.DataDirForProfile("secondary", roaming);
        Check(first == @"C:\Users\Player\AppData\Roaming\VrTableManager",
            "the default profile retains the existing settings and history folder");
        Check(second == @"C:\Users\Player\AppData\Roaming\VrTableManager\Profiles\secondary",
            "a named profile gets its own data folder");
        Check(AppSettings.VpxAppDataDirForProfile("default", first, roaming) == roaming
            && AppSettings.VpxLocalAppDataDirForProfile("default", first, local) == local,
            "the existing default VPX and plugin preferences stay in their original Windows folders");
        Check(AppSettings.VpxAppDataDirForProfile("secondary", second, roaming)
                == Path.Combine(second, "VpxAppData")
            && AppSettings.VpxLocalAppDataDirForProfile("secondary", second, local)
                == Path.Combine(second, "VpxLocalAppData"),
            "the second profile gets isolated roaming and local VPX/plugin configuration roots");
    }

    [Fact]
    public void ProfileArgumentsAcceptAWholeQuotedArgumentsString()
    {
        var oldData = Environment.GetEnvironmentVariable("VRTM_DATA_DIR");
        var oldProfile = Environment.GetEnvironmentVariable("VRTM_PROFILE_NAME");
        try
        {
            var remaining = AppSettings.ConfigureCommandLine(["--profile secondary"]);
            var expected = AppSettings.DataDirForProfile(
                "secondary",
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
            Check(remaining.Length == 0
                && Environment.GetEnvironmentVariable("VRTM_DATA_DIR") == expected
                && AppSettings.ProfileName == "secondary",
                "a quoted shortcut arguments string still selects the named profile");

            var custom = Path.Combine(Path.GetTempPath(), "vrtm custom profile");
            remaining = AppSettings.ConfigureCommandLine([$"--data-dir \"{custom}\""]);
            Check(remaining.Length == 0
                && Environment.GetEnvironmentVariable("VRTM_DATA_DIR") == Path.GetFullPath(custom)
                && AppSettings.ProfileName == "custom",
                "a quoted custom data folder with spaces remains one path");
        }
        finally
        {
            Environment.SetEnvironmentVariable("VRTM_DATA_DIR", oldData);
            Environment.SetEnvironmentVariable("VRTM_PROFILE_NAME", oldProfile);
        }
    }

    [Fact]
    public void ProfileArgumentsAreConsumedBeforeAvaloniaAndSelectTheRequestedDataRoot()
    {
        var oldData = Environment.GetEnvironmentVariable("VRTM_DATA_DIR");
        var oldProfile = Environment.GetEnvironmentVariable("VRTM_PROFILE_NAME");
        try
        {
            var remaining = AppSettings.ConfigureCommandLine(["--profile", "secondary", "--trace"]);
            var expected = AppSettings.DataDirForProfile(
                "secondary",
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
            Check(remaining.SequenceEqual(["--trace"])
                && Environment.GetEnvironmentVariable("VRTM_DATA_DIR") == expected
                && AppSettings.ProfileName == "secondary",
                "--profile is consumed by the launcher and selects a separate settings root");

            var custom = Path.Combine(Path.GetTempPath(), "vrtm-custom-profile");
            remaining = AppSettings.ConfigureCommandLine(["--data-dir", custom, "--profile", "ignored", "--other"]);
            Check(remaining.SequenceEqual(["--other"])
                && Environment.GetEnvironmentVariable("VRTM_DATA_DIR") == Path.GetFullPath(custom)
                && AppSettings.ProfileName == "custom",
                "--data-dir selects an explicit isolated profile location");
        }
        finally
        {
            Environment.SetEnvironmentVariable("VRTM_DATA_DIR", oldData);
            Environment.SetEnvironmentVariable("VRTM_PROFILE_NAME", oldProfile);
        }
    }

}
