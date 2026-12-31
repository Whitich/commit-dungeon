using CommitDungeon.History;
using CommitDungeon.Localization;

namespace CommitDungeon.World;

public enum GameState { Playing, Shrine, Won, Dead }

public enum Tone { Normal, Good, Bad, Warning, Dim }

/// <summary>Kept as a key plus arguments, so the log can switch language at any time.</summary>
public sealed record Message(string Key, object[] Args, Tone Tone);

public enum ActionKind { Move, Wait, Use, Descend, KeepOurs, TakeTheirs }

public readonly record struct GameAction(ActionKind Kind, Point Direction = default, ItemKind Item = default)
{
    public static GameAction Move(Point direction) => new(ActionKind.Move, direction);
    public static GameAction Use(ItemKind item) => new(ActionKind.Use, default, item);
}

/// <summary>All rules of the game. Knows nothing about the terminal.</summary>
public sealed class Game
{
    private const int CoffeeHeal = 16;

    private readonly List<List<CommitInfo>> _plan;
    private readonly ulong _seed;
    private readonly Rng _rng;
    private Point _shrine;

    public Game(RepoHistory history)
    {
        History = history;
        _seed = history.Seed;
        _rng = new Rng(_seed ^ 0x5DEECE66DUL);
        _plan = FloorPlan.Create(history.Commits);
        Floor = null!;
        EnterFloor(0);
    }

    public RepoHistory History { get; }
    public Player Player { get; } = new();
    public Floor Floor { get; private set; }
    public int Depth { get; private set; }
    public int FloorCount => _plan.Count;
    public GameState State { get; private set; } = GameState.Playing;
    public List<Message> Log { get; } = [];
    public int Kills { get; private set; }
    public long LinesRefactored { get; private set; }
    public int Turns { get; private set; }

    /// <summary>What ended the run, and the commit that is to blame.</summary>
    public LocalizedName? Killer { get; private set; }
    public CommitInfo? KillerCommit { get; private set; }

    public Room? CurrentRoom => Floor.RoomAt(Player.Position);

    public bool IsOver => State is GameState.Won or GameState.Dead;

    public IEnumerable<Monster> VisibleMonsters => Floor.Monsters.Where(m => Floor.CanSee(Player.Position, m.Position));

    public void Perform(GameAction action)
    {
        if (IsOver) return;
        if (State == GameState.Shrine)
        {
            if (action.Kind is ActionKind.KeepOurs or ActionKind.TakeTheirs) ResolveMerge(action.Kind);
            return;
        }

        var tookTurn = action.Kind switch
        {
            ActionKind.Move => Move(action.Direction),
            ActionKind.Wait => true,
            ActionKind.Use => Use(action.Item),
            ActionKind.Descend => Descend(),
            _ => false,
        };
        if (tookTurn && State == GameState.Playing) EndTurn();
    }

    private void Say(string key, Tone tone = Tone.Normal, params object[] args) => Log.Add(new Message(key, args, tone));

    private void EnterFloor(int depth)
    {
        Depth = depth;
        Floor = FloorBuilder.Build(_plan[depth], depth, depth == _plan.Count - 1, _seed);
        Player.Position = Floor.Start;
        Say(Floor.IsLast ? "log.floor.last" : "log.floor", Tone.Warning, depth + 1, FloorCount);
        Arrive();
    }

    private bool Move(Point direction)
    {
        var target = Player.Position + direction;
        if (Floor.MonsterAt(target) is { } monster)
        {
            AttackMonster(monster);
            return true;
        }
        if (Floor[target] == Tile.Shrine)
        {
            _shrine = target;
            State = GameState.Shrine;
            return false;
        }
        if (!Floor.IsWalkable(target)) return false;

        Player.Position = target;
        if (Floor.Traps.TryGetValue(target, out var trap)) SpringTrap(target, trap);
        if (State == GameState.Dead) return true;
        if (Floor.Items.Remove(target, out var item)) PickUp(item);
        if (Floor[target] == Tile.Stairs) Say(BossAlive ? "log.stairs.locked" : "log.stairs", Tone.Warning);
        Arrive();
        return true;
    }

    private bool BossAlive => Floor.Monsters.Exists(m => m.IsBoss);

    private void Arrive()
    {
        Floor.ExploreFrom(Player.Position);
        if (CurrentRoom is not { Visited: false } room) return;
        room.Visited = true;
        if (room.IsBossRoom) Say(Floor.IsLast ? "log.room.final" : "log.room.boss", Tone.Bad);
        else if (room.Commit.Kind != CommitKind.Change) Say("log.room." + room.Commit.Kind.ToString().ToLowerInvariant(), Tone.Dim);
    }

    private void SpringTrap(Point where, Trap trap)
    {
        Floor.Traps.Remove(where);
        trap.Revealed = true;
        var damage = 3 + _rng.Range(0, 2) + Depth;
        Say("log.trap", Tone.Bad, damage);
        Hurt(damage, new LocalizedName("cause.trap"), Floor.RoomAt(where)!.Commit);
    }

    private void PickUp(ItemKind item)
    {
        switch (item)
        {
            case ItemKind.Linter:
                Player.Attack++;
                Say("log.linter", Tone.Good);
                break;
            case ItemKind.TestSuite:
                Player.Defense++;
                Say("log.testsuite", Tone.Good);
                break;
            default:
                Player.Items[item]++;
                Say("log.pickup", Tone.Good, NameOf(item));
                break;
        }
    }

    public static LocalizedName NameOf(ItemKind item) => new("item." + item.ToString().ToLowerInvariant());

    private bool Use(ItemKind item)
    {
        if (!Player.Items.TryGetValue(item, out var count) || count == 0)
        {
            Say("log.none", Tone.Dim, NameOf(item));
            return false;
        }

        switch (item)
        {
            case ItemKind.Coffee:
                if (Player.Hp == Player.MaxHp)
                {
                    Say("log.coffee.full", Tone.Dim);
                    return false;
                }
                var before = Player.Hp;
                Player.Hp = Math.Min(Player.MaxHp, Player.Hp + CoffeeHeal + 2 * Player.Level);
                Say("log.coffee", Tone.Good, Player.Hp - before);
                break;
            case ItemKind.Duck:
                Floor.ExploreAll();
                Say("log.duck", Tone.Good);
                break;
            case ItemKind.Blame:
                var targets = VisibleMonsters.ToList();
                if (targets.Count == 0)
                {
                    Say("log.blame.nobody", Tone.Dim);
                    return false;
                }
                Say("log.blame", Tone.Good);
                foreach (var monster in targets) DamageMonster(monster, 8 + 2 * Player.Level + 2 * Depth);
                break;
            case ItemKind.Stash:
                Player.Position = Floor.Start;
                foreach (var monster in Floor.Monsters) monster.Awake = monster.WindingUp = false;
                Say("log.stash", Tone.Good);
                Arrive();
                break;
        }
        Player.Items[item]--;
        return true;
    }

    private bool Descend()
    {
        if (Floor[Player.Position] != Tile.Stairs)
        {
            Say("log.stairs.none", Tone.Dim);
            return false;
        }
        if (BossAlive)
        {
            Say("log.stairs.locked", Tone.Warning);
            return false;
        }
        EnterFloor(Depth + 1);
        return false;
    }

    private void ResolveMerge(ActionKind choice)
    {
        Floor[_shrine] = Tile.Floor;
        State = GameState.Playing;
        if (choice == ActionKind.KeepOurs)
        {
            Player.MaxHp += 3;
            Player.Hp = Math.Min(Player.MaxHp, Player.Hp + 15);
            Say("log.merge.ours", Tone.Good);
        }
        else
        {
            Player.Attack++;
            Say("log.merge.theirs", Tone.Good);
        }
    }

    private void AttackMonster(Monster monster)
    {
        monster.Awake = true;
        if (monster.Type.Trait == Trait.Dodges && _rng.Chance(25))
        {
            Say("log.dodge", Tone.Dim, monster.Name);
            return;
        }
        var damage = Math.Max(1, Player.Attack + _rng.Range(-1, 2) - monster.Type.Defense);
        DamageMonster(monster, damage);
    }

    private void DamageMonster(Monster monster, int damage)
    {
        monster.Hp -= damage;
        monster.Awake = true;
        if (monster.Hp > 0)
        {
            Say("log.hit", Tone.Normal, monster.Name, damage, monster.Hp, monster.MaxHp);
            if (monster.Type.Trait == Trait.Splits && !monster.HasSplit && monster.Hp >= 4) Split(monster);
            return;
        }

        Floor.Monsters.Remove(monster);
        Kills++;
        LinesRefactored += monster.Lines;
        Say("log.kill", Tone.Good, monster.Name);
        if (monster.Type == MonsterType.InitialCommit)
        {
            State = GameState.Won;
            return;
        }
        if (monster.IsBoss) Say("log.boss.dead", Tone.Warning);
        GainXp(monster.Type.Xp + Depth);
    }

    private void Split(Monster monster)
    {
        foreach (var direction in Point.Directions)
        {
            var spot = monster.Position + direction;
            if (!Floor.IsWalkable(spot) || spot == Player.Position || Floor.MonsterAt(spot) is not null) continue;
            var half = monster.Hp / 2;
            monster.Hp -= half;
            monster.HasSplit = true;
            Floor.Monsters.Add(new Monster(monster.Type, spot, half, monster.Attack, monster.Room, 0) { Awake = true, HasSplit = true });
            Say("log.split", Tone.Warning, monster.Name);
            return;
        }
    }

    private void GainXp(int amount)
    {
        Player.Xp += amount;
        while (Player.Xp >= Player.XpForNextLevel)
        {
            Player.Xp -= Player.XpForNextLevel;
            Player.Level++;
            Player.MaxHp += 5;
            Player.Hp = Math.Min(Player.MaxHp, Player.Hp + Player.MaxHp / 3);
            if (Player.Level % 2 == 0) Player.Attack++;
            Say("log.level", Tone.Good, Player.Level);
        }
    }

    private void Hurt(int damage, LocalizedName cause, CommitInfo commit)
    {
        Player.Hp = Math.Max(0, Player.Hp - damage);
        if (Player.Hp > 0) return;
        State = GameState.Dead;
        Killer = cause;
        KillerCommit = commit;
    }

    private void EndTurn()
    {
        Turns++;
        foreach (var (spot, trap) in Floor.Traps)
        {
            if (trap.Revealed || Player.Position.DistanceTo(spot) > 2 || !_rng.Chance(40)) continue;
            trap.Revealed = true;
            Say("log.trap.seen", Tone.Warning);
        }

        var toPlayer = Floor.DistancesFrom(Player.Position, Floor.IsWalkable);
        foreach (var monster in Floor.Monsters.ToList())
        {
            if (!monster.Awake)
            {
                // Waking up costs the monster its turn, so walking into a room is never an instant hit.
                monster.Awake = Floor.CanSee(Player.Position, monster.Position);
                continue;
            }
            MonsterTurn(monster, toPlayer);
            if (State == GameState.Dead) return;
        }
    }

    private void MonsterTurn(Monster monster, int[,] toPlayer)
    {
        monster.Turns++;
        if (monster.Type.Trait == Trait.Slow && monster.Turns % 2 == 0) return;

        var isNear = monster.Position.DistanceTo(Player.Position) == 1;
        if (monster.WindingUp)
        {
            monster.WindingUp = false;
            if (isNear) MonsterAttack(monster, "log.boss.slam", 2);
            else Say("log.boss.miss", Tone.Good, monster.Name);
            return;
        }
        if (isNear)
        {
            if (monster.IsBoss && monster.Turns % 4 == 0)
            {
                monster.WindingUp = true;
                Say("log.boss.windup", Tone.Warning, monster.Name);
                return;
            }
            MonsterAttack(monster, "log.hurt", 1);
            return;
        }

        var best = monster.Position;
        foreach (var direction in Point.Directions)
        {
            var next = monster.Position + direction;
            if (!Floor.IsWalkable(next) || next == Player.Position || Floor.MonsterAt(next) is not null) continue;
            // Bosses guard their room.
            if (monster.IsBoss && !monster.Room.ContainsInside(next)) continue;
            if (toPlayer[next.X, next.Y] >= 0 && toPlayer[next.X, next.Y] < toPlayer[best.X, best.Y]) best = next;
        }
        monster.Position = best;
    }

    private void MonsterAttack(Monster monster, string key, int factor)
    {
        var damage = Math.Max(1, (monster.Attack + _rng.Range(-1, 1)) * factor - Player.Defense);
        Say(key, Tone.Bad, monster.Name, damage);
        Hurt(damage, monster.Name, monster.Room.Commit);
    }
}
