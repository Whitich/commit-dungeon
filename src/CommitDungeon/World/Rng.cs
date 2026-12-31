namespace CommitDungeon.World;

/// <summary>SplitMix64. Own implementation, so a dungeon stays the same across .NET versions.</summary>
public sealed class Rng(ulong seed)
{
    private ulong _state = seed;

    private ulong Next()
    {
        var z = _state += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>A number from min to max, both included.</summary>
    public int Range(int min, int max) => min + (int)(Next() % (ulong)(max - min + 1));

    public bool Chance(int percent) => Range(1, 100) <= percent;

    public T Pick<T>(IReadOnlyList<T> list) => list[Range(0, list.Count - 1)];
}
