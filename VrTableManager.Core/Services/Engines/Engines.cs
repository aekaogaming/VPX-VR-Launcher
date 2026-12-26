using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace VrTableManager.Services;

/// <summary>
/// The pinball program this app can launch.
/// </summary>
public interface IPinballEngine
{
    /// <summary>Matches <see cref="Models.TableManifest.Engine"/>.</summary>
    string Id { get; }
    string DisplayName { get; }
    bool SupportsDesktopMode { get; }

    /// <summary>One-line readiness summary for the Setup tab.</summary>
    string DescribeSetup(AppSettings s);

    /// <summary>Starts the table and returns the process whose exit means "back to the picker".</summary>
    Task<Process> LaunchAsync(
        AppSettings s,
        InstalledTable table,
        PlayMode mode,
        CancellationToken ct
    );
}

public sealed class VpxEngine : IPinballEngine
{
    public string Id => Models.TableManifest.Vpx;
    public string DisplayName => "Visual Pinball X";
    public bool SupportsDesktopMode => true;

    public string DescribeSetup(AppSettings s) =>
        VpxSetup.InstalledVersion(s) is { } v
            ? $"Installed: {v}. {VpxSetup.DescribeOpenXrRuntime()}"
            : "Not installed.";

    public Task<Process> LaunchAsync(
        AppSettings s,
        InstalledTable table,
        PlayMode mode,
        CancellationToken ct
    ) =>
        // Off the caller's thread: preparing can copy a large table and wait for PINemHi's monitor.
        Task.Run(() => Launcher.StartVpx(s, table.TablePath, mode, table.Manifest));
}

public static class Engines
{
    public static readonly IReadOnlyList<IPinballEngine> All = [new VpxEngine()];

    public static IPinballEngine For(string id) =>
        All.FirstOrDefault(e => e.Id == id)
        ?? throw new InvalidOperationException($"Unsupported table engine '{id}'. This build supports VPX only.");
}
