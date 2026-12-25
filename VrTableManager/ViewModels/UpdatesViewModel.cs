using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VrTableManager.Models;
using VrTableManager.Services;

namespace VrTableManager.ViewModels;

// Setup → Updates: the launcher, VPX, tables and add-ons.
public sealed partial class UpdatesViewModel(MainViewModel app) : ChildViewModel(app)
{
    [ObservableProperty]
    public partial string VpxUpdateText { get; set; } = "Not checked yet.";

    [ObservableProperty]
    public partial bool HasVpxUpdate { get; set; }

    [ObservableProperty]
    public partial bool IsCheckingUpdates { get; set; }

    [ObservableProperty]
    public partial bool IsUpdating { get; set; }

    [ObservableProperty]
    public partial int UpdateCount { get; set; }

    [ObservableProperty]
    public partial string LastChecked { get; set; } = "";

    /// <summary>Checks the launcher, VPX and table/add-on catalog updates.</summary>
    [RelayCommand]
    public async Task CheckUpdatesAsync()
    {
        IsCheckingUpdates = true;
        try
        {
            var ct = CancellationToken.None;
            var vpxTask = Try<VpxReleases>(async () =>
                await VpxSetup.FindReleasesAsync(ct, Settings.VpxUseNightlyBuilds)
            );
            var appTask = CheckAppUpdateAsync();
            await Task.WhenAll(vpxTask, appTask);

            // VPX
            var (vpx, vpxErr) = vpxTask.Result;
            var (vpxText, vpxUpdate) =
                vpx == null
                    ? ("", false)
                    : VpxSetup.DescribeUpdate(
                        vpx,
                        VpxSetup.InstalledVersion(Settings),
                        Settings.VpxKeptBuild
                    );
            // No update is offered into an older install the app didn't make.
            if (VpxSetup.WhyNotInstallInto(Settings.VpxDir) is { } why)
            {
                (vpxText, vpxUpdate) = (why, false);
            }
            HasVpxUpdate = vpxUpdate;
            VpxUpdateText = vpxErr != null ? "Couldn't check GitHub: " + vpxErr : vpxText;

            App.Library.ApplyTableUpdates();
            UpdateCount = (HasVpxUpdate ? 1 : 0) + (HasAppUpdate ? 1 : 0) + App.Library.TableUpdateCount + App.Addons.AddonUpdateCount;
            LastChecked = $"Checked {DateTime.Now:t}";
        }
        finally
        {
            IsCheckingUpdates = false;
        }
    }

    static async Task<(T? value, string? error)> Try<T>(Func<Task<T?>> f)
        where T : class
    {
        try
        {
            return (await f(), null);
        }
        catch (Exception e)
        {
            return (null, e.Message);
        }
    }

    [RelayCommand]
    async Task UpdateAllAsync()
    {
        IsUpdating = true;
        try
        {
            if (HasVpxUpdate)
            {
                await App.Vpx.InstallVpxAsync();
            }

            await App.Library.UpdateAllTablesAsync();
            await App.Addons.UpdateAllAddonsAsync();
            await CheckUpdatesAsync();
        }
        finally
        {
            IsUpdating = false;
        }
    }
}
