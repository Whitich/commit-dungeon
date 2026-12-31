namespace CommitDungeon.History;

/// <summary>An invented history, for playing without a repository.</summary>
public static class DemoHistory
{
    internal static readonly (string Subject, string Extension, int Lines, int Parents)[] Entries =
    [
        ("fix: the fix that fixed the previous fix", "ts", 4, 1),
        ("Merge branch 'final-v2-really-final'", "", 0, 2),
        ("feat: add dark mode to the dark mode toggle", "css", 210, 1),
        ("docs: remove the sentence saying docs are up to date", "md", 1, 1),
        ("chore: bump 1 dependency, change 9000 lines", "json", 9120, 1),
        ("test: make the flaky test flaky on purpose", "cs", 38, 1),
        ("wip", "ts", 640, 1),
        ("Revert \"wip\"", "ts", 640, 1),
        ("fix timezone bug (it was Tuesday somewhere)", "cs", 12, 1),
        ("refactor: rename Manager to ManagerManager", "cs", 512, 1),
        ("Merge branch 'hotfix/friday-1759'", "", 0, 2),
        ("add retry around the retry", "go", 77, 1),
        ("fix off-by-one, add off-by-two", "c", 2, 1),
        ("tests: comment out until after the demo", "cs", 95, 1),
        ("feat: AI-powered loading spinner", "js", 330, 1),
        ("sql: SELECT * FROM regrets", "sql", 58, 1),
        ("docs: explain the regex, apologise for the regex", "md", 24, 1),
        ("fix: production only bug, cannot reproduce", "cs", 1, 1),
        ("rewrite everything over the weekend", "rs", 14200, 1),
        ("Merge pull request #404 from nobody/not-found", "", 0, 2),
        ("add feature flag for the feature flags", "yml", 41, 1),
        ("move button 1px to the left", "css", 1, 1),
        ("move button 1px to the right", "css", 1, 1),
        ("fix: button", "css", 3, 1),
        ("add login page, it even logs in", "ts", 420, 1),
        ("test: assert true is still true", "py", 6, 1),
        ("docs: add README, promise more later", "md", 60, 1),
        ("temporary workaround (2019)", "py", 88, 1),
        ("feat: hello world, but scalable", "go", 180, 1),
        ("Initial commit", "cs", 1337, 0),
    ];

    internal static readonly string[] Authors = ["Ada", "Linus-ish", "Deniz", "Night Shift Bot", "The Intern"];

    public static RepoHistory Create()
    {
        var day = new DateOnly(2026, 6, 30);
        var commits = Entries.Select((e, i) => new CommitInfo(
            Hash(i), e.Parents, Authors[(i * 7 + 3) % Authors.Length],
            day.AddDays(-i * 11).ToString("yyyy-MM-dd"), e.Subject, e.Lines, e.Extension)).ToList();
        return new RepoHistory("demo-repo", commits[0].Hash, commits.Count, commits);
    }

    internal static string Hash(int i) => ((ulong)(i + 1) * 0x9E3779B97F4A7C15UL).ToString("x16") + "00000000";
}
