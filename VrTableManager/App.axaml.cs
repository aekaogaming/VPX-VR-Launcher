using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using VrTableManager.Services;
using VrTableManager.Views;

namespace VrTableManager;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);

#if DEBUG
        SetBrush("PukeEdition", "#67D6A0"); // Test builds: light green.
#else
        SetBrush("PukeEdition", "#FFB23E"); // Production builds: lamp yellow.
#endif

        // The original profile keeps the established cabinet-black and amber theme.
        // Only the explicitly named secondary profile receives Dark Emerald.
        if (AppSettings.ProfileName.Equals("secondary", StringComparison.OrdinalIgnoreCase))
        {
            ApplyDarkEmeraldTheme();
        }
    }

    void ApplyDarkEmeraldTheme()
    {
        SetBrush("Bg", "#0B1411");
        SetBrush("Surface", "#111F19");
        SetBrush("SurfaceHi", "#1A2C23");
        SetBrush("Line", "#294238");
        SetBrush("LineHi", "#3B5B4B");
        SetBrush("Text", "#EEF7F1");
        SetBrush("Muted", "#9DB7A8");

        // Emerald replaces the cabinet's amber lamps and orange DMD in this profile only.
        SetBrush("Lamp", "#39C98A");
        SetBrush("LampSoft", "#2639C98A");
        SetBrush("Dmd", "#53D69A");
        SetBrush("DmdPanel", "#07140E");
        SetBrush("Green", "#55C98B");
        SetBrush("Orange", "#67D6A0");

        if (Resources["BgColor"] is Color)
        {
            Resources["BgColor"] = Color.Parse("#0B1411");
        }

        SetGradient("Chrome", "#D5F4E3", "#8CCBA8", "#5E9F7C", "#B5E5C9");
        SetGradient("ChromeHot", "#F0FFF6", "#B9F0D0", "#83CBA3", "#D9F7E5");
        SetGradient("Stripes", "#14251C", "#14251C", "#101D16", "#101D16");
        SetGradient("CardFade", "#000B1411", "#E60B1411");
    }

    void SetBrush(string key, string hex)
    {
        if (Resources[key] is SolidColorBrush brush)
        {
            brush.Color = Color.Parse(hex);
        }
    }

    void SetGradient(string key, params string[] colors)
    {
        if (Resources[key] is not LinearGradientBrush gradient)
        {
            return;
        }

        for (var i = 0; i < Math.Min(colors.Length, gradient.GradientStops.Count); i++)
        {
            gradient.GradientStops[i].Color = Color.Parse(colors[i]);
        }
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            StartupLog.Mark("interface loaded");
            desktop.MainWindow = new MainWindow();
            StartupLog.Mark("window built");
        }

        // The safety net: an error nothing else caught is logged and shown, and the app keeps running.
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            e.Handled = true;
            Report(e.Exception);
        };
        // A background task that failed with nobody waiting for it (found when it's garbage-collected).
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            e.SetObserved();
            Report(e.Exception);
        };

        // Work folders earlier runs couldn't delete (an install's unpacked download, ROM recordings).
        _ = Task.Run(() => TempLeftovers.Sweep(Path.GetTempPath(), TimeSpan.FromDays(1)));

        base.OnFrameworkInitializationCompleted();
    }

    static string ErrorLog => AppSettings.ErrorLogPath;

    bool _showingError;

    /// <summary>Writes the error to errors.log and shows it (one dialog at a time; the rest are only logged).</summary>
    void Report(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(AppSettings.DataDir);
            File.AppendAllText(
                ErrorLog,
                $"{DateTime.Now:s} {ex}{Environment.NewLine}{Environment.NewLine}"
            );
        }
        catch
        { /* the dialog still says what happened */
        }

        Dispatcher.UIThread.Post(async () =>
        {
            if (
                _showingError
                || (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow
                    is not MainWindow { IsVisible: true } window
            )
            {
                return;
            }

            _showingError = true;
            try
            {
                var inner = ex is AggregateException { InnerExceptions.Count: 1 } agg
                    ? agg.InnerExceptions[0]
                    : ex;
                await window.ChoiceAsync(
                    "Something went wrong",
                    $"{inner.Message}\n\nVR Table Manager keeps running; what you were doing may not have finished. "
                        + $"The details are saved in {ErrorLog}.",
                    ["OK"],
                    ex.ToString()
                );
            }
            catch
            { /* the window is closing */
            }
            finally
            {
                _showingError = false;
            }
        });
    }
}
