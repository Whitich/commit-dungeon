using System.Diagnostics;
using CommitDungeon.History;
using CommitDungeon.UI;
using Xunit;

namespace CommitDungeon.Tests;

public sealed class HistoryTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("commit-dungeon-").FullName;

    public void Dispose()
    {
        // git marks its object files read-only, which stops Windows from deleting them.
        foreach (var file in Directory.EnumerateFiles(_folder, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(_folder, true);
    }

    private void Git(params string[] args)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = _folder, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in (string[])["-c", "user.name=Ada", "-c", "user.email=ada@example.com", "-c", "commit.gpgsign=false", .. args])
            start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, error);
    }

    private void Commit(string file, string content, string message)
    {
        File.WriteAllText(Path.Combine(_folder, file), content);
        Git("add", "-A");
        Git("commit", "-m", message);
    }

    [Fact]
    public void Reads_a_real_repository()
    {
        Git("init", "-b", "main");
        Commit("a.cs", "1\n2\n3\n", "Initial commit");
        Git("checkout", "-b", "side");
        Commit("şık dosya.css", "x\n", "fix: \e[31mkırmızı\e[0m 🎉 buton");
        Git("checkout", "main");
        Commit("b.py", "x\ny\n", "feat: python");
        Git("merge", "--no-ff", "side", "-m", "Merge side");

        var repo = GitReader.Load(_folder);

        Assert.Equal(4, repo.TotalCommits);
        Assert.Equal(Path.GetFileName(_folder), repo.Name);
        Assert.Equal(CommitKind.Merge, repo.Commits[0].Kind);
        Assert.Equal(repo.Head, repo.Commits[0].Hash);
        Assert.Equal(("Initial commit", 3, "cs", 0), (repo.Commits[^1].Subject, repo.Commits[^1].Lines, repo.Commits[^1].Extension, repo.Commits[^1].Parents));
        var fix = Assert.Single(repo.Commits, c => c.Kind == CommitKind.Fix);
        Assert.Equal("css", fix.Extension);
        Assert.Equal("fix: [31mkırmızı [0m buton", fix.Subject);
    }

    [Fact]
    public void Explains_what_is_wrong()
    {
        Assert.Equal(GitError.NotARepo, Assert.Throws<GitException>(() => GitReader.Load(_folder)).Error);
        Assert.Equal(GitError.NotARepo, Assert.Throws<GitException>(() => GitReader.Load(_folder + "-missing")).Error);
        Git("init");
        Assert.Equal(GitError.NoCommits, Assert.Throws<GitException>(() => GitReader.Load(_folder)).Error);
    }

    [Theory]
    [InlineData("fix: login", 1, CommitKind.Fix)]
    [InlineData("Fixes #12", 1, CommitKind.Fix)]
    [InlineData("add prefix option", 1, CommitKind.Feature)]
    [InlineData("Giriş hatası düzeltildi", 1, CommitKind.Fix)]
    [InlineData("Merge branch 'fix'", 2, CommitKind.Merge)]
    [InlineData("Revert \"fix: login\"", 1, CommitKind.Revert)]
    [InlineData("update README", 1, CommitKind.Docs)]
    [InlineData("latest changes", 1, CommitKind.Change)]
    public void Classifies_commits(string subject, int parents, CommitKind expected) =>
        Assert.Equal(expected, CommitInfo.Classify(subject, parents));

    [Theory]
    [InlineData("a\u202Eb\u0007c\td", "ab c d")]
    [InlineData("  日本語  ", "日本語")]
    [InlineData("✨ sparkle", "sparkle")]
    public void Cleans_text(string dirty, string clean) => Assert.Equal(clean, Glyphs.Clean(dirty));

    [Fact]
    public void Truncates_by_cells()
    {
        Assert.Equal("日本...", Glyphs.Truncate("日本語テキスト", 8));
        Assert.Equal("short", Glyphs.Truncate("short", 5));
    }

    [Fact]
    public void The_first_commit_is_always_the_last_boss()
    {
        for (var count = 1; count < 200; count += 7)
        {
            var commits = GameTests.FakeRepo(count, count).Commits;
            var plan = FloorPlan.Create(commits);
            Assert.Same(commits[^1], plan[^1][^1]);
            Assert.All(plan, floor => Assert.InRange(floor.Count, 1, FloorPlan.RoomsPerFloor));
            Assert.InRange(plan.Count, 1, FloorPlan.MaxFloors);
        }
    }
}
