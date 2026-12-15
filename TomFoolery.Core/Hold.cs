namespace TomFoolery.Core;

public static class Hold
{
    public static readonly TimeSpan Minimum = TimeSpan.FromMilliseconds(16);

    public static TimeSpan Jittered(TimeSpan baseHold, float jitter, Random rng)
    {
        var factor = 1 + (jitter * ((2 * rng.NextDouble()) - 1));
        var hold = baseHold * factor;
        return hold < Minimum ? Minimum : hold;
    }
}
