using CommitDungeon.History;
using CommitDungeon.Localization;
using CommitDungeon.World;

namespace CommitDungeon.UI;

public enum Key { None, Up, Right, Down, Left, Enter, Escape }

public readonly record struct KeyPress(char Char, Key Key = Key.None);

/// <summary>Small values that survive the game: the language and the best scores.</summary>
public interface IStore
{
    string? Load(string key);
    void Save(string key, string value);
}

/// <summary>
/// Everything between a key press and a finished <see cref="Screen"/>: pages, menus, auto-explore and
/// short animations. The terminal and the web page only pass keys in, wait, and draw the result.
/// </summary>
public sealed class Session
{
    private enum Page { Title, Heroes, Play, End }

    private readonly RepoHistory _history;
    private readonly IStore _store;
    private readonly View _view;
    private readonly bool _watching;
    private Page _page = Page.Title;
    private bool _help;
    private bool _confirmQuit;
    private bool _exploring;

    public Session(RepoHistory history, IStore store, bool ascii = false, bool watch = false)
    {
        _history = history;
        _store = store;
        _view = new View(Screen, ascii) { Language = ParseLanguage(store.Load("language")) ?? Language.English };
        if (!watch) return;
        _watching = true;
        Start(HeroClass.Backend);
    }

    public Screen Screen { get; } = new();
    public RepoHistory History => _history;
    public Game? Game { get; private set; }
    public bool Finished { get; private set; }
    public int Best { get; private set; }
    public bool IsNewBest { get; private set; }

    public Language Language
    {
        get => _view.Language;
        set => _view.Language = value;
    }

    /// <summary>What can be pressed right now, for buttons on a touch screen.</summary>
    public string Buttons
    {
        get
        {
            if (_help) return "enter";
            if (_confirmQuit) return "confirm";
            return _page switch
            {
                Page.Title => "title",
                Page.Heroes => "heroes",
                Page.End => "end",
                _ => Game!.State switch { GameState.Shrine => "two", GameState.Perk => "three", _ => "play" },
            };
        }
    }

    public static Language? ParseLanguage(string? code) => code?.Trim().ToLowerInvariant() switch
    {
        "en" => Language.English,
        "tr" => Language.Turkish,
        _ => null,
    };

    public void Draw()
    {
        if (_help) _view.Help();
        else if (_page == Page.Title) _view.Title(_history, FloorPlan.Create(_history.Commits).Count, LoadBest());
        else if (_page == Page.Heroes) _view.Heroes();
        else if (_page == Page.Play) _view.Play(Game!, _confirmQuit);
        else _view.End(Game!, Best, IsNewBest);
    }

    /// <summary>Milliseconds until <see cref="Tick"/> wants to be called, or 0 to wait for a key.</summary>
    public int Delay
    {
        get
        {
            if (_help || _confirmQuit || _page != Page.Play) return 0;
            if (Game!.IsOver) return 900;
            if (_watching) return Game.State == GameState.Playing ? 100 : 1500;
            if (_exploring) return 22;
            return Game.Effects.Count > 0 ? 160 : 0;
        }
    }

    public void Tick()
    {
        if (_page != Page.Play || Game is not { } game) return;
        if (game.IsOver) Finish(game);
        else if (_watching) game.Perform(Autopilot.Decide(game));
        else if (_exploring) ExploreStep(game);
        else game.Effects.Clear();
    }

    public void Press(KeyPress key)
    {
        if (_help)
        {
            _help = false;
            return;
        }
        var c = char.ToLowerInvariant(key.Char);
        if (c == 't')
        {
            ToggleLanguage();
            return;
        }
        if (c == '?' && !_confirmQuit)
        {
            _exploring = false;
            _help = true;
            return;
        }

        var quit = c == 'q' || key.Key == Key.Escape;
        switch (_page)
        {
            case Page.Title:
                if (quit) Finished = true;
                else if (key.Key == Key.Enter || c == ' ') _page = Page.Heroes;
                break;
            case Page.Heroes:
                if (quit) _page = Page.Title;
                else if (c is >= '1' and <= '4') Start((HeroClass)(c - '1'));
                break;
            case Page.Play:
                PressInGame(key, c, quit);
                break;
            case Page.End:
                if (quit) Finished = true;
                else if (c == 'r' || key.Key == Key.Enter) _page = Page.Heroes;
                break;
        }
    }

    /// <summary>A few lines to paste somewhere, or null before the end of a run.</summary>
    public string? ShareText(string link) =>
        _page == Page.End && Game is { } game ? Share.Create(game, Language, link) : null;

    private void PressInGame(KeyPress key, char c, bool quit)
    {
        var game = Game!;
        // After the last blow there is a short pause; keys from the heat of the fight are ignored.
        if (game.IsOver) return;
        if (_watching)
        {
            Finished = true;
            return;
        }
        if (_confirmQuit)
        {
            _confirmQuit = false;
            if (c is 'y' or 'e') Finished = true;
            return;
        }
        if (_exploring)
        {
            _exploring = false;
            return;
        }
        if (quit) _confirmQuit = true;
        else if (c == 'x' && game.State == GameState.Playing) StartExploring(game);
        else if (ToAction(key.Key, c, game.State) is { } action) game.Perform(action);
    }

    private void Start(HeroClass hero)
    {
        Game = new Game(_history, hero);
        _exploring = _confirmQuit = false;
        _page = Page.Play;
    }

    private void Finish(Game game)
    {
        var old = LoadBest();
        IsNewBest = !_watching && game.Score > old;
        Best = Math.Max(old, _watching ? 0 : game.Score);
        if (IsNewBest) _store.Save(BestKey, game.Score.ToString());
        _page = Page.End;
    }

    /// <summary>The first commit identifies a repository, wherever it is cloned. A new day is a new dungeon.</summary>
    private string BestKey => "best:" + _history.Commits[^1].ShortHash;

    private int LoadBest() => int.TryParse(_store.Load(BestKey), out var best) ? best : 0;

    private void StartExploring(Game game)
    {
        if (game.VisibleMonsters.Any()) game.Log.Add(new Message("log.explore.enemy", [], Tone.Dim));
        else
        {
            _exploring = true;
            ExploreStep(game);
        }
    }

    private void ExploreStep(Game game)
    {
        var messages = game.Log.Count;
        var health = game.Player.Hp;
        if (Autopilot.NextStep(game) is not { } step)
        {
            game.Log.Add(new Message("log.explored", [], Tone.Dim));
            _exploring = false;
            return;
        }
        game.Perform(GameAction.Move(step));
        _exploring = game.State == GameState.Playing && game.Log.Count == messages && game.Player.Hp == health
            && !game.VisibleMonsters.Any();
    }

    private void ToggleLanguage()
    {
        Language = Language == Language.English ? Language.Turkish : Language.English;
        _store.Save("language", Language == Language.Turkish ? "tr" : "en");
    }

    private static GameAction? ToAction(Key key, char c, GameState state)
    {
        if (state is GameState.Shrine or GameState.Perk)
            return c is >= '1' and <= '3' ? GameAction.Choose(c - '1') : null;

        return (key, c) switch
        {
            (Key.Up, _) or (_, 'w' or 'k') => GameAction.Move(new Point(0, -1)),
            (Key.Right, _) or (_, 'd' or 'l') => GameAction.Move(new Point(1, 0)),
            (Key.Down, _) or (_, 's' or 'j') => GameAction.Move(new Point(0, 1)),
            (Key.Left, _) or (_, 'a' or 'h') => GameAction.Move(new Point(-1, 0)),
            (Key.Enter, _) or (_, '>') => new GameAction(ActionKind.Descend),
            (_, ' ' or '.') => new GameAction(ActionKind.Wait),
            (_, 'f') => new GameAction(ActionKind.Skill),
            (_, '1') => GameAction.Use(ItemKind.Coffee),
            (_, '2') => GameAction.Use(ItemKind.Duck),
            (_, '3') => GameAction.Use(ItemKind.Blame),
            (_, '4') => GameAction.Use(ItemKind.Stash),
            _ => null,
        };
    }
}
