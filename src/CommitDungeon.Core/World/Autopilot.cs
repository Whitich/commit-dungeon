namespace CommitDungeon.World;

/// <summary>Finds the next step for auto-explore, and can play a whole game by itself.</summary>
public static class Autopilot
{
    /// <summary>
    /// The next step towards something interesting: loot and unseen places first, then merge shrines,
    /// then the stairs. Null when there is nowhere left to go.
    /// </summary>
    public static Point? NextStep(Game game)
    {
        var floor = game.Floor;
        var here = game.Player.Position;
        var distance = floor.DistancesFrom(here, p =>
            floor.IsExplored(p)
            && (floor.IsWalkable(p) || floor[p] == Tile.Shrine)
            && !(floor.Traps.TryGetValue(p, out var trap) && trap.Revealed)
            && !(floor.MonsterAt(p) is not null && floor.CanSee(here, p)));

        return StepTo(p => floor.Items.ContainsKey(p) || IsFrontier(floor, p))
            ?? StepTo(p => floor[p] == Tile.Shrine)
            ?? StepTo(p => floor[p] == Tile.Stairs);

        Point? StepTo(Func<Point, bool> isGoal)
        {
            Point? goal = null;
            for (var y = 0; y < Floor.Height; y++)
                for (var x = 0; x < Floor.Width; x++)
                {
                    var p = new Point(x, y);
                    if (distance[x, y] <= 0 || !isGoal(p)) continue;
                    if (goal is not { } g || distance[x, y] < distance[g.X, g.Y]) goal = p;
                }
            if (goal is not { } step) return null;

            // Walk back from the goal until we are next to the player.
            while (distance[step.X, step.Y] > 1)
                step = Point.Directions.Select(d => step + d)
                    .First(n => Floor.InBounds(n) && distance[n.X, n.Y] == distance[step.X, step.Y] - 1);
            return step - here;
        }
    }

    private static bool IsFrontier(Floor floor, Point p) =>
        floor.IsWalkable(p) && Point.Directions.Any(d => !floor.IsExplored(p + d));

    /// <summary>A decent, not brilliant, player. Used by --watch and by the balance tests.</summary>
    public static GameAction Decide(Game game)
    {
        var player = game.Player;
        if (game.State == GameState.Shrine)
            return GameAction.Choose(player.Hp * 2 < player.MaxHp ? 0 : 1);
        if (game.State == GameState.Perk)
            return GameAction.Choose(Enumerable.Range(0, 3).MinBy(i => Array.IndexOf(Favourites, game.PerkChoices[i])));

        var enemies = game.VisibleMonsters.ToList();
        if (player.Hp * 5 < player.MaxHp * 2)
        {
            if (player.Items[ItemKind.Coffee] > 0) return GameAction.Use(ItemKind.Coffee);
            if (enemies.Count > 0 && player.Items[ItemKind.Blame] > 0) return GameAction.Use(ItemKind.Blame);
        }

        if (enemies.Count > 0)
        {
            if (player.Recharge == 0 && WantsSkill(game, enemies)) return new GameAction(ActionKind.Skill);
            if (player.Items[ItemKind.Blame] > 0 && (enemies.Count >= 3 || enemies.Exists(e => e.IsBoss)))
                return GameAction.Use(ItemKind.Blame);
            var target = enemies.MinBy(e => (e.Position.DistanceTo(player.Position), e.Hp))!;
            if (target.WindingUp && target.Position.DistanceTo(player.Position) == 1 && StepAway(game, target) is { } escape)
                return GameAction.Move(escape);
            if (StepTowards(game, target.Position) is { } step) return GameAction.Move(step);
        }

        if (game.Floor[player.Position] == Tile.Stairs && !game.Floor.Monsters.Exists(m => m.IsBoss))
            return new GameAction(ActionKind.Descend);
        if (NextStep(game) is { } next) return GameAction.Move(next);
        return new GameAction(ActionKind.Wait);
    }

    private static readonly Perk[] Favourites =
    [
        Perk.RetryLogic, Perk.TypeSafety, Perk.StrictMode, Perk.GarbageCollector, Perk.MoreRam, Perk.Fuzzing,
        Perk.RateLimiter, Perk.DefensiveCopy, Perk.CodeOwner, Perk.CiCd, Perk.OpenSource, Perk.Caffeine,
    ];

    private static bool WantsSkill(Game game, List<Monster> enemies)
    {
        var player = game.Player;
        var near = enemies.Where(e => e.Position.Touches(player.Position)).ToList();
        return game.Hero.Class switch
        {
            HeroClass.Backend => near.Count >= 2 || near.Exists(e => e.WindingUp || e.IsBoss),
            HeroClass.Frontend => !player.Important && enemies.Exists(e => e.Hp > player.Attack),
            HeroClass.Sre => game.RollbackGain >= player.MaxHp / 4,
            _ => true,
        };
    }

    private static Point? StepTowards(Game game, Point target)
    {
        var floor = game.Floor;
        var distance = floor.DistancesFrom(target, p => floor.IsWalkable(p)
            && !(floor.Traps.TryGetValue(p, out var trap) && trap.Revealed)
            && (floor.MonsterAt(p) is null || p == game.Player.Position));
        var here = game.Player.Position;
        if (distance[here.X, here.Y] < 0) return null;
        return Point.Directions.First(d => Floor.InBounds(here + d)
            && distance[(here + d).X, (here + d).Y] == distance[here.X, here.Y] - 1);
    }

    private static Point? StepAway(Game game, Monster from)
    {
        foreach (var direction in Point.Directions)
        {
            var next = game.Player.Position + direction;
            if (game.Floor.IsWalkable(next) && game.Floor.MonsterAt(next) is null
                && !game.Floor.Traps.ContainsKey(next) && next.DistanceTo(from.Position) > 1)
                return direction;
        }
        return null;
    }
}
