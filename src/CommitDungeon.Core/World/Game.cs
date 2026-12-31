using CommitDungeon.History;
using CommitDungeon.Localization;

namespace CommitDungeon.World;

public enum GameState { Playing, Shrine, Perk, Won, Dead }

public enum Tone { Normal, Good, Bad, Warning, Dim }

/// <summary>Kept as a key plus arguments, so the log can switch language at any time.</summary>
public sealed record Message(string Key, object[] Args, Tone Tone);

public enum ActionKind { Move, Wait, Use, Skill, Descend, Choose }

public readonly record struct GameAction(ActionKind Kind, Point Direction = default, ItemKind Item = default, int Choice = 0)
{
    public static GameAction Move(Point direction) => new(ActionKind.Move, direction);
    public static GameAction Use(ItemKind item) => new(ActionKind.Use, default, item);

    /// <summary>At a merge shrine: 0 keeps ours, 1 takes theirs. At a new level: one of the three perks.</summary>
    public static GameAction Choose(int index) => new(ActionKind.Choose, Choice: index);
}

/// <summary>All rules of the game. Knows nothing about terminals or browsers.</summary>
public sealed partial class Game
{
    private const int RollbackTurns = 8;

    private readonly List<List<CommitInfo>> _plan;
    private readonly List<RoomResult[]> _results = [];
    private readonly Queue<int> _healthHistory = new();
    private readonly ulong _seed;
    private readonly Rng _rng;
    private Point _shrine;
    private int _pendingPerks;
    private bool _hasRetried;

    public Game(RepoHistory history, HeroClass hero = HeroClass.Backend)
    {
        History = history;
        Hero = Hero.Of(hero);
        Player = new Player(Hero);
        _seed = history.Seed;
        _rng = new Rng(_seed ^ (0x5DEECE66DUL + (ulong)hero));
        _plan = FloorPlan.Create(history.Commits);
        Floor = null!;
        EnterFloor(0);
    }

    public RepoHistory History { get; }
    public Hero Hero { get; }
    public Player Player { get; }
    public Floor Floor { get; private set; }
    public int Depth { get; private set; }
    public int FloorCount => _plan.Count;
    public GameState State { get; private set; } = GameState.Playing;
    public List<Message> Log { get; } = [];

    /// <summary>What happened during the last action, for damage numbers and sounds.</summary>
    public List<Effect> Effects { get; } = [];

    public IReadOnlyList<Perk> PerkChoices { get; private set; } = [];
    public int Kills { get; private set; }
    public int Score { get; private set; }
    public long LinesRefactored { get; private set; }
    public int Turns { get; private set; }

    /// <summary>What ended the run, and the commit that is to blame.</summary>
    public LocalizedName? Killer { get; private set; }
    public CommitInfo? KillerCommit { get; private set; }

    public Room? CurrentRoom => Floor.RoomAt(Player.Position);

    public bool IsOver => State is GameState.Won or GameState.Dead;

    public IEnumerable<Monster> VisibleMonsters => Floor.Monsters.Where(m => Floor.CanSee(Player.Position, m.Position));

    /// <summary>How every room went, floor by floor.</summary>
    public IReadOnlyList<RoomResult[]> Results() =>
        [.. _results, FloorResult(), .. _plan.Skip(Depth + 1).Select(rooms => new RoomResult[rooms.Count])];

    public void Perform(GameAction action)
    {
        if (IsOver) return;
        Effects.Clear();
        if (State != GameState.Playing)
        {
            if (action.Kind != ActionKind.Choose) return;
            if (State == GameState.Shrine) ResolveMerge(action.Choice);
            else ChoosePerk(action.Choice);
            return;
        }

        var tookTurn = action.Kind switch
        {
            ActionKind.Move => Move(action.Direction),
            ActionKind.Wait => true,
            ActionKind.Use => Use(action.Item),
            ActionKind.Skill => UseSkill(),
            ActionKind.Descend => Descend(),
            _ => false,
        };
        if (tookTurn && State == GameState.Playing) EndTurn();
        if (State == GameState.Playing && _pendingPerks > 0) OfferPerks();
    }

    private void Say(string key, Tone tone = Tone.Normal, params object[] args) => Log.Add(new Message(key, args, tone));

    private void Show(EffectKind kind, Point where, int amount = 0) => Effects.Add(new Effect(kind, where, amount));

    private void EnterFloor(int depth)
    {
        if (depth > 0) _results.Add(FloorResult());
        Depth = depth;
        Floor = FloorBuilder.Build(_plan[depth], depth, depth == _plan.Count - 1, _seed);
        Player.Position = Floor.Start;
        if (Hero.Class == HeroClass.Sre)
            foreach (var trap in Floor.Traps.Values) trap.Revealed = true;
        Say(Floor.IsLast ? "log.floor.last" : "log.floor", Tone.Warning, depth + 1, FloorCount);
        Arrive();
    }

    private RoomResult[] FloorResult() => [.. Floor.Rooms.Select(room =>
    {
        if (State == GameState.Dead && room.Commit == KillerCommit) return RoomResult.Death;
        if (!room.Visited) return RoomResult.Unseen;
        if (Floor.Monsters.Exists(m => m.Room == room)) return RoomResult.Seen;
        return room.IsBossRoom ? RoomResult.Boss : RoomResult.Cleared;
    })];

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
        if (Player.Has(Perk.OpenSource) > 0) Heal(2);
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

    private int Heal(int amount)
    {
        amount = Math.Min(amount, Player.MaxHp - Player.Hp);
        if (amount <= 0) return 0;
        Player.Hp += amount;
        Show(EffectKind.Heal, Player.Position, amount);
        return amount;
    }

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
                Say("log.coffee", Tone.Good, Heal((16 + 2 * Player.Level) * (2 + Player.Has(Perk.Caffeine)) / 2));
                break;
            case ItemKind.Duck:
                Floor.ExploreAll();
                Say("log.duck", Tone.Good);
                break;
            case ItemKind.Blame:
                if (!VisibleMonsters.Any())
                {
                    Say("log.blame.nobody", Tone.Dim);
                    return false;
                }
                Say("log.blame", Tone.Good);
                DamageAllVisible(8 + 2 * Player.Level + 2 * Depth);
                break;
            case ItemKind.Stash:
                foreach (var monster in Floor.Monsters) monster.Awake = monster.WindingUp = false;
                Player.Position = Floor.Start;
                Say("log.stash", Tone.Good);
                Arrive();
                break;
        }
        Player.Items[item]--;
        return true;
    }

    private void DamageAllVisible(int damage)
    {
        foreach (var monster in VisibleMonsters.ToList())
            if (monster.Hp > 0 && State == GameState.Playing) DamageMonster(monster, damage);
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

    private void ResolveMerge(int choice)
    {
        if (choice is < 0 or > 1) return;
        Floor[_shrine] = Tile.Floor;
        State = GameState.Playing;
        if (choice == 0)
        {
            Player.MaxHp += 3;
            Heal(15);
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
        if (monster.Type.Trait == Trait.Dodges && !Player.Important && _rng.Chance(25))
        {
            Say("log.dodge", Tone.Dim, monster.Name);
            return;
        }

        var damage = Math.Max(1, Player.Attack + _rng.Range(-1, 2) - monster.Type.Defense);
        if (monster.IsBoss && Player.Has(Perk.CodeOwner) > 0) damage = damage * 4 / 3;
        var critical = false;
        if (Player.Important)
        {
            Player.Important = false;
            damage *= 3;
            critical = true;
        }
        else if (Player.Has(Perk.Fuzzing) > 0 && _rng.Chance(15 * Player.Has(Perk.Fuzzing)))
        {
            damage *= 2;
            critical = true;
        }
        DamageMonster(monster, damage, critical);
    }

    private void DamageMonster(Monster monster, int damage, bool critical = false)
    {
        monster.Hp -= damage;
        monster.Awake = true;
        Show(monster.Hp <= 0 ? EffectKind.Kill : critical ? EffectKind.Critical : EffectKind.Hit, monster.Position, damage);
        if (monster.Hp > 0)
        {
            Say(critical ? "log.critical" : "log.hit", critical ? Tone.Good : Tone.Normal, monster.Name, damage, monster.Hp, monster.MaxHp);
            if (monster.Type.Trait == Trait.Splits && !monster.HasSplit && monster.Hp >= 4) Split(monster);
            if (monster.IsBoss && !monster.HasCalledHelp && monster.Hp * 2 <= monster.MaxHp) CallHelp(monster);
            return;
        }
        Kill(monster);
    }

    private void Kill(Monster monster)
    {
        Floor.Monsters.Remove(monster);
        Kills++;
        LinesRefactored += monster.Lines;
        Score += monster.IsBoss ? 200 * (Depth + 1) : (monster.Type.Xp + (monster.Affix == Affix.None ? 0 : 10)) * (Depth + 1);
        Say("log.kill", Tone.Good, monster.Name);

        if (monster.Type == MonsterType.InitialCommit)
        {
            Score += 1000 + Math.Max(0, 300 * FloorCount - Turns);
            State = GameState.Won;
            return;
        }

        Heal(2 * Player.Has(Perk.GarbageCollector));
        if (monster.IsBoss) Say("log.boss.dead", Tone.Warning);
        if (monster.Affix != Affix.None && Floor[monster.Position] == Tile.Floor)
            Floor.Items.TryAdd(monster.Position, _rng.Pick<ItemKind>([ItemKind.Coffee, ItemKind.Coffee, ItemKind.Blame, ItemKind.Linter, ItemKind.TestSuite]));
        if (monster.Affix == Affix.Deprecated) Explode(monster);
        if (State == GameState.Playing) GainXp(monster.Type.Xp + Depth + (monster.Affix == Affix.None ? 0 : 4));
    }

    /// <summary>Deprecated monsters take their neighbours with them, friends included.</summary>
    private void Explode(Monster monster)
    {
        var damage = 4 + 2 * Depth;
        Say("log.explode", Tone.Warning, monster.Name);
        Show(EffectKind.Blast, monster.Position);
        foreach (var other in Floor.Monsters.Where(m => m.Position.Touches(monster.Position)).ToList())
            if (other.Hp > 0) DamageMonster(other, damage * 2);
        if (Player.Position.Touches(monster.Position) && State == GameState.Playing)
        {
            Say("log.explode.hurt", Tone.Bad, damage);
            Hurt(damage, monster.Name, monster.Room.Commit);
        }
    }

    private void Split(Monster monster)
    {
        if (FreeNextTo(monster.Position) is not { } spot) return;
        var half = monster.Hp / 2;
        monster.Hp -= half;
        monster.HasSplit = true;
        Floor.Monsters.Add(new Monster(monster.Type, spot, half, monster.Attack, monster.Room, 0) { Awake = true, HasSplit = true });
        Say("log.split", Tone.Warning, monster.Name);
    }

    private void CallHelp(Monster boss)
    {
        boss.HasCalledHelp = true;
        for (var i = 0; i < 2; i++) SpawnTodo(boss.Position, boss.Room);
        Say("log.boss.help", Tone.Bad, boss.Name);
    }

    private void SpawnTodo(Point near, Room room)
    {
        var type = MonsterType.Todo;
        if (FreeNextTo(near) is { } spot)
            Floor.Monsters.Add(new Monster(type, spot, type.Hp + 2 * Depth, type.Attack + Depth, room, 0));
    }

    private Point? FreeNextTo(Point center)
    {
        foreach (var direction in Point.Directions)
        {
            var spot = center + direction;
            if (IsFree(spot)) return spot;
        }
        return null;
    }

    private bool IsFree(Point p) => Floor.IsWalkable(p) && p != Player.Position && Floor.MonsterAt(p) is null;

    private void GainXp(int amount)
    {
        Player.Xp += amount * Hero.XpPercent / 100;
        while (Player.Xp >= Player.XpForNextLevel)
        {
            Player.Xp -= Player.XpForNextLevel;
            Player.Level++;
            Player.MaxHp += 3;
            Heal(Player.MaxHp / 4);
            _pendingPerks++;
            Say("log.level", Tone.Good, Player.Level);
        }
    }

    private void Hurt(int damage, LocalizedName cause, CommitInfo commit)
    {
        Player.Hp = Math.Max(0, Player.Hp - damage);
        Show(EffectKind.Hurt, Player.Position, damage);
        if (Player.Hp > 0) return;
        if (Player.Has(Perk.RetryLogic) > 0 && !_hasRetried)
        {
            _hasRetried = true;
            Player.Hp = Player.MaxHp / 2;
            Say("log.retry", Tone.Warning);
            return;
        }
        State = GameState.Dead;
        Killer = cause;
        KillerCommit = commit;
    }

    private void EndTurn()
    {
        Turns++;
        if (Player.Recharge > 0) Player.Recharge--;
        foreach (var (spot, trap) in Floor.Traps)
        {
            if (trap.Revealed || Player.Position.DistanceTo(spot) > 2 || !_rng.Chance(40)) continue;
            trap.Revealed = true;
            Say("log.trap.seen", Tone.Warning);
        }

        var toPlayer = Floor.DistancesFrom(Player.Position, Floor.IsWalkable);
        foreach (var monster in Floor.Monsters.ToList())
        {
            if (monster.Hp <= 0) continue; // Went down with an exploding friend.
            if (!monster.Awake)
            {
                // Waking up costs the monster its turn, so walking into a room is never an instant hit.
                monster.Awake = Floor.CanSee(Player.Position, monster.Position);
                continue;
            }
            MonsterTurn(monster, toPlayer);
            if (monster is { Affix: Affix.Async, Hp: > 0 } && monster.Turns % 2 == 0 && State == GameState.Playing)
                MonsterTurn(monster, toPlayer);
            if (State != GameState.Playing) return;
        }

        _healthHistory.Enqueue(Player.Hp);
        if (_healthHistory.Count > RollbackTurns) _healthHistory.Dequeue();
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
            if (!IsFree(next)) continue;
            // Bosses guard their room.
            if (monster.IsBoss && !monster.Room.ContainsInside(next)) continue;
            if (toPlayer[next.X, next.Y] >= 0 && toPlayer[next.X, next.Y] < toPlayer[best.X, best.Y]) best = next;
        }
        monster.Position = best;
    }

    private void MonsterAttack(Monster monster, string key, int factor)
    {
        if (_rng.Chance(12 * Player.Has(Perk.DefensiveCopy)))
        {
            Say("log.player.dodge", Tone.Good, monster.Name);
            return;
        }
        var damage = Math.Max(1, (monster.Attack + _rng.Range(-1, 1)) * factor - Player.Defense);
        Say(key, Tone.Bad, monster.Name, damage);
        Hurt(damage, monster.Name, monster.Room.Commit);
        if (State == GameState.Playing && Player.Has(Perk.RateLimiter) > 0) DamageMonster(monster, 2 * Player.Has(Perk.RateLimiter));
    }
}
