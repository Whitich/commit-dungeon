using CommitDungeon.History;
using CommitDungeon.Localization;

namespace CommitDungeon.World;

public readonly record struct Point(int X, int Y)
{
    public static readonly Point[] Directions = [new(0, -1), new(1, 0), new(0, 1), new(-1, 0)];

    public static Point operator +(Point a, Point b) => new(a.X + b.X, a.Y + b.Y);

    public static Point operator -(Point a, Point b) => new(a.X - b.X, a.Y - b.Y);

    /// <summary>Walking distance, since there are no diagonal moves.</summary>
    public int DistanceTo(Point other) => Math.Abs(X - other.X) + Math.Abs(Y - other.Y);

    /// <summary>Next to each other, diagonals included.</summary>
    public bool Touches(Point other) => Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y)) == 1;
}

public enum Tile { Void, Floor, Wall, Door, Corridor, Stairs, Shrine }

public enum ItemKind { Coffee, Duck, Blame, Stash, Linter, TestSuite }

public enum Trait { None, Slow, Dodges, Splits }

/// <param name="Key">Text key of the name.</param>
public sealed record MonsterType(string Key, char Glyph, int Color, int Hp, int Attack, int Defense, int Xp, Trait Trait)
{
    public static readonly MonsterType Imp = new("monster.imp", 'c', 208, 5, 3, 0, 3, Trait.None);
    public static readonly MonsterType Null = new("monster.null", 'n', 141, 9, 4, 0, 5, Trait.None);
    public static readonly MonsterType Wraith = new("monster.wraith", 'i', 117, 7, 4, 1, 5, Trait.None);
    public static readonly MonsterType Slime = new("monster.slime", 's', 212, 10, 3, 0, 3, Trait.Splits);
    public static readonly MonsterType Hound = new("monster.hound", 'h', 203, 6, 6, 0, 6, Trait.None);
    public static readonly MonsterType Gremlin = new("monster.gremlin", 'g', 149, 6, 3, 1, 4, Trait.None);
    public static readonly MonsterType Doc = new("monster.doc", 'd', 180, 14, 4, 0, 4, Trait.Slow);
    public static readonly MonsterType Deadlock = new("monster.deadlock", 'l', 75, 9, 4, 2, 7, Trait.Slow);
    public static readonly MonsterType Heisenbug = new("monster.heisenbug", 'b', 84, 6, 4, 0, 5, Trait.Dodges);

    /// <summary>What bosses call for help.</summary>
    public static readonly MonsterType Todo = new("monster.todo", 't', 229, 4, 2, 0, 1, Trait.None);

    public static readonly MonsterType BigDiff = new("monster.bigdiff", '±', 196, 36, 7, 1, 18, Trait.None);
    public static readonly MonsterType InitialCommit = new("monster.initial", 'Ø', 201, 36, 6, 1, 0, Trait.None);

    /// <summary>The file type a commit touched most decides what lives in its room.</summary>
    public static MonsterType ForExtension(string extension) => extension switch
    {
        "js" or "jsx" or "ts" or "tsx" or "mjs" or "cjs" or "vue" or "svelte" => Imp,
        "cs" or "java" or "kt" or "vb" or "fs" or "scala" or "swift" or "dart" => Null,
        "py" or "rb" or "lua" or "php" or "sh" or "ps1" => Wraith,
        "css" or "scss" or "sass" or "less" or "html" or "htm" or "cshtml" or "razor" or "xaml" or "svg" => Slime,
        "c" or "h" or "cpp" or "hpp" or "cc" or "rs" or "go" or "zig" or "asm" => Hound,
        "json" or "yml" or "yaml" or "toml" or "xml" or "ini" or "lock" or "csproj" or "props" or "sln" or "gradle" => Gremlin,
        "md" or "txt" or "rst" or "adoc" => Doc,
        "sql" or "db" or "prisma" => Deadlock,
        _ => Heisenbug,
    };
}

public sealed class Monster(MonsterType type, Point position, int hp, int attack, Room room, int lines, Affix affix = Affix.None)
{
    public MonsterType Type { get; } = type;
    public Affix Affix { get; } = affix;
    public Point Position { get; set; } = position;
    public int Hp { get; set; } = hp;
    public int MaxHp { get; } = hp;
    public int Attack { get; } = attack;
    public Room Room { get; } = room;

    /// <summary>Lines of the commit that go to the player's total.</summary>
    public int Lines { get; } = lines;

    public bool IsBoss => Type == MonsterType.BigDiff || Type == MonsterType.InitialCommit;
    public char Glyph => Affix == Affix.None ? Type.Glyph : char.ToUpperInvariant(Type.Glyph);
    public bool Awake { get; set; }
    public bool HasSplit { get; set; }
    public bool HasCalledHelp { get; set; }
    public int Turns { get; set; }

    /// <summary>A boss that is about to hit very hard. Step away!</summary>
    public bool WindingUp { get; set; }

    public LocalizedName Name
    {
        get
        {
            var name = Type == MonsterType.BigDiff ? new LocalizedName(Type.Key, Room.Commit.Lines) : new LocalizedName(Type.Key);
            return Affix == Affix.None ? name : new LocalizedName("affix." + Affix.ToString().ToLowerInvariant(), name);
        }
    }
}

/// <summary>A room is a commit. Bounds include the walls.</summary>
public sealed class Room(CommitInfo commit, int left, int top, int right, int bottom, bool isBossRoom)
{
    public CommitInfo Commit { get; } = commit;
    public int Left { get; } = left;
    public int Top { get; } = top;
    public int Right { get; } = right;
    public int Bottom { get; } = bottom;
    public bool IsBossRoom { get; } = isBossRoom;
    public bool Visited { get; set; }

    public Point Center => new((Left + Right) / 2, (Top + Bottom) / 2);

    /// <summary>Doors sit in the wall, so standing in a doorway counts as being in the room.</summary>
    public bool Contains(Point p) => p.X >= Left && p.X <= Right && p.Y >= Top && p.Y <= Bottom;

    public bool ContainsInside(Point p) => p.X > Left && p.X < Right && p.Y > Top && p.Y < Bottom;
}

public sealed class Trap
{
    public bool Revealed { get; set; }
}

public sealed class Player(Hero hero)
{
    public Point Position { get; set; }
    public int Hp { get; set; } = hero.Hp;
    public int MaxHp { get; set; } = hero.Hp;
    public int Attack { get; set; } = hero.Attack;
    public int Defense { get; set; } = hero.Defense;
    public int Level { get; set; } = 1;
    public int Xp { get; set; }
    public int XpForNextLevel => 12 + 9 * (Level - 1);

    /// <summary>Turns until the skill is ready again.</summary>
    public int Recharge { get; set; }

    /// <summary>The next hit does triple damage.</summary>
    public bool Important { get; set; }

    public Dictionary<ItemKind, int> Items { get; } = new()
    {
        [ItemKind.Coffee] = hero.Coffee, [ItemKind.Duck] = 0, [ItemKind.Blame] = 0, [ItemKind.Stash] = hero.Stash,
    };

    public Dictionary<Perk, int> Perks { get; } = [];

    public int Has(Perk perk) => Perks.GetValueOrDefault(perk);
}
