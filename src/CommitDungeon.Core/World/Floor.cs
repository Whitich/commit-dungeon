using CommitDungeon.History;

namespace CommitDungeon.World;

public sealed class Floor
{
    public const int Width = 80;
    public const int Height = 16;

    private readonly Tile[,] _tiles = new Tile[Width, Height];
    private readonly bool[,] _explored = new bool[Width, Height];

    public List<Room> Rooms { get; } = [];
    public List<Monster> Monsters { get; } = [];
    public Dictionary<Point, ItemKind> Items { get; } = [];
    public Dictionary<Point, Trap> Traps { get; } = [];
    public Point Start { get; set; }
    public bool IsLast { get; init; }

    public Tile this[Point p]
    {
        get => InBounds(p) ? _tiles[p.X, p.Y] : Tile.Void;
        set => _tiles[p.X, p.Y] = value;
    }

    public static bool InBounds(Point p) => p.X >= 0 && p.X < Width && p.Y >= 0 && p.Y < Height;

    public bool IsWalkable(Point p) => this[p] is Tile.Floor or Tile.Door or Tile.Corridor or Tile.Stairs;

    public Room? RoomAt(Point p) => Rooms.Find(r => r.Contains(p));

    public Monster? MonsterAt(Point p) => Monsters.Find(m => m.Position == p);

    public bool IsExplored(Point p) => !InBounds(p) || _explored[p.X, p.Y];

    /// <summary>Rooms are lit and seen whole. In corridors you only see what is next to you.</summary>
    public bool CanSee(Point from, Point target)
    {
        if (Math.Abs(from.X - target.X) <= 1 && Math.Abs(from.Y - target.Y) <= 1) return true;
        return RoomAt(from)?.Contains(target) ?? false;
    }

    public void ExploreFrom(Point from)
    {
        for (var y = from.Y - 1; y <= from.Y + 1; y++)
            for (var x = from.X - 1; x <= from.X + 1; x++)
                if (InBounds(new Point(x, y))) _explored[x, y] = true;

        if (RoomAt(from) is not { } room) return;
        for (var y = room.Top; y <= room.Bottom; y++)
            for (var x = room.Left; x <= room.Right; x++)
                _explored[x, y] = true;
    }

    public void ExploreAll()
    {
        foreach (var trap in Traps.Values) trap.Revealed = true;
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                _explored[x, y] = true;
    }

    /// <summary>Steps from <paramref name="origin"/> to every reachable tile; -1 where there is no way.</summary>
    public int[,] DistancesFrom(Point origin, Func<Point, bool> canEnter)
    {
        var distance = new int[Width, Height];
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                distance[x, y] = -1;

        var queue = new Queue<Point>();
        distance[origin.X, origin.Y] = 0;
        queue.Enqueue(origin);
        while (queue.TryDequeue(out var current))
        {
            foreach (var direction in Point.Directions)
            {
                var next = current + direction;
                if (!InBounds(next) || distance[next.X, next.Y] >= 0 || !canEnter(next)) continue;
                distance[next.X, next.Y] = distance[current.X, current.Y] + 1;
                queue.Enqueue(next);
            }
        }
        return distance;
    }
}

public static class FloorBuilder
{
    private const int Columns = 4;
    private const int CellWidth = Floor.Width / Columns;
    private const int CellHeight = Floor.Height / 2;

    /// <summary>
    /// Rooms follow the history like a snake: left to right on the top row, then back on the bottom row.
    /// </summary>
    public static Floor Build(IReadOnlyList<CommitInfo> commits, int depth, bool isLast, ulong seed)
    {
        var rng = new Rng(seed + (ulong)(depth + 1) * 0xD1B54A32D192ED03UL);
        var floor = new Floor { IsLast = isLast };

        for (var i = 0; i < commits.Count; i++)
        {
            var (column, row) = Cell(i);
            var width = rng.Range(10, 16);
            var height = rng.Range(3, 5);
            var left = column * CellWidth + 1 + rng.Range(0, 16 - width);
            var top = row * CellHeight + rng.Range(0, 5 - height);
            // The bottom row leaves its first line free for corridors as well.
            var room = new Room(commits[i], left, top, left + width + 1, top + height + 1, i == commits.Count - 1);
            floor.Rooms.Add(room);
            Carve(floor, room);
        }

        for (var i = 1; i < floor.Rooms.Count; i++) Connect(floor, rng, i - 1, i);

        // Merge commits are junctions; one more shortcut per floor keeps the map from being a plain line.
        var shortcuts = Enumerable.Range(0, floor.Rooms.Count).Where(i => Below(i, floor.Rooms.Count) is not null).ToList();
        var extra = shortcuts.Count > 0 ? rng.Pick(shortcuts) : -1;
        foreach (var i in shortcuts)
        {
            var other = Below(i, floor.Rooms.Count)!.Value;
            if (i == extra || commits[i].Kind == CommitKind.Merge || commits[other].Kind == CommitKind.Merge)
                Connect(floor, rng, i, other);
        }

        var start = floor.Rooms[0];
        floor.Start = floor.Rooms.Count == 1 ? new Point(start.Left + 1, start.Center.Y) : start.Center;

        foreach (var room in floor.Rooms) Populate(floor, room, depth, rng);
        return floor;
    }

    private static (int Column, int Row) Cell(int index) =>
        index < Columns ? (index, 0) : (2 * Columns - 1 - index, 1);

    /// <summary>
    /// The room under a top row room, unless they are neighbours in history anyway.
    /// Never the boss room: nobody should stumble into it from the start.
    /// </summary>
    private static int? Below(int index, int count)
    {
        var other = 2 * Columns - 1 - index;
        return index < Columns - 1 && other < count - 1 ? other : null;
    }

    private static void Carve(Floor floor, Room room)
    {
        for (var y = room.Top; y <= room.Bottom; y++)
            for (var x = room.Left; x <= room.Right; x++)
            {
                var p = new Point(x, y);
                floor[p] = room.ContainsInside(p) ? Tile.Floor : Tile.Wall;
            }
    }

    private static void Connect(Floor floor, Rng rng, int first, int second)
    {
        var (a, b) = (floor.Rooms[first], floor.Rooms[second]);
        var (columnA, rowA) = Cell(first);
        var (columnB, _) = Cell(second);

        if (columnA != columnB)
        {
            if (columnA > columnB) (a, b, columnA) = (b, a, columnB);
            var from = new Point(a.Right, rng.Range(a.Top + 1, a.Bottom - 1));
            var to = new Point(b.Left, rng.Range(b.Top + 1, b.Bottom - 1));
            var bend = (columnA + 1) * CellWidth - 1;
            Dig(floor, new Point(from.X + 1, from.Y), new Point(bend, from.Y));
            Dig(floor, new Point(bend, from.Y), new Point(bend, to.Y));
            Dig(floor, new Point(bend, to.Y), new Point(to.X - 1, to.Y));
            floor[from] = floor[to] = Tile.Door;
        }
        else
        {
            if (rowA == 1) (a, b) = (b, a);
            var from = new Point(rng.Range(a.Left + 1, a.Right - 1), a.Bottom);
            var to = new Point(rng.Range(b.Left + 1, b.Right - 1), b.Top);
            const int bend = CellHeight - 1;
            Dig(floor, new Point(from.X, from.Y + 1), new Point(from.X, bend));
            Dig(floor, new Point(from.X, bend), new Point(to.X, bend));
            Dig(floor, new Point(to.X, bend), new Point(to.X, to.Y - 1));
            floor[from] = floor[to] = Tile.Door;
        }
    }

    private static void Dig(Floor floor, Point from, Point to)
    {
        var step = new Point(Math.Sign(to.X - from.X), Math.Sign(to.Y - from.Y));
        // Rooms can touch the line where corridors bend; then there is nothing to dig on this leg.
        if (step.Y < 0 && from.X == to.X && floor[from] != Tile.Corridor && floor[from] != Tile.Void) return;
        for (var p = from; ; p += step)
        {
            if (floor[p] == Tile.Void) floor[p] = Tile.Corridor;
            if (p == to) return;
        }
    }

    private static void Populate(Floor floor, Room room, int depth, Rng rng)
    {
        var commit = room.Commit;
        var isStart = room == floor.Rooms[0];

        if (room.IsBossRoom)
        {
            var type = floor.IsLast ? MonsterType.InitialCommit : MonsterType.BigDiff;
            var spot = room.Center == floor.Start ? new Point(room.Right - 1, room.Center.Y) : room.Center;
            var size = Math.Min(8, (int)Math.Log2(commit.Lines + 1) / 2);
            floor.Monsters.Add(new Monster(type, spot, type.Hp + size + depth * 25, type.Attack + depth * 28 / 10, room, commit.Lines));
            if (!floor.IsLast) floor[new Point(room.Right - 1, room.Top + 1)] = Tile.Stairs;
            floor.Items.TryAdd(new Point(room.Left + 1, room.Bottom - 1), ItemKind.Coffee);
            return;
        }

        if (commit.Kind == CommitKind.Merge && room.Center != floor.Start) floor[room.Center] = Tile.Shrine;
        else if (commit.Kind == CommitKind.Merge) floor[new Point(room.Center.X + 2, room.Center.Y)] = Tile.Shrine;

        if (commit.Kind == CommitKind.Fix)
            for (var i = rng.Range(2, 4); i > 0; i--)
                if (FreeSpot(floor, room, rng, p => IsGoodTrapSpot(floor, p)) is { } trapSpot)
                    floor.Traps[trapSpot] = new Trap();

        if (!isStart)
        {
            var type = commit.Kind == CommitKind.Docs ? MonsterType.Doc : MonsterType.ForExtension(commit.Extension);
            var count = commit.Kind switch
            {
                CommitKind.Merge or CommitKind.Docs => 1,
                CommitKind.Revert or CommitKind.Test => rng.Range(1, 2),
                _ => Math.Clamp((int)Math.Log10(Math.Max(1, commit.Lines)) + rng.Range(0, 1), 1, 3),
            };
            if (type == MonsterType.Imp && commit.Kind != CommitKind.Merge) count++;
            for (var i = 0; i < count; i++)
            {
                if (FreeSpot(floor, room, rng) is not { } spot) continue;
                var affix = rng.Chance(7 + 3 * depth) ? rng.Pick<Affix>([Affix.Legacy, Affix.Async, Affix.Deprecated]) : Affix.None;
                var hp = type.Hp + type.Hp * depth * 7 / 10;
                if (affix == Affix.Legacy) hp *= 2;
                floor.Monsters.Add(new Monster(type, spot, hp, type.Attack + depth * 27 / 10, room, commit.Lines / count, affix));
            }
        }

        foreach (var item in Loot(commit.Kind, rng))
            if (FreeSpot(floor, room, rng) is { } spot)
                floor.Items[spot] = item;
    }

    private static IEnumerable<ItemKind> Loot(CommitKind kind, Rng rng)
    {
        switch (kind)
        {
            case CommitKind.Test:
                yield return rng.Chance(60) ? ItemKind.TestSuite : ItemKind.Coffee;
                break;
            case CommitKind.Docs:
                yield return ItemKind.Duck;
                break;
            case CommitKind.Revert:
                yield return ItemKind.Stash;
                break;
            case CommitKind.Fix:
                yield return rng.Chance(35) ? ItemKind.Linter : ItemKind.Coffee;
                break;
            case CommitKind.Feature:
                yield return rng.Pick<ItemKind>([ItemKind.Coffee, ItemKind.Coffee, ItemKind.Blame, ItemKind.Linter]);
                break;
            case CommitKind.Change:
                if (rng.Chance(65))
                    yield return rng.Pick<ItemKind>([ItemKind.Coffee, ItemKind.Coffee, ItemKind.Coffee, ItemKind.Blame, ItemKind.Stash, ItemKind.Duck, ItemKind.TestSuite]);
                break;
        }
    }

    /// <summary>Traps never touch each other or a doorway, so there is always a way around them.</summary>
    private static bool IsGoodTrapSpot(Floor floor, Point p)
    {
        for (var y = p.Y - 1; y <= p.Y + 1; y++)
            for (var x = p.X - 1; x <= p.X + 1; x++)
                if (floor.Traps.ContainsKey(new Point(x, y)) || floor[new Point(x, y)] == Tile.Door) return false;
        return p.DistanceTo(floor.Start) > 1;
    }

    private static Point? FreeSpot(Floor floor, Room room, Rng rng, Func<Point, bool>? accept = null)
    {
        for (var attempt = 0; attempt < 40; attempt++)
        {
            var p = new Point(rng.Range(room.Left + 1, room.Right - 1), rng.Range(room.Top + 1, room.Bottom - 1));
            if (floor[p] == Tile.Floor && p != floor.Start && floor.MonsterAt(p) is null
                && !floor.Items.ContainsKey(p) && !floor.Traps.ContainsKey(p) && (accept?.Invoke(p) ?? true))
                return p;
        }
        return null;
    }
}
