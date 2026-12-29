namespace VrTableManager.Services;

/// <summary>
/// Makes installed VPX plugins available to an isolated launcher profile without sharing its VPX settings.
/// Missing files and plugin enable flags are seeded from the normal Windows VPX folders. Existing non-enable
/// plugin options remain profile-specific.
/// </summary>
public static class VpxProfileAssets
{
    public static void SeedForProfile(AppSettings settings)
    {
        if (AppSettings.ProfileName.Equals("default", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        SeedFromRoots(
            Path.Combine(roaming, "VPinballX"),
            AppFolders.VpxPrefs,
            Path.Combine(local, "VPinballX"),
            Path.Combine(AppFolders.VpxLocalAppData, "VPinballX")
        );
    }

    /// <summary>Copies missing VPX assets and synchronizes plugin enable flags between two VPX data roots.</summary>
    public static void SeedFromRoots(
        string sourceRoamingRoot,
        string targetRoamingRoot,
        string sourceLocalRoot,
        string targetLocalRoot
    )
    {
        CopyMissingFiles(sourceRoamingRoot, targetRoamingRoot);
        CopyMissingFiles(sourceLocalRoot, targetLocalRoot);
    }

    static void CopyMissingFiles(string sourceRoot, string targetRoot)
    {
        if (!Directory.Exists(sourceRoot) || SamePath(sourceRoot, targetRoot))
        {
            return;
        }

        foreach (var source in Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(sourceRoot, source);
            var parts = relative.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]);
            if (parts.Any(p => p.Equals("Cache", StringComparison.OrdinalIgnoreCase)
                    || p.Equals("Logs", StringComparison.OrdinalIgnoreCase))
                || Path.GetExtension(source).Equals(".log", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var target = Path.Combine(targetRoot, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);

            if (Path.GetFileName(source).Equals("VPinballX.ini", StringComparison.OrdinalIgnoreCase))
            {
                MergePluginSettings(source, target);
                continue;
            }

            var refreshPluginBinary = parts.Any(p => p.Equals("plugins", StringComparison.OrdinalIgnoreCase))
                && Path.GetExtension(source).Equals(".dll", StringComparison.OrdinalIgnoreCase)
                && File.Exists(target)
                && File.GetLastWriteTimeUtc(source) > File.GetLastWriteTimeUtc(target);

            if (!File.Exists(target) || refreshPluginBinary)
            {
                File.Copy(source, target, overwrite: refreshPluginBinary);
            }
        }
    }

    static void MergePluginSettings(string source, string target)
    {
        if (!File.Exists(target))
        {
            File.Copy(source, target);
            return;
        }

        var from = IniFile.Read(source);
        var into = IniFile.Read(target);
        var pluginValues = from
            .Where(pair => pair.Key.Section.StartsWith("Plugin.", StringComparison.OrdinalIgnoreCase)
                && (!into.ContainsKey(pair.Key)
                    || pair.Key.Key.Equals("Enable", StringComparison.OrdinalIgnoreCase)))
            .GroupBy(pair => pair.Key.Section, StringComparer.OrdinalIgnoreCase);

        foreach (var section in pluginValues)
        {
            IniFile.SetMany(target, section.Key, section.Select(pair => (pair.Key.Key, pair.Value)));
        }
    }

    static bool SamePath(string left, string right) =>
        string.Equals(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(left)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(right)),
            StringComparison.OrdinalIgnoreCase
        );
}
