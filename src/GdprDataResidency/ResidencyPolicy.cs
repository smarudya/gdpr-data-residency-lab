namespace GdprDataResidency;

/// <summary>
/// Home or target region for a personal-data write.
/// US names a foreign target for EU and AU records. It is not an adequacy finding.
/// </summary>
public enum DataRegion
{
    EU = 1,
    AU = 2,
    US = 3
}

/// <summary>
/// Fail-closed write check. Call <see cref="EnsureWrite"/> with the destination region.
/// </summary>
public sealed class ResidencyPolicy
{
    public ResidencyPolicy(DataRegion home, bool strict)
    {
        if (!Enum.IsDefined(home))
            throw new ArgumentOutOfRangeException(nameof(home));

        Home = home;
        Strict = strict;
    }

    public DataRegion Home { get; }

    public bool Strict { get; }

    /// <summary>
    /// Allows the write when strict mode is off, or when <paramref name="target"/> is <see cref="Home"/>.
    /// Throws <see cref="CrossRegionWriteException"/> when strict mode is on and the regions differ.
    /// </summary>
    public void EnsureWrite(DataRegion target)
    {
        if (!Enum.IsDefined(target))
            throw new ArgumentOutOfRangeException(nameof(target));

        if (Strict && target != Home)
            throw new CrossRegionWriteException(Home, target);
    }
}

public sealed class CrossRegionWriteException : InvalidOperationException
{
    public CrossRegionWriteException(DataRegion home, DataRegion target)
        : base($"Strict residency refused a write into {target}. Home region is {home}.")
    {
        Home = home;
        Target = target;
    }

    public DataRegion Home { get; }

    public DataRegion Target { get; }
}
