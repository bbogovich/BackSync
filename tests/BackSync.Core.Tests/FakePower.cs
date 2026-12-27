namespace BackSync.Core.Tests;

/// <summary>A computer whose power the test decides.</summary>
internal sealed class FakePower : IPower
{
    private PowerNow _now = new(true);

    public event Action? Changed;

    public PowerNow Now
    {
        get => _now;
        set
        {
            _now = value;
            Changed?.Invoke();
        }
    }

    /// <summary>What was asked for, in order.</summary>
    public List<bool> Awake { get; } = [];

    public void KeepAwake(bool isNeeded) => Awake.Add(isNeeded);
}
