namespace NovaisBoost.App;

/// <summary>Uses the Windows Update cache and bounds how long a diagnostic can wait for it.</summary>
internal sealed class CachedUpdateStatus(Func<bool, bool, int?> search, TimeSpan timeout)
{
    private readonly object _gate = new();
    private Task<int?>? _pending;

    public bool? Read()
    {
        Task<int?> current;
        lock (_gate)
        {
            if (_pending is null || _pending.IsCompleted)
                _pending = Task.Run(() => search(false, false));
            current = _pending;
        }

        try
        {
            return current.WaitAsync(timeout).GetAwaiter().GetResult() is >= 0 and var count ? count > 0 : null;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }
}
