namespace VrTableManager.Services;

/// <summary>
/// Cross-process coordination for operations that change the shared table library. The lock file stays in each
/// table root; exclusivity comes from the open FileStream, not the file's existence, so a crash cannot leave a
/// permanently-held lock. Nested operations in the same async flow reuse the existing lease.
/// </summary>
public static class SharedTablesLock
{
    const string LockFileName = ".vrtm-shared.lock";
    static readonly AsyncLocal<LeaseContext?> Current = new();
    static readonly TimeSpan WaitLimit = TimeSpan.FromMinutes(2);

    sealed class HeldFile(FileStream stream)
    {
        public FileStream Stream { get; } = stream;
        public int Depth { get; set; } = 1;
    }

    sealed class LeaseContext
    {
        public Dictionary<string, HeldFile> Files { get; } = new(StringComparer.OrdinalIgnoreCase);
    }

    sealed class Lease(LeaseContext context, IReadOnlyList<string> roots) : IDisposable
    {
        bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            foreach (var root in roots.Reverse())
            {
                if (!context.Files.TryGetValue(root, out var held))
                {
                    continue;
                }
                if (--held.Depth == 0)
                {
                    context.Files.Remove(root);
                    held.Stream.Dispose();
                }
            }
            if (context.Files.Count == 0 && ReferenceEquals(Current.Value, context))
            {
                Current.Value = null;
            }
        }
    }

    public static IDisposable Acquire(
        IEnumerable<string> tableRoots,
        CancellationToken cancellationToken = default,
        TimeSpan? waitLimit = null
    )
    {
        var roots = tableRoots
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var context = Current.Value;
        if (context is null)
        {
            context = new LeaseContext();
            Current.Value = context;
        }

        var acquired = new List<string>();
        try
        {
            foreach (var root in roots)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (context.Files.TryGetValue(root, out var nested))
                {
                    nested.Depth++;
                    acquired.Add(root);
                    continue;
                }

                Directory.CreateDirectory(root);
                var lockPath = Path.Combine(root, LockFileName);
                var started = DateTime.UtcNow;
                var limit = waitLimit ?? WaitLimit;
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        var stream = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                        context.Files.Add(root, new HeldFile(stream));
                        acquired.Add(root);
                        try
                        {
                            if (OperatingSystem.IsWindows())
                            {
                                File.SetAttributes(lockPath, File.GetAttributes(lockPath) | FileAttributes.Hidden);
                            }
                        }
                        catch (Exception) { /* Hidden is cosmetic; the exclusive handle is the lock. */ }
                        break;
                    }
                    catch (IOException) when (DateTime.UtcNow - started < limit)
                    {
                        cancellationToken.WaitHandle.WaitOne(125);
                    }
                    catch (IOException e)
                    {
                        throw new IOException(
                            $"Another VPX VR Launcher instance is currently changing files in the shared table folder '{root}'. Wait for it to finish, then try again.",
                            e
                        );
                    }
                }
            }
            return new Lease(context, acquired);
        }
        catch
        {
            new Lease(context, acquired).Dispose();
            throw;
        }
    }

    public static IDisposable Acquire(AppSettings settings, CancellationToken cancellationToken = default) =>
        Acquire(settings.AllTablesDirs, cancellationToken);

    public static IDisposable AcquireForTable(InstalledTable table, CancellationToken cancellationToken = default)
    {
        var path = Path.GetFullPath(table.TablePath);
        var roots = AppSettings.Load().AllTablesDirs
            .Where(root => IsInside(path, Normalize(root)))
            .ToList();
        if (roots.Count == 0)
        {
            roots.Add(Directory.Exists(table.Folder) ? table.Folder : Path.GetDirectoryName(path)!);
        }
        return Acquire(roots, cancellationToken);
    }

    public static IDisposable AcquireForPath(string path, CancellationToken cancellationToken = default)
    {
        var full = Path.GetFullPath(path);
        var roots = AppSettings.Load().AllTablesDirs
            .Where(root => IsInside(full, Normalize(root)))
            .ToList();
        if (roots.Count == 0)
        {
            roots.Add(Directory.Exists(full) ? full : Path.GetDirectoryName(full)!);
        }
        return Acquire(roots, cancellationToken);
    }

    static string Normalize(string path) => Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    static bool IsInside(string path, string root) =>
        path.Equals(root, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(root + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}