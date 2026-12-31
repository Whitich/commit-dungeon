using CommitDungeon.History;
using CommitDungeon.World;
using Xunit;
using Xunit.Abstractions;

namespace CommitDungeon.Tests;

public class GameTests(ITestOutputHelper output)
{
    private static readonly string[] Subjects =
        ["fix: crash", "feat: search", "Merge branch 'x'", "docs: readme", "test: api", "cleanup", "wip", "Revert \"wip\"", "bump deps"];

    private static readonly string[] Extensions = ["cs", "ts", "css", "py", "go", "json", "md", "sql", "bin"];

    public static RepoHistory FakeRepo(int commits, int seed)
    {
        var random = new Random(seed);
        var list = Enumerable.Range(0, commits).Select(i =>
        {
            var subject = random.Next(Subjects.Length);
            return new CommitInfo($"{seed:x4}{i:x36}", subject == 2 ? 2 : 1, "Ada", "2026-01-01", Subjects[subject],
                (int)Math.Pow(10, random.NextDouble() * 4), Extensions[random.Next(Extensions.Length)]);
        }).ToList();
        return new RepoHistory("fake", list[0].Hash, commits, list);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(9)]
    [InlineData(56)]
    [InlineData(168)]
    public void Every_room_can_be_reached(int commits)
    {
        for (var seed = 0; seed < 150; seed++)
        {
            var repo = FakeRepo(commits, seed);
            var plan = FloorPlan.Create(repo.Commits);
            for (var depth = 0; depth < plan.Count; depth++)
            {
                var floor = FloorBuilder.Build(plan[depth], depth, depth == plan.Count - 1, repo.Seed);
                var distance = floor.DistancesFrom(floor.Start, p => floor.IsWalkable(p) && !floor.Traps.ContainsKey(p));
                foreach (var room in floor.Rooms)
                {
                    var spot = new Point(room.Center.X - 1, room.Center.Y);
                    Assert.True(distance[spot.X, spot.Y] >= 0 || floor.Traps.ContainsKey(spot), $"seed {seed}, floor {depth}");
                }
                Assert.All(floor.Items.Keys, p => Assert.True(distance[p.X, p.Y] >= 0));
                Assert.All(floor.Monsters, m => Assert.True(distance[m.Position.X, m.Position.Y] >= 0));
                Assert.Single(floor.Monsters, m => m.IsBoss);
            }
        }
    }

    [Fact]
    public void Same_head_gives_the_same_game()
    {
        Assert.Equal(Trace(FakeRepo(80, 3)), Trace(FakeRepo(80, 3)));
        Assert.NotEqual(Trace(FakeRepo(80, 3)), Trace(FakeRepo(80, 4)));

        static string Trace(RepoHistory repo)
        {
            var game = new Game(repo);
            for (var i = 0; i < 400 && !game.IsOver; i++) game.Perform(Autopilot.Decide(game));
            return $"{game.Player.Position} {game.Player.Hp} {game.Turns} {string.Join(',', game.Log.Select(m => m.Key))}";
        }
    }

    /// <summary>A simple bot should sometimes win and sometimes lose, and never get stuck.</summary>
    [Theory]
    [InlineData(1, 20, 100)]
    [InlineData(12, 60, 100)]
    [InlineData(30, 40, 92)]
    [InlineData(168, 20, 85)]
    public void The_game_is_winnable_but_not_trivial(int commits, int minWins, int maxWins)
    {
        const int games = 50;
        var results = new Dictionary<HeroClass, int>();
        foreach (var hero in Enum.GetValues<HeroClass>())
        {
            var wins = 0;
            var turns = 0L;
            var level = 0;
            var deaths = new SortedDictionary<int, int>();
            for (var seed = 0; seed < games; seed++)
            {
                var game = new Game(FakeRepo(commits, seed), hero);
                var actions = 0;
                while (!game.IsOver)
                {
                    game.Perform(Autopilot.Decide(game));
                    Assert.True(++actions < 20_000, $"{hero} is stuck with seed {seed} on floor {game.Depth + 1}");
                    Assert.InRange(game.Player.Hp, 0, game.Player.MaxHp);
                }
                turns += game.Turns;
                level += game.Player.Level;
                if (game.State == GameState.Won) wins++;
                else deaths[game.Depth + 1] = deaths.GetValueOrDefault(game.Depth + 1) + 1;
            }
            output.WriteLine($"{commits} commits, {hero}: {wins * 100 / games}% wins, {turns / games} turns, level {level / games}, deaths by floor: {string.Join(' ', deaths)}");
            results[hero] = wins * 100 / games;
        }
        Assert.All(results.Values, percent => Assert.InRange(percent, minWins, maxWins));
    }

    [Fact]
    public void Demo_can_be_played_to_the_end()
    {
        var game = new Game(DemoHistory.Create());
        for (var i = 0; i < 20_000 && !game.IsOver; i++) game.Perform(Autopilot.Decide(game));
        output.WriteLine($"{game.State} on floor {game.Depth + 1}/{game.FloorCount}, {game.Turns} turns");
        Assert.True(game.IsOver);
    }

    [Fact]
    public void Stairs_stay_locked_while_the_boss_lives()
    {
        var game = new Game(FakeRepo(30, 1));
        var stairs = (from x in Enumerable.Range(0, Floor.Width)
                      from y in Enumerable.Range(0, Floor.Height)
                      let p = new Point(x, y)
                      where game.Floor[p] == Tile.Stairs
                      select p).Single();
        game.Player.Position = stairs;
        game.Perform(new GameAction(ActionKind.Descend));
        Assert.Equal(0, game.Depth);

        game.Floor.Monsters.Clear();
        game.Perform(new GameAction(ActionKind.Descend));
        Assert.Equal(1, game.Depth);
    }

    [Fact]
    public void A_new_level_offers_three_different_perks()
    {
        var game = new Game(FakeRepo(60, 5));
        var offers = 0;
        while (!game.IsOver)
        {
            game.Perform(Autopilot.Decide(game));
            if (game.State != GameState.Perk) continue;
            offers++;
            Assert.Equal(3, game.PerkChoices.Distinct().Count());
            Assert.All(game.PerkChoices, p => Assert.True(game.Player.Has(p) < Perks.Limit(p)));
        }
        Assert.True(offers > 3);
        Assert.InRange(offers, game.Player.Level - 2, game.Player.Level - 1);
    }

    [Fact]
    public void The_boss_room_has_one_door()
    {
        for (var seed = 0; seed < 100; seed++)
        {
            var boss = new Game(FakeRepo(64, seed)).Floor;
            var room = boss.Rooms[^1];
            var doors = Enumerable.Range(0, Floor.Width * Floor.Height)
                .Select(i => new Point(i % Floor.Width, i / Floor.Width))
                .Count(p => room.Contains(p) && boss[p] == Tile.Door);
            Assert.Equal(1, doors);
        }
    }

    [Fact]
    public void Force_push_throws_monsters_away()
    {
        var game = new Game(FakeRepo(30, 1), HeroClass.Backend);
        var room = game.Floor.Rooms[1];
        game.Floor.Monsters.Clear();
        game.Player.Position = new Point(room.Left + 2, room.Center.Y);
        for (var x = room.Left; x <= room.Right; x++) game.Floor.Traps.Remove(new Point(x, room.Center.Y));
        var monster = new Monster(MonsterType.Doc, new Point(room.Left + 3, room.Center.Y), 100, 1, room, 0);
        game.Floor.Monsters.Add(monster);

        game.Perform(new GameAction(ActionKind.Skill));

        Assert.True(monster.Position.X >= room.Left + 5, $"still at {monster.Position.X - room.Left}");
        Assert.True(monster.Hp < 100);
        Assert.True(game.Player.Recharge > 5);
    }

    [Fact]
    public void Results_cover_every_room()
    {
        var game = new Game(FakeRepo(60, 2));
        while (!game.IsOver) game.Perform(Autopilot.Decide(game));
        var plan = FloorPlan.Create(game.History.Commits);
        Assert.Equal(plan.Select(f => f.Count), game.Results().Select(f => f.Length));
        Assert.Equal(RoomResult.Boss, game.Results()[0][^1]);
    }

    [Fact]
    public void The_daily_dungeon_changes_every_day()
    {
        var day = new DateOnly(2027, 1, 1);
        Assert.Equal(DailyHistory.Create(day).Seed, DailyHistory.Create(day).Seed);
        Assert.Equal(DailyHistory.Create(day).Commits.Select(c => c.Subject), DailyHistory.Create(day).Commits.Select(c => c.Subject));
        Assert.NotEqual(DailyHistory.Create(day).Seed, DailyHistory.Create(day.AddDays(1)).Seed);
        Assert.Equal("Initial commit", DailyHistory.Create(day).Commits[^1].Subject);
    }
}
