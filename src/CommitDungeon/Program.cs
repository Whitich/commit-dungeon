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
        var language = Settings.LoadLanguage();
        string? path = null;
        bool demo = false, watch = false, ascii = false, help = false;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--demo": demo = true; break;
                case "--watch": watch = true; break;
                case "--ascii": ascii = true; break;
                case "--help" or "-h" or "-?": help = true; break;
                case "--version":
                    Console.WriteLine(Assembly.GetExecutingAssembly().GetName().Version?.ToString(3));
                    return 0;
                case "--lang" when i + 1 < args.Length && Settings.Parse(args[i + 1]) is { } chosen:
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
            if (!demo) Console.WriteLine(Text.Get(language, "cli.reading"));
            history = demo ? DemoHistory.Create() : GitReader.Load(path ?? Directory.GetCurrentDirectory());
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

        using var terminal = new Terminal();
        var app = new App(history, terminal, language, ascii, Settings.SaveLanguage);
        if (watch) app.Watch();
        else app.Run();
        return 0;
    }

    private static int Fail(Language language, string key, params object[] args)
    {
        Console.Error.WriteLine(Text.Get(language, key, args));
        return 1;
    }
}

/// <summary>Remembers the language. Everything here is optional: the game works without the file.</summary>
public static class Settings
{
    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify),
        "commit-dungeon", "language.txt");

    public static Language? Parse(string code) => code.Trim().ToLowerInvariant() switch
    {
        "en" => Language.English,
        "tr" => Language.Turkish,
        _ => null,
    };

    public static Language LoadLanguage()
    {
        try
        {
            return Parse(File.ReadAllText(FilePath)) ?? Language.English;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Language.English;
        }
    }

    public static void SaveLanguage(Language language)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, language == Language.Turkish ? "tr" : "en");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Not being able to remember the language is no reason to stop the game.
        }
    }
}
