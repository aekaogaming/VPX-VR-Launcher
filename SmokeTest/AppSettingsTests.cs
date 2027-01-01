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
        Check(first == @"C:\Users\Player\AppData\Roaming\BGFXPinballGizzard-Puke Edition",
            "the default profile uses the new branded settings and history folder");
        Check(second == @"C:\Users\Player\AppData\Roaming\BGFXPinballGizzard-Puke Edition\Profiles\secondary",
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
    public void LegacyAppDataFolderIsMigratedWithoutLosingExistingSettings()
    {
        var root = Smoke.NewRoot();
        var legacy = Path.Combine(root, "VrTableManager");
        var current = Path.Combine(root, "BGFXPinballGizzard-Puke Edition");
        Directory.CreateDirectory(Path.Combine(legacy, "Profiles", "secondary"));
        File.WriteAllText(Path.Combine(legacy, "settings.json"), "primary settings");
        File.WriteAllText(Path.Combine(legacy, "Profiles", "secondary", "settings.json"), "secondary settings");

        AppSettings.MigrateLegacyDataDirectory(root);

        Check(File.ReadAllText(Path.Combine(current, "settings.json")) == "primary settings"
            && File.ReadAllText(Path.Combine(current, "Profiles", "secondary", "settings.json")) == "secondary settings"
            && !Directory.Exists(legacy),
            "the old launcher folder and all profiles move to the branded folder intact");
    }

    [Fact]
    public void ExistingBrandedAppDataIsMergedWithoutOverwritingEitherVersion()
    {
        var root = Smoke.NewRoot();
        var legacy = Path.Combine(root, "VrTableManager");
        var current = Path.Combine(root, "BGFXPinballGizzard-Puke Edition");
        Directory.CreateDirectory(legacy);
        Directory.CreateDirectory(current);
        File.WriteAllText(Path.Combine(legacy, "old-only.json"), "old");
        File.WriteAllText(Path.Combine(legacy, "settings.json"), "legacy");
        File.WriteAllText(Path.Combine(current, "settings.json"), "current");

        AppSettings.MigrateLegacyDataDirectory(root);

        Check(File.ReadAllText(Path.Combine(current, "old-only.json")) == "old"
            && File.ReadAllText(Path.Combine(current, "settings.json")) == "current"
            && File.Exists(Path.Combine(legacy, "settings.json")),
            "missing legacy files are merged while conflicting files remain untouched");
    }

    [Fact]
    public void ProfileArgumentsAcceptAWholeQuotedArgumentsString()
    {
        var oldData = Environment.GetEnvironmentVariable("PG_PE_DATA_DIR");
        var oldProfile = Environment.GetEnvironmentVariable("PG_PE_PROFILE_NAME");
        try
        {
            var remaining = AppSettings.ConfigureCommandLine(["--profile secondary"]);
            var expected = AppSettings.DataDirForProfile(
                "secondary",
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
            Check(remaining.Length == 0
                && Environment.GetEnvironmentVariable("PG_PE_DATA_DIR") == expected
                && AppSettings.ProfileName == "secondary",
                "a quoted shortcut arguments string still selects the named profile");

            var custom = Path.Combine(Path.GetTempPath(), "pg-pe custom profile");
            remaining = AppSettings.ConfigureCommandLine([$"--data-dir \"{custom}\""]);
            Check(remaining.Length == 0
                && Environment.GetEnvironmentVariable("PG_PE_DATA_DIR") == Path.GetFullPath(custom)
                && AppSettings.ProfileName == "custom",
                "a quoted custom data folder with spaces remains one path");
        }
        finally
        {
            Environment.SetEnvironmentVariable("PG_PE_DATA_DIR", oldData);
            Environment.SetEnvironmentVariable("PG_PE_PROFILE_NAME", oldProfile);
        }
    }

    [Fact]
    public void ProfileArgumentsAreConsumedBeforeAvaloniaAndSelectTheRequestedDataRoot()
    {
        var oldData = Environment.GetEnvironmentVariable("PG_PE_DATA_DIR");
        var oldProfile = Environment.GetEnvironmentVariable("PG_PE_PROFILE_NAME");
        try
        {
            var remaining = AppSettings.ConfigureCommandLine(["--profile", "secondary", "--trace"]);
            var expected = AppSettings.DataDirForProfile(
                "secondary",
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
            Check(remaining.SequenceEqual(["--trace"])
                && Environment.GetEnvironmentVariable("PG_PE_DATA_DIR") == expected
                && AppSettings.ProfileName == "secondary",
                "--profile is consumed by the launcher and selects a separate settings root");

            var custom = Path.Combine(Path.GetTempPath(), "pg-pe-custom-profile");
            remaining = AppSettings.ConfigureCommandLine(["--data-dir", custom, "--profile", "ignored", "--other"]);
            Check(remaining.SequenceEqual(["--other"])
                && Environment.GetEnvironmentVariable("PG_PE_DATA_DIR") == Path.GetFullPath(custom)
                && AppSettings.ProfileName == "custom",
                "--data-dir selects an explicit isolated profile location");
        }
        finally
        {
            Environment.SetEnvironmentVariable("PG_PE_DATA_DIR", oldData);
            Environment.SetEnvironmentVariable("PG_PE_PROFILE_NAME", oldProfile);
        }
    }

    [Fact]
    public void IsolatedVpxProfileGetsPluginsAndPluginEnableSettingsWithoutReplacingItsOtherSettings()
    {
        var root = Smoke.NewRoot();
        var sourceRoaming = Path.Combine(root, "source", "VPinballX");
        var targetRoaming = Path.Combine(root, "secondary", "VPinballX");
        var sourceLocal = Path.Combine(root, "source-local", "VPinballX");
        var targetLocal = Path.Combine(root, "secondary-local", "VPinballX");
        var sourceVersion = Path.Combine(sourceRoaming, "10.9");
        var targetVersion = Path.Combine(targetRoaming, "10.9");
        Directory.CreateDirectory(Path.Combine(sourceVersion, "plugins"));
        Directory.CreateDirectory(Path.Combine(sourceVersion, "scripts"));
        Directory.CreateDirectory(targetVersion);
        File.WriteAllText(Path.Combine(sourceVersion, "plugins", "A86Leaderboard.dll"), "plugin");
        File.WriteAllText(Path.Combine(sourceVersion, "scripts", "A86Leaderboard.vbs"), "script");
        File.WriteAllText(Path.Combine(sourceVersion, "VPinballX.ini"),
            "[Plugin.A86Leaderboard]\r\nEnable = 1\r\nMode = primary\r\n[Player]\r\nWidth = 100\r\n");
        File.WriteAllText(Path.Combine(targetVersion, "VPinballX.ini"),
            "[Plugin.A86Leaderboard]\r\nEnable = 0\r\nMode = secondary\r\n[Player]\r\nWidth = 200\r\n");
        Directory.CreateDirectory(sourceLocal);
        File.WriteAllText(Path.Combine(sourceLocal, "plugin-state.json"), "state");

        VpxProfileAssets.SeedFromRoots(sourceRoaming, targetRoaming, sourceLocal, targetLocal);

        var settings = IniFile.Read(Path.Combine(targetVersion, "VPinballX.ini"));
        Check(File.Exists(Path.Combine(targetVersion, "plugins", "A86Leaderboard.dll"))
            && File.Exists(Path.Combine(targetVersion, "scripts", "A86Leaderboard.vbs"))
            && File.Exists(Path.Combine(targetLocal, "plugin-state.json"))
            && settings[("Plugin.A86Leaderboard", "Enable")] == "1"
            && settings[("Plugin.A86Leaderboard", "Mode")] == "secondary"
            && settings[("Player", "Width")] == "200",
            "the secondary VPX profile receives installed plugin files and enable flags while retaining its own options");
    }

    [Fact]
    public void PluginSettingsAreSeededWithoutCopyingThePrimaryPlayersSettings()
    {
        var root = Smoke.NewRoot();
        var source = Path.Combine(root, "source.ini");
        var target = Path.Combine(root, "target.ini");
        File.WriteAllText(source,
            "[Plugin.Custom]\r\nEnable = 1\r\nOption = source\r\n[Player]\r\nWidth = 100\r\n");
        VpxProfileAssets.SeedFromRoots(
            Path.GetDirectoryName(source)!,
            Path.Combine(root, "target-roaming"),
            Path.Combine(root, "missing-local"),
            Path.Combine(root, "target-local"));
        // Exercise the same merge path directly by placing the INI in matching roots.
        var sourceRoot = Path.Combine(root, "src");
        var targetRoot = Path.Combine(root, "dst");
        Directory.CreateDirectory(sourceRoot);
        File.Copy(source, Path.Combine(sourceRoot, "VPinballX.ini"));
        VpxProfileAssets.SeedFromRoots(sourceRoot, targetRoot,
            Path.Combine(root, "missing-local"), Path.Combine(root, "target-local"));
        var copied = IniFile.Read(Path.Combine(targetRoot, "VPinballX.ini"));
        Check(copied[("Plugin.Custom", "Enable")] == "1"
            && copied[("Plugin.Custom", "Option")] == "source"
            && !copied.ContainsKey(("Player", "Width")),
            "only plugin sections are copied when the secondary profile has no VPX INI yet");
    }

}
