using CommitDungeon.History;
using CommitDungeon.Localization;
using CommitDungeon.World;

namespace CommitDungeon.UI;

/// <summary>Moves between title, game and end screen, and turns keys into actions.</summary>
public sealed class App
{
    private readonly RepoHistory _history;
    private readonly Terminal _terminal;
    private readonly Screen _screen = new();
    private readonly View _view;
    private readonly Action<Language> _saveLanguage;

    public App(RepoHistory history, Terminal terminal, Language language, bool ascii, Action<Language> saveLanguage)
    {
        _history = history;
        _terminal = terminal;
        _view = new View(_screen, ascii) { Language = language };
        _saveLanguage = saveLanguage;
    }

    public void Run()
    {
        if (!ShowTitle()) return;
        while (Play(new Game(_history))) { }
    }

    /// <summary>The game plays itself, for demos and coffee breaks. Any key stops it.</summary>
    public void Watch()
    {
        var game = new Game(_history);
        while (!game.IsOver)
        {
            _terminal.Show(_screen, () => _view.Play(game, false), _view.Language);
            Thread.Sleep(game.State == GameState.Shrine ? 1200 : 90);
            if (Console.KeyAvailable)
            {
                if (!IsLanguageKey(Console.ReadKey(true))) return;
                ToggleLanguage();
                continue;
            }
            game.Perform(Autopilot.Decide(game));
        }
        Thread.Sleep(700);
        ShowEnd(game);
    }

    private ConsoleKeyInfo Ask(Action draw) => _terminal.ReadKey(_screen, draw, () => _view.Language);

    private bool ShowTitle()
    {
        var floors = FloorPlan.Create(_history.Commits).Count;
        while (true)
        {
            var key = Ask(() => _view.Title(_history, floors));
            if (IsQuit(key) || key.Key == ConsoleKey.Escape) return false;
            if (IsLanguageKey(key)) ToggleLanguage();
            else if (key.KeyChar == '?') Ask(_view.Help);
            else if (key.Key is ConsoleKey.Enter or ConsoleKey.Spacebar) return true;
        }
    }

    /// <returns>True to play again.</returns>
    private bool Play(Game game)
    {
        while (!game.IsOver)
        {
            var key = Ask(() => _view.Play(game, false));
            if (IsControlC(key)) return false;
            if (IsLanguageKey(key)) ToggleLanguage();
            else if (key.KeyChar == '?') Ask(_view.Help);
            else if (IsQuit(key) || key.Key == ConsoleKey.Escape)
            {
                if (ConfirmQuit(game)) return false;
            }
            else if (key.KeyChar is 'x' or 'X' && game.State == GameState.Playing) AutoExplore(game);
            else if (ToAction(key, game.State) is { } action) game.Perform(action);
        }

        // Let the last blow be seen, and swallow keys pressed in the heat of the fight.
        _terminal.Show(_screen, () => _view.Play(game, false), _view.Language);
        Thread.Sleep(700);
        while (Console.KeyAvailable) Console.ReadKey(true);
        return ShowEnd(game);
    }

    private bool ShowEnd(Game game)
    {
        while (true)
        {
            var key = Ask(() => _view.End(game));
            if (IsLanguageKey(key)) ToggleLanguage();
            else if (IsQuit(key) || key.Key == ConsoleKey.Escape) return false;
            else if (key.KeyChar is 'r' or 'R') return true;
        }
    }

    private bool ConfirmQuit(Game game)
    {
        var key = Ask(() => _view.Play(game, true));
        return IsControlC(key) || key.KeyChar is 'y' or 'Y' or 'e' or 'E';
    }

    private void AutoExplore(Game game)
    {
        var messages = game.Log.Count;
        var health = game.Player.Hp;
        if (game.VisibleMonsters.Any()) game.Log.Add(new Message("log.explore.enemy", [], Tone.Dim));
        while (!game.VisibleMonsters.Any())
        {
            if (Autopilot.NextStep(game) is not { } step)
            {
                game.Log.Add(new Message("log.explored", [], Tone.Dim));
                return;
            }
            game.Perform(GameAction.Move(step));
            if (game.State != GameState.Playing || game.Log.Count != messages || game.Player.Hp != health || Console.KeyAvailable) return;
            _terminal.Show(_screen, () => _view.Play(game, false), _view.Language);
            Thread.Sleep(12);
        }
    }

    private static GameAction? ToAction(ConsoleKeyInfo key, GameState state)
    {
        if (state == GameState.Shrine)
            return key.KeyChar switch
            {
                '1' => new GameAction(ActionKind.KeepOurs),
                '2' => new GameAction(ActionKind.TakeTheirs),
                _ => null,
            };

        switch (key.Key)
        {
            case ConsoleKey.UpArrow: return GameAction.Move(new Point(0, -1));
            case ConsoleKey.RightArrow: return GameAction.Move(new Point(1, 0));
            case ConsoleKey.DownArrow: return GameAction.Move(new Point(0, 1));
            case ConsoleKey.LeftArrow: return GameAction.Move(new Point(-1, 0));
            case ConsoleKey.Enter: return new GameAction(ActionKind.Descend);
        }
        return char.ToLowerInvariant(key.KeyChar) switch
        {
            'w' or 'k' => GameAction.Move(new Point(0, -1)),
            'd' or 'l' => GameAction.Move(new Point(1, 0)),
            's' or 'j' => GameAction.Move(new Point(0, 1)),
            'a' or 'h' => GameAction.Move(new Point(-1, 0)),
            ' ' or '.' => new GameAction(ActionKind.Wait),
            '>' => new GameAction(ActionKind.Descend),
            '1' => GameAction.Use(ItemKind.Coffee),
            '2' => GameAction.Use(ItemKind.Duck),
            '3' => GameAction.Use(ItemKind.Blame),
            '4' => GameAction.Use(ItemKind.Stash),
            _ => null,
        };
    }

    private void ToggleLanguage()
    {
        _view.Language = _view.Language == Language.English ? Language.Turkish : Language.English;
        _saveLanguage(_view.Language);
    }

    private static bool IsLanguageKey(ConsoleKeyInfo key) => key.KeyChar is 't' or 'T';

    private static bool IsQuit(ConsoleKeyInfo key) => key.KeyChar is 'q' or 'Q' || IsControlC(key);

    private static bool IsControlC(ConsoleKeyInfo key) =>
        key.KeyChar == '\u0003' || (key.Key == ConsoleKey.C && key.Modifiers.HasFlag(ConsoleModifiers.Control));
}
