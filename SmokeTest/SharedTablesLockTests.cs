using VrTableManager.Services;

namespace SmokeTest;

public class SharedTablesLockTests
{
    [Fact]
    public async Task IndependentExecutionContextsCannotMutateSameRootAtOnce()
    {
        var root = Path.Combine(Smoke.NewRoot(), "shared tables");
        using var first = SharedTablesLock.Acquire([root]);
        Task<bool> blocked;
        using (ExecutionContext.SuppressFlow())
        {
            blocked = Task.Run(() =>
            {
                try
                {
                    using var second = SharedTablesLock.Acquire([root], waitLimit: TimeSpan.FromMilliseconds(250));
                    return false;
                }
                catch (IOException)
                {
                    return true;
                }
            });
        }
        Assert.True(await blocked, "a second independent launcher context must wait for the first lock");
    }

    [Fact]
    public void LockIsReentrantWithinOneOperationAndReleasesForTheNextOperation()
    {
        var root = Path.Combine(Smoke.NewRoot(), "shared tables");
        using (SharedTablesLock.Acquire([root]))
        {
            using var nested = SharedTablesLock.Acquire([root]);
        }
        using var next = SharedTablesLock.Acquire([root], waitLimit: TimeSpan.FromMilliseconds(250));
    }

    [Fact]
    public void DifferentTableRootsCanBeLockedIndependently()
    {
        var root = Path.Combine(Smoke.NewRoot(), "shared tables");
        var other = Path.Combine(Smoke.NewRoot(), "other tables");
        using var first = SharedTablesLock.Acquire([root]);
        using var second = SharedTablesLock.Acquire([other], waitLimit: TimeSpan.FromMilliseconds(250));
    }
}