using CommitDungeon.World;

namespace CommitDungeon.History;

/// <summary>One invented repository per day, the same for everybody in the world.</summary>
public static class DailyHistory
{
    private const int Rooms = 40;

    private static readonly (string Subject, string Extension, int Lines, int Parents)[] Extra =
    [
        ("fix: works on my machine, shipping my machine", "sh", 45, 1),
        ("fix: remove console.log('here')", "js", 1, 1),
        ("fix: remove console.log('here 2')", "js", 1, 1),
        ("feat: blockchain (removed in next commit)", "go", 2300, 1),
        ("Revert \"feat: blockchain\"", "go", 2300, 1),
        ("asdf", "ts", 310, 1),
        ("final commit", "cs", 150, 1),
        ("final commit 2", "cs", 90, 1),
        ("please work", "yml", 2, 1),
        ("please work please", "yml", 2, 1),
        ("Merge branch 'main' into main", "", 0, 2),
        ("Merge branch 'do-not-merge'", "", 0, 2),
        ("test: skip the test that finds bugs", "py", 3, 1),
        ("test: 100% coverage of the easy half", "cs", 480, 1),
        ("docs: TODO write docs", "md", 1, 1),
        ("docs: delete outdated docs, all of them", "md", 3100, 1),
        ("reformat the whole codebase, sorry", "ts", 18800, 1),
        ("commit node_modules", "js", 41000, 1),
        ("remove node_modules", "js", 41000, 1),
        ("add password to .env (oops)", "json", 1, 1),
        ("migrate database on a friday", "sql", 260, 1),
        ("feat: microservices for the todo list", "yml", 1900, 1),
        ("add index, everything is fast now", "sql", 1, 1),
        ("center the div", "css", 74, 1),
        ("fix: uncenter the div", "css", 12, 1),
        ("rewrite it in Rust", "rs", 7400, 1),
        ("add unsafe block around the safe part", "rs", 31, 1),
        ("upgrade framework, touch nothing else", "csproj", 5200, 1),
        ("feat: add settings page with one setting", "html", 140, 1),
        ("AI wrote this, I only pressed tab", "py", 990, 1),
    ];

    public static RepoHistory Create(DateOnly day)
    {
        var rng = new Rng((ulong)day.DayNumber * 0x9E3779B97F4A7C15UL);
        var pool = DemoHistory.Entries[..^1].Concat(Extra).ToList();
        var first = DemoHistory.Entries[^1];
        var commits = new List<CommitInfo>();
        for (var i = 0; i < Rooms; i++)
        {
            var entry = first;
            if (i < Rooms - 1)
            {
                entry = rng.Pick(pool);
                pool.Remove(entry);
            }
            commits.Add(new CommitInfo(DemoHistory.Hash((day.DayNumber * Rooms) + i), entry.Parents, rng.Pick(DemoHistory.Authors),
                day.AddDays(-i * 9).ToString("yyyy-MM-dd"), entry.Subject, entry.Lines, entry.Extension));
        }
        return new RepoHistory("daily-" + day.ToString("yyyy-MM-dd"), commits[0].Hash, commits.Count, commits);
    }
}
