namespace BackSync.Core;

/// <summary>What Windows tells by itself (A-WIN-1.P2, P3). It may be told on any thread, and must not be held up.</summary>
public interface IDeviceNotices
{
    /// <summary>A partition was connected or removed.</summary>
    event Action? PartitionsChanged;

    /// <summary>The computer got into another network, or out of one.</summary>
    event Action? NetworkChanged;
}

/// <summary>
/// Notices that drives and network places come and go (R-PLC-003): with the notices of Windows, and by looking every
/// 30 seconds in case one was lost. What it finds, <see cref="PlaceRegistry.Changed"/> tells.
/// </summary>
/// <remarks>Drives and the network are looked at apart, so that a NAS that hangs does not hold up a drive.</remarks>
public sealed class PlaceWatcher : IDisposable
{
    private readonly IStore _store;
    private readonly PlaceRegistry _places;
    private readonly DriveRegistry _drives;
    private readonly IPartitions _partitions;
    private readonly IDeviceNotices _notices;
    private readonly INetworkProbe _probe;
    private readonly Round _driveRound;
    private readonly Round _networkRound;

    // Used only within the round of the drives.
    private IReadOnlyList<string>? _mounted;

    public PlaceWatcher(
        IStore store, PlaceRegistry places, DriveRegistry drives, IPartitions partitions, IDeviceNotices notices,
        INetworkProbe probe, TimeProvider time)
    {
        _store = store;
        _places = places;
        _drives = drives;
        _partitions = partitions;
        _notices = notices;
        _probe = probe;
        _driveRound = new Round(LookAtDrives, e => Failed?.Invoke(e), time);
        _networkRound = new Round(LookAtNetwork, e => Failed?.Invoke(e), time);
    }

    /// <summary>Other drives are connected, or one was unlocked; there may be a question about one.</summary>
    public event Action? DrivesChanged;

    /// <summary>A look failed. The next one is made all the same.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Looks now, on another thread, and from then on.</summary>
    public void Start()
    {
        _notices.PartitionsChanged += _driveRound.Ask;
        _notices.NetworkChanged += _networkRound.Ask;
        LookNow();
    }

    /// <summary>Looks at everything soon, for example after the computer has slept. It returns at once.</summary>
    public void LookNow()
    {
        _driveRound.Ask();
        _networkRound.Ask();
    }

    public void Dispose()
    {
        _notices.PartitionsChanged -= _driveRound.Ask;
        _notices.NetworkChanged -= _networkRound.Ask;
        _driveRound.Dispose();
        _networkRound.Dispose();
    }

    /// <summary>The disks are asked only when there is a reason to, because that wakes one that sleeps.</summary>
    private void LookAtDrives(bool isAsked)
    {
        var mounted = _partitions.GetMounted();
        if (!isAsked && _mounted is not null && mounted.SequenceEqual(_mounted))
        {
            return;
        }

        _mounted = null;
        var isSettled = _drives.Look().All(m => m.State is not (DriveState.Locked or DriveState.Unreadable));
        foreach (var place in _store.GetPlaces().Where(p => p.Kind != PlaceKind.Network))
        {
            _places.Look(place.Id);
        }

        // One that is locked keeps its letter when it is unlocked, and so may one that Windows did not remove in the
        // end, so it is asked again each time.
        _mounted = isSettled && !_drives.IsWaiting ? mounted : null;
        DrivesChanged?.Invoke();
    }

    private void LookAtNetwork(bool isAsked)
    {
        foreach (var place in _store.GetPlaces().Where(p => p.Kind == PlaceKind.Network))
        {
            // While the computer answers, a place that is there is left in peace, so that the disks of a NAS can sleep.
            if (isAsked || _places.Last(place.Id)?.State != PlaceState.Present
                || NetworkPath.HostOf(place.Location) is not { } host || !_probe.Answers(host))
            {
                _places.Look(place.Id);
            }
        }
    }

    /// <summary>Calls a look every 30 seconds, and soon when asked to, but never twice at a time.</summary>
    private sealed class Round : IDisposable
    {
        private static readonly TimeSpan Every = TimeSpan.FromSeconds(30);

        // What Windows has just told about is not always ready at once: it is looked at a second time.
        private static readonly TimeSpan SecondLook = TimeSpan.FromSeconds(3);
        private const int LooksWhenAsked = 2;

        private readonly Action<bool> _look;
        private readonly Action<Exception> _failed;
        private readonly ITimer _timer;
        private readonly Lock _lock = new();
        private bool _isLooking;
        private int _asked;

        public Round(Action<bool> look, Action<Exception> failed, TimeProvider time)
        {
            _look = look;
            _failed = failed;
            _timer = time.CreateTimer(_ => Look(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }

        public void Ask()
        {
            lock (_lock)
            {
                _asked = LooksWhenAsked;
                _timer.Change(TimeSpan.Zero, Every);
            }
        }

        public void Dispose() => _timer.Dispose();

        private void Look()
        {
            bool isAsked;
            lock (_lock)
            {
                if (_isLooking)
                {
                    return; // it looks again when this look is over, if it was asked to
                }

                _isLooking = true;
                isAsked = _asked > 0;
                _asked = Math.Max(0, _asked - 1);
            }

            try
            {
                _look(isAsked);
            }
            catch (Exception e)
            {
                _failed(e); // on the thread of a timer it would end the app
            }
            finally
            {
                lock (_lock)
                {
                    _isLooking = false;
                    if (_asked > 0)
                    {
                        _timer.Change(SecondLook, Every);
                    }
                }
            }
        }
    }
}
