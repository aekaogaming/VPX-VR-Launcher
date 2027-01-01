using System.IO.Compression;
using System.Text.Json;
using VrTableManager.Models;
using VrTableManager.Services;

/// <summary>
/// More than one table folder (AppSettings.OtherTablesDirs): tables are listed from all of them, loose .vpx files in
/// any of them count as sharing a folder, a folder that isn't there is passed over, and a backup's table files
/// restore into whichever folder holds that table now.
/// </summary>
public class TableFolderTests
{
    [Fact]
    public void AllChecks() => Ensure.All(Run(Smoke.NewRoot()));

    public static IEnumerable<(bool ok, string name)> Run(string root)
    {
        var first = Path.Combine(root, "folders-c", "Tables");
        var second = Path.Combine(root, "folders-d", "Tables");
        var gone = Path.Combine(root, "folders-unplugged", "Tables");
        var inFirst = Path.Combine(first, "Alpha (Bally 1980)");
        var inSecond = Path.Combine(second, "Beta (Williams 1992)");
        Directory.CreateDirectory(inFirst);
        Directory.CreateDirectory(inSecond);
        File.WriteAllText(Path.Combine(inFirst, "Alpha.vpx"), "");
        File.WriteAllText(Path.Combine(inSecond, "Beta.vpx"), "");
        File.WriteAllText(Path.Combine(second, "Loose.vpx"), "");

        var s = new AppSettings
        {
            TablesDir = first,
            OtherTablesDirs = [second, gone, second + "\\", first],
        };

        yield return (
            s.AllTablesDirs.Count == 3 && s.AllTablesDirs[0] == first,
            "Table folders: install one first, each folder once"
        );

        var scanned = TableInstaller.Scan(s).Where(t => t.IsVpx).ToList();
        yield return (
            scanned.Any(t => t.Folder == inFirst)
                && scanned.Any(t => t.Folder == inSecond)
                && scanned.Any(t => t.Manifest.GameName == "Loose"),
            "Table folders: tables listed from every folder, an unplugged one passed over"
        );

        var loose = scanned.Single(t => t.Manifest.GameName == "Loose");
        var beta = scanned.Single(t => t.Folder == inSecond);
        yield return (
            loose.SharedFolder
                && loose.Folder == second
                && !Addons.CanHold(loose, s)
                && Addons.CanHold(beta, s),
            "Table folders: a loose .vpx in another folder shares it; a table's own folder there takes add-ons"
        );

        yield return (
            DiskUsage.SizeOf(loose, s) == 0 && s.IsTablesRoot(second) && !s.IsTablesRoot(inSecond),
            "Table folders: a loose table's size is its file, not the whole other folder"
        );

        // Removing a dedicated table folder removes the folder and its contents, regardless of who created it.
        var userFolder = Path.Combine(first, "User managed table");
        Directory.CreateDirectory(userFolder);
        var userVpx = Path.Combine(userFolder, "User managed table.vpx");
        var userOther = Path.Combine(userFolder, "custom artwork.png");
        File.WriteAllText(userVpx, "");
        File.WriteAllText(userOther, "keep");
        var userManifest = new TableManifest
        {
            Engine = TableManifest.Vpx,
            GameName = "User managed table",
            VpxFile = Path.GetFileName(userVpx),
            UserFolder = true,
        };
        File.WriteAllText(Path.Combine(userFolder, TableManifest.FileName), JsonSerializer.Serialize(userManifest));
        var userTable = new InstalledTable(userManifest, userVpx, userFolder);
        var removesUserFolder = TableInstaller.RemovesFolder(userTable, s);
        TableInstaller.Remove(userTable, s);
        yield return (
            removesUserFolder && !Directory.Exists(userFolder)
                && !File.Exists(userVpx) && !File.Exists(userOther)
                && Directory.Exists(first) && File.Exists(Path.Combine(inFirst, "Alpha.vpx")),
            "Table folders: remove deletes a dedicated user-owned table folder and its contents"
        );

        // An app-managed dedicated folder with one VPX file is removed in full.
        var managedFolder = Path.Combine(first, "Managed table");
        Directory.CreateDirectory(managedFolder);
        var managedVpx = Path.Combine(managedFolder, "Managed.vpx");
        File.WriteAllText(managedVpx, "");
        File.WriteAllText(Path.Combine(managedFolder, "backglass.directb2s"), "table-specific");
        var managedManifest = new TableManifest
        {
            Engine = TableManifest.Vpx,
            GameName = "Managed",
            VpxFile = "Managed.vpx",
            UserFolder = false,
        };
        File.WriteAllText(Path.Combine(managedFolder, TableManifest.FileName), JsonSerializer.Serialize(managedManifest));
        var managedTable = new InstalledTable(managedManifest, managedVpx, managedFolder);
        var removesManagedFolder = TableInstaller.RemovesFolder(managedTable, s);
        TableInstaller.Remove(managedTable, s);
        yield return (
            removesManagedFolder && !Directory.Exists(managedFolder)
                && Directory.Exists(first) && File.Exists(Path.Combine(inFirst, "Alpha.vpx")),
            "Table folders: remove deletes only the selected app-managed table folder"
        );

        // A folder with two VPX files is not a dedicated table folder: remove only the selected file.
        var sharedByTables = Path.Combine(first, "Two tables");
        Directory.CreateDirectory(sharedByTables);
        var selected = Path.Combine(sharedByTables, "Selected.vpx");
        var retained = Path.Combine(sharedByTables, "Retained.vpx");
        File.WriteAllText(selected, "");
        File.WriteAllText(retained, "");
        var selectedTable = new InstalledTable(
            new TableManifest { Engine = TableManifest.Vpx, GameName = "Selected", VpxFile = "Selected.vpx" },
            selected,
            sharedByTables
        );
        var removesSharedFolder = TableInstaller.RemovesFolder(selectedTable, s);
        TableInstaller.Remove(selectedTable, s);
        yield return (
            !removesSharedFolder && !File.Exists(selected)
                && File.Exists(retained) && Directory.Exists(sharedByTables),
            "Table folders: removing one of multiple tables never deletes the shared table folder"
        );

        // A loose table lives directly in a configured tables root: its removal must never delete that root.
        TableInstaller.Remove(loose, s);
        yield return (
            !File.Exists(Path.Combine(second, "Loose.vpx")) && Directory.Exists(second)
                && File.Exists(Path.Combine(inSecond, "Beta.vpx")),
            "Table folders: removing a loose table leaves the shared tables root and other tables intact"
        );

        var json = JsonSerializer.Serialize(s);
        yield return (
            json.Contains("OtherTablesDirs") && !json.Contains("AllTablesDirs"),
            "Table folders: the extra folders are saved, the combined list isn't"
        );

        // A backup knows tables by folder name, so Beta's NVRAM goes back into the second folder.
        var zipPath = Path.Combine(root, "folders-backup.zip");
        using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            var e = zip.CreateEntry("tables/Beta (Williams 1992)/pinmame/nvram/beta.nv");
            using (var w = new StreamWriter(e.Open()))
            {
                w.Write("scores");
            }
            zip.CreateEntry("tables/Gamma (Stern 2005)/Gamma.ini").Open().Dispose();
        }
        var r = Backup.Restore(zipPath, s);
        yield return (
            File.Exists(Path.Combine(inSecond, "pinmame", "nvram", "beta.nv"))
                && !Directory.Exists(Path.Combine(first, "Beta (Williams 1992)"))
                && r.Skipped.Contains("Gamma (Stern 2005)"),
            "Table folders: a backup restores a table's files into the folder it's in now"
        );
    }
}
