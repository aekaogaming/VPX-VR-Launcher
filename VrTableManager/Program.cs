using Avalonia;
using VrTableManager.Services;

namespace VrTableManager;

static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Select the profile before any service touches AppSettings.DataDir. The default keeps the old data path.
        try
        {
            args = AppSettings.ConfigureCommandLine(args);
            if (!AppSettings.ProfileName.Equals("custom", StringComparison.OrdinalIgnoreCase))
            {
                AppSettings.MigrateLegacyDataDirectory(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)
                );
            }
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            if (OperatingSystem.IsWindows())
            {
                MessageBoxW(IntPtr.Zero, e.Message, "BGFX Pinball Gizzard -Puke Edition", 0x10);
            }
            return 1;
        }

        // One window per profile: a second profile has its own downloads, settings, caches and VPX preferences.
        Mutex? single;
        bool first;
        try
        {
            var profileKey = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(Path.GetFullPath(AppSettings.DataDir).TrimEnd('\\', '/').ToUpperInvariant())
            ))[..20];
            single = new Mutex(true, $@"Local\VrTableManager.Manager.{profileKey}", out first);
        }
        catch (Exception e)
            when (e is UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            // Held by a manager run as administrator: that one is open.
            single = null;
            first = false;
        }
        using var held = single;
        if (!first)
        {
            ShowRunningManager(AppSettings.ProfileWindowTitle);
            return 0;
        }

        StartupLog.Begin();
        try
        {
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception e)
        {
            // Before the window is up the app's own error reporting isn't hooked in yet, and the app would just not
            // open: say why, and keep it for a bug report.
            StartupFailed(e);
            return 1;
        }
    }

    /// <summary>The app couldn't start: the error goes to errors.log and a message box.</summary>
    static void StartupFailed(Exception e)
    {
        var log = "errors.log";
        try
        {
            log = AppSettings.ErrorLogPath;
            File.AppendAllText(
                log,
                $"{DateTime.Now:s} BGFX Pinball Gizzard -Puke Edition couldn't start: {e}{Environment.NewLine}{Environment.NewLine}"
            );
        }
        catch
        { /* the message box still says what happened */
        }

        if (OperatingSystem.IsWindows())
        {
            var inner = e is AggregateException { InnerExceptions.Count: 1 } agg
                ? agg.InnerExceptions[0]
                : e;
            MessageBoxW(
                IntPtr.Zero,
                $"VR Table Manager couldn't start:\n\n{inner.GetType().Name}: {inner.Message}\n\n"
                    + "If you've just unzipped an update or patch over it, close VR Table Manager "
                    + "(check Task Manager) and unzip it again: a file that was in use may not have been replaced.\n\n"
                    + $"The details are saved in {log}.",
                "BGFX Pinball Gizzard -Puke Edition",
                0x10 // MB_ICONERROR
            );
        }
    }

    /// <summary>Brings the manager that's already open to the front, instead of opening a second one.</summary>
    static void ShowRunningManager(string expectedTitle)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            var self = Environment.ProcessId;
            foreach (var p in System.Diagnostics.Process.GetProcessesByName("BGFXPinballGizzard-PukeEdition"))
            {
                using (p)
                {
                    // Background helper processes have no window.
                    if (p.Id != self && p.MainWindowHandle != IntPtr.Zero
                        && string.Equals(p.MainWindowTitle, expectedTitle, StringComparison.Ordinal))
                    {
                        ShowWindow(p.MainWindowHandle, 9); // SW_RESTORE
                        SetForegroundWindow(p.MainWindowHandle);
                        return;
                    }
                }
            }
            // No window to show: it's hidden while a table runs (or it's another user's).
            MessageBoxW(
                IntPtr.Zero,
                $"{expectedTitle} is already open. It comes back when the table closes.",
                "VR Table Manager",
                0x40 // MB_ICONINFORMATION
            );
        }
        catch
        { /* it's open somewhere; nothing more to do */
        }
    }

    [System.Runtime.InteropServices.DllImport(
        "user32.dll",
        CharSet = System.Runtime.InteropServices.CharSet.Unicode
    )]
    static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder
            .Configure<App>()
            // What UsePlatformDetect picks on Windows; the other platforms' backends aren't referenced (see the csproj).
            .UseWin32()
            .UseSkia()
            .UseHarfBuzz()
            .WithInterFont()
            .LogToTrace();
}
