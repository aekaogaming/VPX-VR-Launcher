using System.Text.Json;
using System.Text.Json.Serialization;

namespace VrTableManager.Services;

public sealed class AppSettings
{
    static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    public string VpxDir { get; set; } = Path.Combine(Home, "VPinball", "VPinballX");

    /// <summary>
    /// The table folder new tables install (and import) into: Setup's "install here" one. My Tables
    /// list the tables in it and in <see cref="OtherTablesDirs"/> alike.
    /// </summary>
    public string TablesDir { get; set; } = Path.Combine(Home, "VPinball", "Tables");

    /// <summary>
    /// More folders holding tables (another drive, say, when the first fills up), besides <see cref="TablesDir"/>.
    /// Their tables are listed, played, updated and given add-ons where they are; only new installs go elsewhere.
    /// </summary>
    public List<string> OtherTablesDirs { get; set; } = [];

    /// <summary>Every table folder, the install one first, each once.</summary>
    [JsonIgnore]
    public List<string> AllTablesDirs
    {
        get
        {
            var all = new List<string>();
            foreach (var d in OtherTablesDirs.Prepend(TablesDir))
            {
                if (!string.IsNullOrWhiteSpace(d) && !all.Any(a => SamePath(a, d)))
                {
                    all.Add(d);
                }
            }
            return all;
        }
    }

    /// <summary>
    /// <paramref name="folder"/> is one of the table folders themselves (where loose .vpx files share a folder), not
    /// a table's own folder inside one.
    /// </summary>
    public bool IsTablesRoot(string folder) => AllTablesDirs.Any(d => SamePath(d, folder));

    static bool SamePath(string a, string b)
    {
        try
        {
            return string.Equals(
                Path.GetFullPath(a).TrimEnd('\\', '/'),
                Path.GetFullPath(b).TrimEnd('\\', '/'),
                StringComparison.OrdinalIgnoreCase
            );
        }
        catch (Exception e)
            when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }
    /// <summary>How many table/ROM downloads run at the same time (1–4); the rest queue.</summary>
    public int MaxParallelDownloads { get; set; } = 2;

    /// <summary>
    /// Once a download is installed, delete the file your browser saved (in your Downloads folder, or wherever you
    /// pointed I SAVED IT). A failed install keeps the file, so you can try again with it.
    /// </summary>
    public bool DeleteDownloadsAfterInstall { get; set; } = true;
    public bool HideAdult { get; set; } = true;

    /// <summary>The order Get Tables starts in: one of the names in its sort list.</summary>
    public string CatalogDefaultSort { get; set; } = "Recently updated";

    /// <summary>
    /// Also install and update to VPX's nightly BGFX builds (built from every change to its master branch) when
    /// they're newer than the newest release. Untested by the VPX team; on by default.
    /// </summary>
    public bool VpxUseNightlyBuilds { get; set; } = true;

    /// <summary>
    /// The VPX build the player picked from the Setup tab's build list (often an older one, when a newer build broke
    /// something). While it's installed, newer builds aren't offered as updates; INSTALL / UPDATE VPX clears it.
    /// </summary>
    public string? VpxKeptBuild { get; set; }

    /// <summary>Where the main window was when the app last closed, so it opens there again. Null until then.</summary>
    public WindowPlacement? MainWindow { get; set; }

    /// <summary>0 = runtime default, otherwise 72/80/90/120.</summary>
    public int VrRefreshRate { get; set; }

    /// <summary>Meta Quest Link's spacewarp before VR launches: "Leave as is", "Off" or "Auto" (<see cref="MetaAsw"/>).</summary>
    public string MetaAswMode { get; set; } = "Leave as is";

    /// <summary>Your height (cm), for the VR lockbar height (<see cref="VrFit"/>). Null until entered.</summary>
    public double? VrPlayerHeightCm { get; set; }

    /// <summary>How VR tables are sized: <see cref="VrFit.SizeReal"/>, <see cref="VrFit.SizeSame"/> or <see cref="VrFit.SizeVpx"/>. Real size until the player picks.</summary>
    public string VrTableSizing { get; set; } = VrFit.SizeReal;

    /// <summary>
    /// The player saved a fit (FIT EVERY TABLE TO ME). Until then VR launches get a real cabinet's values for any not
    /// set; after, an empty value means VPX's own default (<see cref="VrFit.LaunchSettings"/>). RESET TO DEFAULTS clears it.
    /// </summary>
    public bool VrFitSaved { get; set; }

    /// <summary>
    /// Fit VR to me is off: VR launches add nothing for where and how big tables are, and a table's height moved in the
    /// headset isn't kept for that table alone, so VPX places every table exactly as it does without the app
    /// (<see cref="VrFit.LaunchSettings"/>). Turning it on clears the fit's values from the VR settings file.
    /// </summary>
    public bool VrFitByVpx { get; set; }

    /// <summary>The horizontal correction applied to VPX's VR TableX position (cm; negative left, positive right).</summary>
    public double VrTableXOffsetCm { get; set; }

    /// <summary>The lockbar width every table gets in <see cref="VrFit.SizeSame"/> mode (cm); a WPC table's real one.</summary>
    public double VrSameLockbarWidthCm { get; set; } = 57.1;

    /// <summary>Show and type VR fit lengths in feet and inches.</summary>
    public bool VrUseInches { get; set; }

    /// <summary>Before a VR launch, warn when the active OpenXR runtime is SteamVR (an extra layer for a Quest).</summary>
    public bool WarnSteamVrRuntime { get; set; } = true;

    /// <summary>
    /// Whether VR and desktop table launches apply the manager's VPX settings files and per-launch INI overrides.
    /// Off, VPX loads its own VPinballX.ini without the manager layering a settings file over it.
    /// </summary>
    public bool ApplyVpxSettings { get; set; } = true;

    /// <summary>
    /// Desktop play turns off VPX's bloom ([Player] ForceBloomOff = 1) for each launch, on top of the player's own
    /// settings (<see cref="VpxIniLayers.Build"/>). Off: VPX's own setting decides. VR play has its own bloom setting
    /// in the VR graphics panel (<see cref="VpxGraphics.Bloom"/>).
    /// </summary>
    public bool DesktopBloomOff { get; set; }

    /// <summary>
    /// VR play uses the VR graphics panel's settings (render scale, AA, reflections…) on top of the player's own
    /// VPinballX.ini. Off: those are left out of every VR launch, so VPX's own graphics settings decide; the panel's
    /// values are kept for turning it back on (<see cref="VpxIniLayers"/>).
    /// </summary>
    public bool UseVrGraphics { get; set; } = true;

    /// <summary>
    /// Where a key set on Setup → Controls is saved (<see cref="VpxKeyMap.Set"/>): the player's own VPinballX.ini (desktop
    /// and VR), or the VR or desktop overrides only.
    /// </summary>
    public ControlsTarget ControlsTarget { get; set; } = ControlsTarget.Everywhere;

    /// <summary>
    /// Tables with a hand-set VR room switch in their script (VRRoom = 0 / 1) get it set for the mode being
    /// played: on in VR, off on the desktop (<see cref="VrRoomSwitch"/>). Off: every table plays as it came.
    /// </summary>
    public bool AutoVrRoom { get; set; } = true;

    /// <summary>
    /// Ask before a VR launch to fix a table's backglass or DMD in its file (<see cref="VrDmdFix"/>). Off: never asked,
    /// and MORE offers the fix instead.
    /// </summary>
    public bool OfferTableFixes { get; set; } = true;

    /// <summary>Whether VPX uses its built-in PinMAME; retained internally for PINemHi launch handling.</summary>
    public bool UseBuiltInPinmame { get; set; } = true;

    /// <summary>
    /// PINemHi (pinemhi.com) takes part in launches (<see cref="Pinemhi"/>): for every table with
    /// <see cref="PinemhiAllTables"/>, else those switched on themselves. Off: no table uses it.
    /// </summary>
    public bool PinemhiEnabled { get; set; }

    /// <summary>The folder the player installed PINemHi in.</summary>
    public string PinemhiDir { get; set; } = "";

    /// <summary>Use PINemHi for every table, except those switched off themselves.</summary>
    public bool PinemhiAllTables { get; set; }

    /// <summary>The in-table leaderboard panel in VR: "Left" or "Right" of the table, or "Off".</summary>
    public string PinemhiPanel { get; set; } = "Off";

    /// <summary>The play mode last picked on My Tables. Null until one is picked.</summary>
    public PlayMode? LastPlayMode { get; set; }

    /// <summary>
    /// The mode tables are played in: the last one picked, else VR.
    /// </summary>
    [JsonIgnore]
    public PlayMode CurrentPlayMode =>
        LastPlayMode ?? PlayMode.Vr;

    /// <summary>The manager opens straight into couch mode (full screen, for a controller).</summary>
    public bool StartInCouchMode { get; set; }

    /// <summary>
    /// How far the table manager is turned clockwise (0, 90 or 270), for a screen that stands sideways while
    /// Windows shows it as landscape. Couch mode has <see cref="CouchScreenTurn"/>.
    /// </summary>
    public int ScreenTurn { get; set; }

    /// <summary>The same as <see cref="ScreenTurn"/>, for couch mode.</summary>
    public int CouchScreenTurn { get; set; }

    /// <summary>
    /// The buttons set up in VPX (flippers, magna-save, Start…) also move around the manager and open its menus, from
    /// a keyboard or a game controller (<c>ButtonNavigator</c>).
    /// </summary>
    public bool ButtonNavigation { get; set; } = true;

    /// <summary>How big the cards in My Tables are: "Large", "Medium", "Small" or "Text" (no pictures).</summary>
    public string CardSize { get; set; } = "Large";

    /// <summary>
    /// The My Tables Collection filter's last choice, so it's still chosen when the app starts again: its kind ("Mine",
    /// "Ready" or "Saved"; empty for Any collection) and <see cref="LibraryCollection"/>, its name. Collections have no
    /// ID of their own, only a name; one that's gone by then (deleted, or renamed in another manager window) falls back
    /// to Any collection.
    /// </summary>
    public string LibraryCollectionKind { get; set; } = "";

    /// <summary>The name of the collection in <see cref="LibraryCollectionKind"/>; empty for Any collection.</summary>
    public string LibraryCollection { get; set; } = "";

    /// <summary>
    /// My Tables' last choice of All / Favourites / Updates / Most played / Recently played / Linked / Not linked, so it's still
    /// chosen when the app starts again. One the app no longer offers falls back to All.
    /// </summary>
    public string LibraryFilter { get; set; } = "All";

    /// <summary>The Setup section that was showing last ("vpx", "headset", …), so Setup opens there again.</summary>
    public string SetupSection { get; set; } = "vpx";

    /// <summary>Tables (by path) whose PuP DMD fix (<see cref="VrDmdFix"/>) the user said not to ask about again.</summary>
    public List<string> DmdFixDeclined { get; set; } = [];

    /// <summary>A table was copied to a new path: the choices made for it go along.</summary>
    public void MoveTablePaths(string from, string to)
    {
        foreach (var list in new[] { DmdFixDeclined })
        {
            var i = list.FindIndex(p => string.Equals(p, from, StringComparison.OrdinalIgnoreCase));
            if (i >= 0)
            {
                list[i] = to;
            }
        }
    }

    /// <summary>
    /// For tracking a problem down: after a VPX table crashes or closes within seconds, a window shows what VPX
    /// logged. Off, My Tables says in one line that it stopped. (A new name, so it starts off for everyone:
    /// older versions saved theirs as on whether or not it was picked.)
    /// </summary>
    public bool ShowVpxExitSummary { get; set; }

    /// <summary>Restore this window after a table exits so you can pick the next one.</summary>
    public bool ReturnAfterPlay { get; set; } = true;

    /// <summary>A VR Table Manager release the user chose to skip: not offered at startup (Setup still shows it).</summary>
    public string SkippedAppVersion { get; set; } = "";

    /// <summary>Where this instance was loaded from (tests can point at another settings.json).</summary>
    [JsonIgnore]
    public string? SourcePath { get; private set; }

    /// <summary>
    /// Selects an isolated launcher profile before Avalonia starts. The default profile uses
    /// %APPDATA%\BGFXPinballGizzard-Puke Edition; the previous VrTableManager folder is migrated on startup.
    /// Named profiles live below Profiles\&lt;name&gt;. --data-dir is available for an explicitly chosen location.
    /// Launcher-only arguments are removed before Avalonia receives the remaining arguments.
    /// </summary>
    public static string[] ConfigureCommandLine(string[] args)
    {
        // Windows shortcuts or launchers can pass the complete Arguments field as one quoted argument
        // (for example, ["--profile secondary"]). Accept that form as well as the normal two-argument form.
        var expanded = new List<string>();
        foreach (var original in args)
        {
            var arg = original.Trim();
            if (arg.StartsWith("--profile ", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--data-dir ", StringComparison.OrdinalIgnoreCase))
            {
                var separator = arg.IndexOf(' ');
                var option = arg[..separator];
                var value = arg[(separator + 1)..].Trim();
                if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
                {
                    value = value[1..^1];
                }
                expanded.Add(option);
                expanded.Add(value);
            }
            else
            {
                expanded.Add(original);
            }
        }
        args = [.. expanded];

        string? profile = null;
        string? dataDir = null;
        var remaining = new List<string>();
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg.Equals("--profile", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--profile=", StringComparison.OrdinalIgnoreCase))
            {
                profile = arg.Contains('=') ? arg[(arg.IndexOf('=') + 1)..] : (++i < args.Length ? args[i] : null);
                if (string.IsNullOrWhiteSpace(profile))
                {
                    throw new ArgumentException("--profile needs a name, for example --profile secondary.");
                }
                continue;
            }
            if (arg.Equals("--data-dir", StringComparison.OrdinalIgnoreCase)
                || arg.StartsWith("--data-dir=", StringComparison.OrdinalIgnoreCase))
            {
                dataDir = arg.Contains('=') ? arg[(arg.IndexOf('=') + 1)..] : (++i < args.Length ? args[i] : null);
                if (string.IsNullOrWhiteSpace(dataDir))
                {
                    throw new ArgumentException("--data-dir needs a folder path.");
                }
                continue;
            }
            remaining.Add(arg);
        }

        if (dataDir is not null)
        {
            Environment.SetEnvironmentVariable("PG_PE_DATA_DIR", Path.GetFullPath(dataDir));
            Environment.SetEnvironmentVariable("PG_PE_PROFILE_NAME", "custom");
        }
        else if (profile is not null)
        {
            profile = profile.Trim();
            if (profile.Equals("default", StringComparison.OrdinalIgnoreCase))
            {
                Environment.SetEnvironmentVariable("PG_PE_DATA_DIR", null);
                Environment.SetEnvironmentVariable("PG_PE_PROFILE_NAME", "default");
            }
            else
            {
                if (profile is "." or ".." || profile.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                    || profile.Contains('/') || profile.Contains('\\'))
                {
                    throw new ArgumentException("Profile names can contain letters, numbers, spaces, dots, underscores and hyphens, but cannot be folder paths.");
                }
                Environment.SetEnvironmentVariable("PG_PE_DATA_DIR", DataDirForProfile(
                    profile, Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)));
                Environment.SetEnvironmentVariable("PG_PE_PROFILE_NAME", profile);
            }
        }
        else if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PG_PE_PROFILE_NAME")))
        {
            Environment.SetEnvironmentVariable("PG_PE_PROFILE_NAME", "default");
        }

        return [.. remaining];
    }

    public static string DataDirForProfile(string profile, string roamingAppData)
    {
        var root = Path.Combine(roamingAppData, "BGFXPinballGizzard-Puke Edition");
        return profile.Equals("default", StringComparison.OrdinalIgnoreCase)
            ? root
            : Path.Combine(root, "Profiles", profile);
    }

    /// <summary>
    /// Moves the previous launcher data folder to its branded name. If both folders exist, missing files are
    /// merged without overwriting anything already in the new folder; conflicting legacy files are left in place.
    /// </summary>
    public static void MigrateLegacyDataDirectory(string roamingAppData)
    {
        var legacy = Path.Combine(roamingAppData, "VrTableManager");
        var current = Path.Combine(roamingAppData, "BGFXPinballGizzard-Puke Edition");
        if (!Directory.Exists(legacy))
        {
            return;
        }

        if (!Directory.Exists(current))
        {
            Directory.Move(legacy, current);
            return;
        }

        MergeLegacyDirectory(legacy, current);
    }

    static void MergeLegacyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source))
        {
            var target = Path.Combine(destination, Path.GetFileName(file));
            if (!File.Exists(target))
            {
                File.Move(file, target);
            }
        }

        foreach (var directory in Directory.EnumerateDirectories(source))
        {
            var target = Path.Combine(destination, Path.GetFileName(directory));
            if (!Directory.Exists(target))
            {
                Directory.Move(directory, target);
            }
            else
            {
                MergeLegacyDirectory(directory, target);
            }
        }

        try
        {
            Directory.Delete(source, recursive: false);
        }
        catch (IOException)
        {
            // Conflicting legacy files remain rather than being overwritten or discarded.
        }
        catch (UnauthorizedAccessException)
        {
            // Keep remaining legacy data if Windows does not allow removing this folder.
        }
    }

    public static string VpxAppDataDirForProfile(string profile, string dataDir, string roamingAppData) =>
        profile.Equals("default", StringComparison.OrdinalIgnoreCase)
            ? roamingAppData
            : Path.Combine(dataDir, "VpxAppData");

    public static string VpxLocalAppDataDirForProfile(string profile, string dataDir, string localAppData) =>
        profile.Equals("default", StringComparison.OrdinalIgnoreCase)
            ? localAppData
            : Path.Combine(dataDir, "VpxLocalAppData");

    public static string ProfileName => Environment.GetEnvironmentVariable("PG_PE_PROFILE_NAME") is { Length: > 0 } name
        ? name
        : "default";

    public static string DataDir
    {
        get
        {
            // PG_PE_DATA_DIR also supports isolated test fixtures and explicitly selected profiles.
            var dir = Environment.GetEnvironmentVariable("PG_PE_DATA_DIR") is { Length: > 0 } other
                ? Path.GetFullPath(other)
                : DataDirForProfile(
                    ProfileName,
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)
                );
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    /// <summary>Pictures fetched from the web, used by the manager.</summary>
    public static string ArtworkCacheDir => Path.Combine(DataDir, "img-cache");

    public static string ErrorLogPath => Path.Combine(DataDir, "errors.log");

    /// <summary>Profile-specific Windows roaming application-data root passed to VPX and its plugins.</summary>
    public static string VpxAppDataDir => VpxAppDataDirForProfile(
        ProfileName, DataDir, Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));

    /// <summary>Profile-specific Windows local application-data root passed to VPX and its plugins.</summary>
    public static string VpxLocalAppDataDir => VpxLocalAppDataDirForProfile(
        ProfileName, DataDir, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    public static string ProfileWindowTitle => ProfileName.Equals("default", StringComparison.OrdinalIgnoreCase)
        ? "BGFX Pinball Gizzard -Puke Edition"
        : $"BGFX Pinball Gizzard -Puke Edition — {ProfileName}";

    public static string DefaultPath => Path.Combine(DataDir, "settings.json");

    public static AppSettings Load() => LoadFrom(DefaultPath);

    /// <summary>
    /// settings.json was there but couldn't be read (in use, no access), so these are defaults: <see cref="Save"/>
    /// leaves the file alone rather than write defaults over every setting. A later load that reads it clears it
    /// (copy the loaded value across when reloading into an existing instance).
    /// </summary>
    [JsonIgnore]
    public bool Unreadable { get; set; }

    public static AppSettings LoadFrom(string path)
    {
        var s = new AppSettings();
        var rewriteSettings = false;
        string? text = null;
        try
        {
            // Shared with the table-launch process; read while another one saves it.
            text = PlayStats.ReadShared(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            s.Unreadable = true;
        }
        if (!string.IsNullOrWhiteSpace(text))
        {
            try
            {
                s = JsonSerializer.Deserialize<AppSettings>(text) ?? s;
                // Older versions used LobbyCabinetMode as the first-run default for cabinet play.
                // Migrate it once into LastPlayMode; the obsolete JSON key disappears on the next save.
                using var legacy = JsonDocument.Parse(text);
                rewriteSettings = legacy.RootElement.ValueKind == JsonValueKind.Object
                    && legacy.RootElement.EnumerateObject().Any(p =>
                        p.Name.Contains("Lobby", StringComparison.OrdinalIgnoreCase)
                        || p.Name is "ManagerExe" or "GodotDir" or "LocalDataDir" or "CabinetUsesVpxFrontend"
                    );
                if (s.LastPlayMode == null
                    && legacy.RootElement.TryGetProperty("LobbyCabinetMode", out var cabinetMode)
                    && cabinetMode.ValueKind == JsonValueKind.True)
                {
                    s.LastPlayMode = PlayMode.Cabinet;
                }
                if (s.SetupSection is "updates" or "lobby" or "cabinet")
                {
                    s.SetupSection = "vpx";
                    rewriteSettings = true;
                }
            }
            catch (JsonException)
            {
                // Corrupt settings: fall back to defaults, keeping the file beside them so nothing is lost for good.
                try
                {
                    File.Copy(path, path + ".bad", overwrite: true);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    s.Unreadable = true;
                }
            }
        }
        s.SourcePath = path;
        if (rewriteSettings)
        {
            try
            {
                s.Save(); // drop obsolete settings and section names from settings.json immediately, not after a future edit
            }
            catch (IOException)
            {
                // The app can still run with the in-memory settings; a later save will write the clean schema.
            }
            catch (UnauthorizedAccessException)
            {
                // The app can still run with the in-memory settings; a later save will write the clean schema.
            }
        }
        return s;
    }

    /// <summary>Written beside the file and swapped in, so a crash or power cut mid-save leaves the old settings whole.</summary>
    public void Save()
    {
        if (Unreadable)
        {
            return;
        }

        SafeFile.WriteAllText(
            SourcePath ?? DefaultPath,
            JsonSerializer.Serialize(this, JsonDefaults.Indented)
        );
    }
}

/// <summary>
/// A window's normal (not maximized) spot: top-left corner in screen pixels, size in the window's own units, and
/// whether it was maximized over it.
/// </summary>
public sealed class WindowPlacement
{
    public int X { get; set; }
    public int Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public bool Maximized { get; set; }
}
