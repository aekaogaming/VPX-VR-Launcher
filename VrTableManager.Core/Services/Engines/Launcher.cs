using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace VrTableManager.Services;

public static class Launcher
{
    public static Process StartVpx(
        AppSettings s,
        string tablePath,
        PlayMode mode,
        Models.TableManifest? table = null
    )
    {
        var vr = mode == PlayMode.Vr;
        var exe =
            VpxSetup.FindExe(s)
            ?? throw new InvalidOperationException(
                "Visual Pinball X isn't installed yet (Setup tab)."
            );
        var psi = VpxStartInfo(exe, s);
        foreach (var a in VpxPreferenceArgs(ProfilePreferencesPath(s)))
        {
            psi.ArgumentList.Add(a);
        }
        // First, so everything after reads the table as it will be played.
        var pinemhi = PinemhiLaunch.Prepare(s, tablePath, table, vr, PlayLog.Log);
        if (!s.ApplyVpxSettings)
        {
            foreach (var a in VpxArgs(null, tablePath))
            {
                psi.ArgumentList.Add(a);
            }

            var roomSwitchLaunch = PrepareTableLaunch(
                tablePath,
                vr,
                s,
                pinemhi?.Panel,
                pinemhi?.Code
            );
            return StartVpxProcess(psi, roomSwitchLaunch, false, pinemhi);
        }

        switch (mode)
        {
            case PlayMode.Vr:
                VpxSetup.EnsureVrIni(s);
                break;
            case PlayMode.Cabinet:
                VpxSetup.EnsureCabinetIni(s);
                break;
            default:
                VpxSetup.EnsureDesktopIni(s);
                break;
        }
        // Only in this launch's play file, not the overrides: the next table gets its own pick.
        var extra = new List<(string, string, string)>();
        // Fit VR to the player: a real cabinet's lockbar height and eye position until they pick their own, and in
        // real-size mode this table's own lockbar width (never kept, or the next table would get it).
        List<(string Section, string Key)> notKept = [];
        if (vr)
        {
            var fit = VrFit.LaunchSettings(s, VpxIniLayers.Effective(s, vr: true), tablePath);
            extra.AddRange(fit.Extra);
            notKept.AddRange(fit.NotKept);
            if (fit.Extra.Count > 0)
            {
                PlayLog.Log(
                    $"{Path.GetFileName(tablePath)}: VR fit "
                        + string.Join(", ", fit.Extra.Select(e => $"{e.Key} = {e.Value}"))
                );
            }
        }
        var play = VpxIniLayers.Build(
            s,
            mode,
            extra: extra,
            notKept: notKept,
            // A position the table keeps for itself isn't everyone's, and a height change in the headset is this
            // table's own (VrFit.OwnPositionKeys, KeepTableHeight), as is a graphics setting its .ini sets
            // (VpxGraphics.OwnTableKeys, e.g. its render scale). All read the table's .ini when it closes.
            // With VR placement left to VPX (VrFitByVpx), positions are saved the way VPX saves them, for every table.
            afterPlay: vr && tablePath.EndsWith(".vpx", StringComparison.OrdinalIgnoreCase)
                ? s.VrFitByVpx
                    ? new VpxIniLayers.AfterPlay(NotKept: () => VpxGraphics.OwnTableKeys(tablePath))
                    : new VpxIniLayers.AfterPlay(
                        NotKept: () =>
                            VrFit
                                .OwnPositionKeys(tablePath)
                                .Concat(VpxGraphics.OwnTableKeys(tablePath)),
                        After: (before, after) => VrFit.KeepTableHeight(tablePath, before, after)
                    )
                : null
        );
        foreach (var a in VpxArgs(play.Path, tablePath))
        {
            psi.ArgumentList.Add(a);
        }

        var launch = PrepareTableLaunch(
            tablePath,
            vr,
            s,
            pinemhi?.Panel,
            pinemhi?.Code
        );
        var proc = StartVpxProcess(psi, launch, false, pinemhi);
        VpxIniLayers.SaveBackOnExit(proc, play, PlayLog.Log);
        return proc;
    }

    /// <summary>
    /// The installed VPX has its own frontend (a table list it shows when started with no command). Newer builds
    /// come with docs\Frontend.md, which is what's looked for.
    /// </summary>
    public static bool HasVpxFrontend(AppSettings s) =>
        VpxSetup.FindExe(s) is { } exe
        && File.Exists(Path.Combine(Path.GetDirectoryName(exe)!, "docs", "Frontend.md"));

    /// <summary>The configured VPX installation is open; another, separate installation may run at the same time.</summary>
    public static bool IsVpxRunning(AppSettings s)
    {
        if (VpxSetup.FindExe(s) is not { } exe)
        {
            return false;
        }
        var expected = Path.GetFullPath(exe);
        foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe)))
        {
            using (process)
            {
                try
                {
                    var actual = process.MainModule?.FileName;
                    if (!string.IsNullOrWhiteSpace(actual)
                        && string.Equals(Path.GetFullPath(actual), expected, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception
                    or UnauthorizedAccessException or NotSupportedException)
                {
                    if (e is System.ComponentModel.Win32Exception or UnauthorizedAccessException)
                    {
                        return true; // can't safely tell whether this is the configured install; don't start a duplicate
                    }
                }
            }
        }
        return false;
    }

    /// <summary>
    /// Starts VPX's own frontend with the cabinet settings, listing the manager's table folders. What's changed in
    /// it is saved as cabinet settings when it closes.
    /// </summary>
    public static Process StartVpxFrontend(AppSettings s)
    {
        if (!HasVpxFrontend(s))
        {
            throw new InvalidOperationException(
                "The installed Visual Pinball X doesn't have its own frontend. A newer version is needed."
            );
        }

        if (IsVpxRunning(s))
        {
            throw new InvalidOperationException(
                "Visual Pinball is already running. Close it first."
            );
        }

        var exe = VpxSetup.FindExe(s)!;
        var psi = VpxStartInfo(exe, s);
        foreach (var a in VpxPreferenceArgs(ProfilePreferencesPath(s)))
        {
            psi.ArgumentList.Add(a);
        }
        if (!s.ApplyVpxSettings)
        {
            return Process.Start(psi) ?? throw new InvalidOperationException("VPX didn't start.");
        }

        VpxSetup.EnsureCabinetIni(s);
        // The folders already set up in VPX stay, with the manager's added.
        var folders = VpxIniLayers
            .Effective(s, PlayMode.Cabinet)
            .GetValueOrDefault(("Frontend", "TableFolders"), "")
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Concat(s.AllTablesDirs)
            .Distinct(StringComparer.OrdinalIgnoreCase);
        var play = VpxIniLayers.Build(
            s,
            PlayMode.Cabinet,
            extra: [("Frontend", "TableFolders", string.Join(";", folders))]
        );
        psi.ArgumentList.Add("-Ini");
        psi.ArgumentList.Add(play.Path);
        var proc = Process.Start(psi) ?? throw new InvalidOperationException("VPX didn't start.");
        VpxIniLayers.SaveBackOnExit(proc, play, PlayLog.Log);
        return proc;
    }

    static string? ProfilePreferencesPath(AppSettings s)
    {
        if (AppSettings.ProfileName.Equals("default", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var path = VpxIniLayers.PrefsFolder(s)
            ?? throw new InvalidOperationException(
                "Couldn't determine the VPX preferences folder for this profile. Check that the VPX installation has a readable version."
            );
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>VPX's supported option for selecting a profile-specific preferences folder.</summary>
    public static List<string> VpxPreferenceArgs(string? preferencesPath) =>
        string.IsNullOrWhiteSpace(preferencesPath) ? [] : ["-PrefPath", preferencesPath];

    static ProcessStartInfo VpxStartInfo(string exe, AppSettings s)
    {
        var psi = new ProcessStartInfo(exe)
        {
            WorkingDirectory = Path.GetDirectoryName(exe)!,
            UseShellExecute = false,
        };
        // Seed VPX's profile-specific preference folder, but leave Windows APPDATA and LOCALAPPDATA
        // unchanged so third-party plugins can still find their normal configuration and companion apps.
        VpxProfileAssets.SeedForProfile(s);
        return psi;
    }

    static Process StartVpxProcess(
        ProcessStartInfo psi,
        VrRoomSwitch.Launch roomSwitchLaunch,
        bool fixPupRoot,
        PinemhiLaunch? pinemhi
    )
    {
        // Before VPX: its monitor reads the table's score as it was before the game.
        var scores = pinemhi == null ? null : PinemhiSession.Begin(pinemhi, PlayLog.Log);
        Process proc;
        try
        {
            proc = Process.Start(psi) ?? throw new InvalidOperationException("VPX didn't start.");
        }
        catch
        {
            scores?.Abort();
            LogRoomSwitchRestore(roomSwitchLaunch, fixPupRoot);
            throw;
        }
        scores?.Watch(proc);
        VrRoomSwitch.RestoreOnExit(proc, roomSwitchLaunch, fixPupRoot, PlayLog.Log);
        return proc;
    }

    static void LogRoomSwitchRestore(VrRoomSwitch.Launch launch, bool fixPupRoot)
    {
        if (VrRoomSwitch.Restore(launch, fixPupRoot) is { } changed)
        {
            PlayLog.Log($"{Path.GetFileName(launch.Vpx)}: {changed}");
        }
    }

    static VrRoomSwitch.Launch PrepareTableLaunch(
        string tablePath,
        bool vr,
        AppSettings s,
        PinemhiPanel.Spec? scorePanel,
        PinemhiRomless.Snippet? romlessCode
    )
    {
        var roomSwitchLaunch = VrRoomSwitch.PrepareForLaunch(
            tablePath,
            vr,
            s.AutoVrRoom,
            false,
            null,
            scorePanel,
            romlessCode
        );
        try
        {
            if (roomSwitchLaunch.Changed is { } changed)
            {
                PlayLog.Log($"{Path.GetFileName(tablePath)}: {changed}");
            }
            // A VR room picked from VPX's table options (Stranger Things), left at Off: no VR cabinet at all.
            if (
                vr
                && s.AutoVrRoom
                && tablePath.EndsWith(".vpx", StringComparison.OrdinalIgnoreCase)
            )
            {
                try
                {
                    if (
                        VpxScript.Read(tablePath) is { } script
                        && VrRoomOption.ForVr(tablePath, script) is { } room
                    )
                    {
                        PlayLog.Log($"{Path.GetFileName(tablePath)}: {room}");
                    }
                }
                catch (Exception e)
                {
                    // Only a convenience: a table whose script can't be read plays as it is.
                    PlayLog.Log(
                        $"{Path.GetFileName(tablePath)}: VR room option skipped: {e.Message}"
                    );
                }
            }
            return roomSwitchLaunch;
        }
        catch
        {
            LogRoomSwitchRestore(roomSwitchLaunch, false);
            throw;
        }
    }

    /// <summary>
    /// In VPX 10.8.1, -Play runs the player on its own (no editor) and the process exits when the
    /// table closes. -Minimized / -ExtMinimized only apply to editor commands; combining them with
    /// -Play is a command-line error ("must be used in conjunction with a command that uses the
    /// Win32 editor"), so they must not be passed.
    /// </summary>
    public static List<string> VpxArgs(string? iniPath, string tablePath)
    {
        var args = new List<string>();
        if (iniPath != null)
        {
            args.AddRange(["-Ini", iniPath]);
        }

        args.AddRange(["-Play", tablePath]);
        return args;
    }


}
