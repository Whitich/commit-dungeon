namespace CommitDungeon.World;

public enum HeroClass { Backend, Frontend, Sre, Intern }

/// <param name="Recharge">Turns before the skill (F) can be used again.</param>
/// <param name="XpPercent">How fast this hero learns.</param>
public sealed record Hero(HeroClass Class, int Hp, int Attack, int Defense, int Coffee, int Stash, int Recharge, int XpPercent)
{
    public static readonly Hero[] All =
    [
        new(HeroClass.Backend, 42, 5, 1, 1, 0, 12, 100),
        new(HeroClass.Frontend, 32, 6, 1, 1, 0, 9, 100),
        new(HeroClass.Sre, 39, 5, 1, 2, 1, 15, 100),
        new(HeroClass.Intern, 34, 4, 1, 1, 0, 10, 120),
    ];

    public static Hero Of(HeroClass heroClass) => All[(int)heroClass];

    public string TextKey => "hero." + Class.ToString().ToLowerInvariant();
}

/// <summary>Pick one of three at every new level.</summary>
public enum Perk
{
    StrictMode, TypeSafety, MoreRam, GarbageCollector, Fuzzing, DefensiveCopy,
    RateLimiter, CiCd, Caffeine, RetryLogic, CodeOwner, OpenSource,
}

public static class Perks
{
    public static readonly Perk[] All = Enum.GetValues<Perk>();

    /// <summary>How often one perk can be taken.</summary>
    public static int Limit(Perk perk) => perk switch
    {
        Perk.RetryLogic or Perk.CodeOwner or Perk.OpenSource => 1,
        Perk.CiCd or Perk.Caffeine or Perk.DefensiveCopy => 2,
        Perk.StrictMode or Perk.TypeSafety or Perk.MoreRam => 9,
        _ => 3,
    };

    public static string TextKey(Perk perk) => "perk." + perk.ToString().ToLowerInvariant();
}

/// <summary>Rare, stronger monsters. They are drawn as capitals and always drop something.</summary>
public enum Affix { None, Legacy, Async, Deprecated }

public enum EffectKind { Hit, Critical, Hurt, Heal, Kill, Blast }

/// <summary>Something to show or play for a moment. Has no influence on the game.</summary>
public readonly record struct Effect(EffectKind Kind, Point Where, int Amount);

public enum RoomResult { Unseen, Seen, Cleared, Boss, Death }
