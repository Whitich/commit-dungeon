using System.Reflection;
using System.Text;
using CommitDungeon.History;
using CommitDungeon.Localization;
using CommitDungeon.UI;

namespace CommitDungeon;

public static class Program
{
    public static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        var store = new FileStore(FileStore.DefaultPath);
        var language = Session.ParseLanguage(store.Load("language")) ?? Language.English;
        string? path = null;
        bool demo = false, daily = false, watch = false, ascii = false, help = false;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--demo": demo = true; break;
                case "--daily": daily = true; break;
                case "--watch": watch = true; break;
                case "--ascii": ascii = true; break;
                case "--help" or "-h" or "-?": help = true; break;
                case "--version":
                    Console.WriteLine(Assembly.GetExecutingAssembly().GetName().Version?.ToString(3));
                    return 0;
                case "--lang" when i + 1 < args.Length && Session.ParseLanguage(args[i + 1]) is { } chosen:
                    language = chosen;
                    i++;
                    break;
                case var option when option.StartsWith('-') || path != null:
                    return Fail(language, "cli.unknown", option);
                default:
                    path = args[i];
                    break;
            }
        }

        if (help)
        {
            Console.WriteLine(Text.Get(language, "cli.help"));
            return 0;
        }
        if (Console.IsInputRedirected || Console.IsOutputRedirected) return Fail(language, "cli.terminal");

        RepoHistory history;
        try
        {
            if (daily) history = DailyHistory.Create(DateOnly.FromDateTime(DateTime.UtcNow));
            else if (demo) history = DemoHistory.Create();
            else
            {
                Console.WriteLine(Text.Get(language, "cli.reading"));
                history = LoadRepository(path);
            }
        }
        catch (GitException e)
        {
            return e.Error switch
            {
                GitError.GitMissing => Fail(language, "cli.gitMissing"),
                GitError.NotARepo => Fail(language, "cli.notARepo", e.Message),
                GitError.NoCommits => Fail(language, "cli.noCommits"),
                _ => Fail(language, "cli.failed", e.Message),
            };
        }

        var session = new Session(history, store, ascii, watch) { Language = language };
        using (var terminal = new Terminal()) terminal.Run(session);

        // Left behind in the normal terminal, ready to be copied.
        if (session.ShareText(Share.WebVersion) is { } result) Console.WriteLine(result);
        return 0;
    }

    /// <summary>
    /// Started by a double click, the current folder is usually no repository.
    /// Then the dungeon of the day is a nicer answer than an error in a window that closes at once.
    /// </summary>
    private static RepoHistory LoadRepository(string? path)
    {
        try
        {
            return GitReader.Load(path ?? Directory.GetCurrentDirectory());
        }
        catch (GitException) when (path == null)
        {
            return DailyHistory.Create(DateOnly.FromDateTime(DateTime.UtcNow));
        }
    }

    private static int Fail(Language language, string key, params object[] args)
    {
        Console.Error.WriteLine(Text.Get(language, key, args));
        return 1;
    }
}
