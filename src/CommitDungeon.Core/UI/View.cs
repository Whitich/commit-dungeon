using CommitDungeon.History;
using CommitDungeon.Localization;
using CommitDungeon.World;

namespace CommitDungeon.UI;

/// <summary>Draws the game onto a <see cref="Screen"/>.</summary>
public sealed class View(Screen screen, bool ascii)
{
    private const int MapTop = 2;
    private const int CommitRow = 18;
    private const int LogTop = 19;
    private const int LogRows = 4;

    private static readonly string[] Logo =
    [
        @"  ___ ___  __  __ __  __ ___ _____ ",
        @" / __/ _ \|  \/  |  \/  |_ _|_   _|",
        @"| (_| (_) | |\/| | |\/| || |  | |  ",
        @" \___\___/|_|  |_|_|  |_|___| |_|  ",
        @" ___  _   _ _  _  ___ ___ ___  _  _ ",
        @"|   \| | | | \| |/ __| __/ _ \| \| |",
        @"| |) | |_| | .` | (_ | _| (_) | .` |",
        @"|___/ \___/|_|\_|\___|___\___/|_|\_|",
    ];

    public Language Language { get; set; }

    private string T(string key, params object[] args) => Text.Get(Language, key, args);

    public void Title(RepoHistory history, int floors, int best)
    {
        screen.Clear();
        for (var i = 0; i < Logo.Length; i++)
            screen.Center(2 + i, Logo[i], i < 4 ? Palette.Accent : Palette.Warning, true);
        screen.Center(11, T("title.tagline"));
        screen.Center(13, T("title.repo", Glyphs.Truncate(history.Name, 30), history.TotalCommits, floors), Palette.Good, true);
        screen.Center(14, T("title.story"), Palette.Dim);
        if (best > 0) screen.Center(16, T("title.best", best), Palette.Warning);
        screen.Center(18, T("title.start"));
        screen.Center(20, T("title.language"), Palette.Warning, true);
    }

    public void Help()
    {
        screen.Clear();
        screen.Center(1, T("help.title"), Palette.Accent, true);
        string[] keys = ["move", "explore", "skill", "items", "wait", "descend", "language"];
        for (var i = 0; i < keys.Length; i++) screen.Put(6, 3 + i, T("help." + keys[i]));

        (char Glyph, int Color, string Key)[] items =
            [('!', Palette.Good, "coffee"), ('u', Palette.Warning, "duck"), ('?', Palette.Bad, "blame"), ('*', Palette.Accent, "stash")];
        for (var i = 0; i < items.Length; i++)
        {
            screen.Put(6, 11 + i, items[i].Glyph, items[i].Color, true);
            screen.Put(9, 11 + i, T("help." + items[i].Key));
        }
        screen.Put(6, 16, T("help.rooms1"), Palette.Dim);
        screen.Put(6, 17, T("help.rooms2"), Palette.Dim);
        screen.Put(6, 19, T("help.elites"));
        screen.Put(6, 20, T("help.boss"), Palette.Warning);
        screen.Center(22, T("help.back"), Palette.Dim);
    }

    public void Heroes()
    {
        screen.Clear();
        screen.Center(1, T("heroes.title"), Palette.Accent, true);
        for (var i = 0; i < Hero.All.Length; i++)
        {
            var hero = Hero.All[i];
            var y = 4 + i * 4;
            screen.Put(6, y, $"[{i + 1}]", Palette.Warning, true);
            screen.Put(10, y, T(hero.TextKey), Palette.Text, true);
            screen.Put(34, y, T("heroes.stats", hero.Hp, hero.Attack, hero.Defense), Palette.Dim);
            screen.Put(10, y + 1, T(hero.TextKey + ".text"));
            screen.Put(10, y + 2, T(hero.TextKey + ".skill") + ": " + T(hero.TextKey + ".skill.text"), Palette.Good);
        }
        screen.Center(21, T("heroes.keys"), Palette.Dim);
    }

    public void Play(Game game, bool confirmQuit)
    {
        screen.Clear();
        Header(game);
        Map(game);
        CommitLine(game);

        var first = Math.Max(0, game.Log.Count - LogRows);
        for (var i = first; i < game.Log.Count; i++)
        {
            var message = game.Log[i];
            screen.Put(1, LogTop + i - first, Glyphs.Truncate(T(message.Key, message.Args), Screen.Width - 2), ColorOf(message.Tone));
        }

        if (confirmQuit)
        {
            screen.Put(1, 23, T("ui.quit"), Palette.Warning, true);
        }
        else
        {
            var items = game.Player.Items;
            screen.Put(1, 23, T("ui.items", items[ItemKind.Coffee], items[ItemKind.Duck], items[ItemKind.Blame], items[ItemKind.Stash]), Palette.Accent);
            var keys = T("ui.keys");
            screen.Put(Screen.Width - 1 - Glyphs.Width(keys), 23, keys, Palette.Dim);

            var ready = game.Player.Recharge == 0;
            var skill = T(game.Hero.TextKey + ".skill");
            screen.Put(48, 23, ready ? T("ui.skill.ready", skill) : T("ui.skill.wait", skill, game.Player.Recharge),
                game.Player.Important ? Palette.Bad : ready ? Palette.Warning : Palette.Dim, ready);
        }

        if (game.State == GameState.Shrine) MergeBox();
        if (game.State == GameState.Perk) PerkBox(game);
    }

    public void End(Game game, int best, bool isNewBest)
    {
        screen.Clear();
        var won = game.State == GameState.Won;
        screen.Center(1, T(won ? "end.won" : "end.dead"), won ? Palette.Good : Palette.Bad, true);

        if (won)
        {
            screen.Center(4, T("end.wonText"));
        }
        else
        {
            screen.Center(3, T("end.cause", game.Killer!), Palette.Text, true);
            screen.Center(5, T("end.blame"), Palette.Dim);
            var commit = game.KillerCommit!;
            screen.Center(6, Glyphs.Truncate($"{commit.ShortHash} {commit.Subject}", 74), Palette.Warning);
            screen.Center(7, Glyphs.Truncate($"{commit.Author}, {commit.Date}", 74), Palette.Dim);
        }

        screen.Put(14, 10, T("end.score", game.Score), Palette.Warning, true);
        screen.Put(14, 11, isNewBest ? T("end.newbest") : T("end.best", best), isNewBest ? Palette.Good : Palette.Dim, isNewBest);
        string[] stats =
        [
            T(game.Hero.TextKey),
            T("end.floor", game.Depth + 1, game.FloorCount),
            T("end.level", game.Player.Level),
            T("end.kills", game.Kills),
            T("end.lines", game.LinesRefactored),
            T("end.turns", game.Turns),
        ];
        for (var i = 0; i < stats.Length; i++) screen.Put(14, 13 + i, stats[i]);

        // The run as a contribution graph: one row per floor, one square per commit.
        var results = game.Results();
        for (var floor = 0; floor < results.Count; floor++)
            for (var room = 0; room < results[floor].Length; room++)
            {
                var color = results[floor][room] switch
                {
                    RoomResult.Cleared => Palette.Good,
                    RoomResult.Seen => Palette.Warning,
                    RoomResult.Boss => Palette.Merge,
                    RoomResult.Death => Palette.Bad,
                    _ => Palette.Dark,
                };
                screen.Put(46 + room * 3, 11 + floor, ascii ? "##" : "██", color);
            }
        screen.Center(21, T("end.keys"), Palette.Accent);
    }

    private void Header(Game game)
    {
        screen.Put(1, 0, "COMMIT DUNGEON", Palette.Accent, true);
        screen.Put(17, 0, Glyphs.Truncate(game.History.Name, 40), Palette.Dim);
        var floor = T("ui.floor", game.Depth + 1, game.FloorCount);
        screen.Put(Screen.Width - 1 - floor.Length, 0, floor, Palette.Text, true);

        var player = game.Player;
        const int barWidth = 16;
        var filled = (int)Math.Ceiling((double)player.Hp / player.MaxHp * barWidth);
        var color = player.Hp * 3 <= player.MaxHp ? Palette.Bad : player.Hp * 3 <= player.MaxHp * 2 ? Palette.Warning : Palette.Good;
        var label = T("ui.hp");
        screen.Put(1, 1, label, Palette.Text, true);
        var x = label.Length + 2;
        screen.Put(x, 1, new string(ascii ? '#' : '█', filled), color);
        screen.Put(x + filled, 1, new string(ascii ? '.' : '░', barWidth - filled), Palette.Dark);
        var hp = $"{player.Hp}/{player.MaxHp}";
        screen.Put(x + barWidth + 1, 1, hp, color, true);
        screen.Put(x + barWidth + hp.Length + 4, 1,
            T("ui.stats", player.Attack, player.Defense, player.Level, player.Xp, player.XpForNextLevel, game.Score));
    }

    private void Map(Game game)
    {
        var floor = game.Floor;
        for (var y = 0; y < Floor.Height; y++)
            for (var x = 0; x < Floor.Width; x++)
            {
                var p = new Point(x, y);
                if (!floor.IsExplored(p)) continue;
                var visible = floor.CanSee(game.Player.Position, p);
                var (glyph, color, bold) = Look(floor, p);
                if (floor[p] is not Tile.Void || glyph != ' ')
                    screen.Put(x, MapTop + y, glyph, visible || bold ? color : Palette.Dark, bold);
            }

        foreach (var monster in game.VisibleMonsters)
            screen.Put(monster.Position.X, MapTop + monster.Position.Y, monster.WindingUp ? '!' : GlyphOf(monster),
                monster.WindingUp ? Palette.Warning : monster.Type.Color, true);
        var isHurt = game.Effects.Exists(e => e.Kind == EffectKind.Hurt);
        screen.Put(game.Player.Position.X, MapTop + game.Player.Position.Y, '@',
            isHurt ? Palette.Bad : game.Player.Important ? Palette.Warning : Palette.Player, true);
        foreach (var effect in game.Effects) Draw(effect);
    }

    /// <summary>Damage numbers float next to whoever was hit until the next frame.</summary>
    private void Draw(Effect effect)
    {
        var (x, y) = (effect.Where.X, MapTop + effect.Where.Y);
        if (effect.Kind == EffectKind.Blast)
        {
            for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                    if ((dx, dy) != (0, 0)) screen.Put(x + dx, y + dy, '*', Palette.Bad, true);
            return;
        }
        if (effect.Amount == 0) return;
        if (effect.Kind == EffectKind.Kill) screen.Put(x, y, '*', Palette.Warning, true);
        var (text, color) = effect.Kind switch
        {
            EffectKind.Heal => ("+" + effect.Amount, Palette.Good),
            EffectKind.Hurt => ("-" + effect.Amount, Palette.Bad),
            EffectKind.Critical => ("-" + effect.Amount + "!", Palette.Warning),
            _ => ("-" + effect.Amount, Palette.Player),
        };
        // The player's numbers go below, everybody else's above, so they do not cover each other.
        var below = effect.Kind is EffectKind.Heal or EffectKind.Hurt;
        screen.Put(Math.Min(x + 1, Screen.Width - text.Length), Math.Max(MapTop, below ? y + 1 : y - 1), text, color, true);
    }

    private char GlyphOf(Monster monster) => !ascii ? monster.Glyph
        : monster.Type == MonsterType.BigDiff ? '%'
        : monster.Type == MonsterType.InitialCommit ? '0'
        : monster.Glyph;

    private (char Glyph, int Color, bool Bold) Look(Floor floor, Point p)
    {
        if (floor.Items.TryGetValue(p, out var item))
            return item switch
            {
                ItemKind.Coffee => ('!', Palette.Good, true),
                ItemKind.Duck => ('u', Palette.Warning, true),
                ItemKind.Blame => ('?', Palette.Bad, true),
                ItemKind.Stash => ('*', Palette.Accent, true),
                ItemKind.Linter => (')', Palette.Accent, true),
                _ => ('[', Palette.Accent, true),
            };
        if (floor.Traps.TryGetValue(p, out var trap) && trap.Revealed) return ('^', Palette.Bad, true);

        return floor[p] switch
        {
            Tile.Floor => (ascii ? '.' : '·', Palette.Dim, false),
            Tile.Wall => (WallGlyph(floor, p), Palette.Wall, false),
            Tile.Door => ('+', Palette.Warning, false),
            Tile.Corridor => (ascii ? '#' : '░', Palette.Dim, false),
            Tile.Stairs => ('>', Palette.Warning, true),
            Tile.Shrine => ('&', Palette.Merge, true),
            _ => (' ', Palette.Text, false),
        };
    }

    private char WallGlyph(Floor floor, Point p)
    {
        var room = floor.RoomAt(p)!;
        var side = p.X == room.Left || p.X == room.Right;
        var edge = p.Y == room.Top || p.Y == room.Bottom;
        if (ascii) return side && edge ? '+' : side ? '|' : '-';
        if (!edge) return '│';
        if (!side) return '─';
        if (p.Y == room.Top) return p.X == room.Left ? '┌' : '┐';
        return p.X == room.Left ? '└' : '┘';
    }

    private void CommitLine(Game game)
    {
        if (game.CurrentRoom is not { } room)
        {
            screen.Put(1, CommitRow, T("ui.corridor"), Palette.Dark);
            return;
        }
        var commit = room.Commit;
        var signature = Glyphs.Truncate(commit.Author, 18) + " " + commit.Date;
        screen.Put(1, CommitRow, commit.ShortHash, Palette.Warning);
        var subject = commit.Subject.Length > 0 ? commit.Subject : "...";
        screen.Put(9, CommitRow, Glyphs.Truncate(subject, Screen.Width - 12 - Glyphs.Width(signature)), KindColor(commit.Kind), true);
        screen.Put(Screen.Width - 1 - Glyphs.Width(signature), CommitRow, signature, Palette.Dim);
    }

    private void MergeBox()
    {
        const int left = 20, top = 7, width = 40;
        for (var y = 0; y < 7; y++) screen.Put(left, top + y, new string(' ', width));
        screen.Put(left + 1, top, "<<<<<<< ours", Palette.Merge, true);
        screen.Put(left + 3, top + 1, T("merge.ours"), Palette.Good);
        screen.Put(left + 1, top + 3, "======= " + T("merge.title"), Palette.Merge, true);
        screen.Put(left + 3, top + 5, T("merge.theirs"), Palette.Warning);
        screen.Put(left + 1, top + 6, ">>>>>>> theirs", Palette.Merge, true);
    }

    private void PerkBox(Game game)
    {
        const int left = 12, top = 4, width = 56;
        var (side, edge) = ascii ? ('|', '-') : ('║', '═');
        for (var y = 0; y < 13; y++) screen.Put(left, top + y, side + new string(' ', width - 2) + side, Palette.Good);
        var (first, last) = ascii ? ("++", "++") : ("╔╗", "╚╝");
        screen.Put(left, top, first[0] + new string(edge, width - 2) + first[1], Palette.Good);
        screen.Put(left, top + 12, last[0] + new string(edge, width - 2) + last[1], Palette.Good);
        screen.Center(top + 1, T("perk.title"), Palette.Good, true);
        for (var i = 0; i < game.PerkChoices.Count; i++)
        {
            var perk = game.PerkChoices[i];
            var owned = game.Player.Has(perk);
            screen.Put(left + 4, top + 3 + i * 3, $"[{i + 1}]", Palette.Warning, true);
            screen.Put(left + 8, top + 3 + i * 3, T(Perks.TextKey(perk)) + (owned > 0 ? $" +{owned + 1}" : ""), Palette.Accent, true);
            screen.Put(left + 8, top + 4 + i * 3, T(Perks.TextKey(perk) + ".text"));
        }
    }

    private static int KindColor(CommitKind kind) => kind switch
    {
        CommitKind.Fix => Palette.Bad,
        CommitKind.Merge => Palette.Merge,
        CommitKind.Test => Palette.Good,
        CommitKind.Feature => Palette.Accent,
        _ => Palette.Text,
    };

    private static int ColorOf(Tone tone) => tone switch
    {
        Tone.Good => Palette.Good,
        Tone.Bad => Palette.Bad,
        Tone.Warning => Palette.Warning,
        Tone.Dim => Palette.Dim,
        _ => Palette.Text,
    };
}
