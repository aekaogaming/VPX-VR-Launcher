namespace VrTableManager.Services;

/// <summary>
/// Finds and applies the optional VR DMD/backglass table-file fix. Plugin choices and PuP layout preparation are
/// left to VPX and the pack itself; this class only inspects and, when explicitly requested, edits the table.
/// </summary>
public static class VrPatch
{
    /// <summary>Whether the table has a PuP pack or directb2s backglass available to draw on.</summary>
    public static (bool Pup, bool B2s) Sources(AppSettings s, InstalledTable t) =>
        (
            PupPacks.StateOf(t).Folders.Count > 0,
            File.Exists(Backglasses.PathFor(t.TablePath))
        );

    /// <summary>The parts the optional table-file fix would change; empty when the table doesn't need it.</summary>
    public static IReadOnlyList<VrDmdFix.Flasher> Needed(AppSettings s, InstalledTable t)
    {
        if (
            !t.IsVpx
            || !File.Exists(t.TablePath)
            || !VrDmdFix.EngineSupportsFix(VpxSetup.InstalledVersion(s))
        )
        {
            return [];
        }

        var (pup, b2s) = Sources(s, t);
        if (!pup && !b2s)
        {
            return [];
        }

        return VrDmdFix.Find(t.TablePath, dmds: pup, backglassFile: b2s);
    }

    /// <summary>Patches the table, keeping the original. Returns what was changed.</summary>
    public static IReadOnlyList<VrDmdFix.Flasher> Apply(AppSettings s, InstalledTable t)
    {
        if (Needed(s, t).Count == 0)
        {
            return [];
        }

        var (pup, b2s) = Sources(s, t);
        return VrDmdFix.Apply(t.TablePath, dmds: pup, backglassFile: b2s);
    }

    /// <summary>What the patch does for a table, for its row in the list.</summary>
    public static string Describe(IReadOnlyList<VrDmdFix.Flasher> parts)
    {
        var dmd = parts.Any(p => !p.Backglass);
        var screen = parts.FirstOrDefault(p => p.Backglass);
        if (screen is { WholeFront: true })
        {
            return (dmd ? "Shows the DMD, and fills" : "Fills")
                + " the whole front of the backbox with the backglass";
        }

        if (screen is { Oversized: true })
        {
            return (dmd ? "Shows the DMD, and fills" : "Fills") + " the backglass panel with the video";
        }

        if (screen is { Art: true })
        {
            return (dmd ? "Shows the DMD, and fills" : "Fills") + " the backglass picture with the video";
        }

        return "Shows the "
            + (
                dmd && screen != null ? "DMD and backglass"
                : screen != null ? "backglass"
                : "DMD"
            );
    }
}
