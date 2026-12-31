using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using CommitDungeon.History;
using CommitDungeon.UI;

namespace CommitDungeon;

public enum GitError { GitMissing, NotARepo, NoCommits, Failed }

public sealed class GitException(GitError error, string detail = "") : Exception(detail)
{
    public GitError Error { get; } = error;
}

/// <summary>Reads a repository by calling git. Never writes to it.</summary>
public static class GitReader
{
    public static RepoHistory Load(string path)
    {
        var git = FindGit() ?? throw new GitException(GitError.GitMissing);
        if (!Directory.Exists(path)) throw new GitException(GitError.NotARepo, path);

        var (rootExit, gitDir, rootError) = Run(git, path, null, "rev-parse", "--absolute-git-dir");
        if (rootExit != 0) throw new GitException(GitError.NotARepo, FirstLine(rootError));

        var (listExit, list, _) = Run(git, path, null, "rev-list", "HEAD");
        var hashes = list.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (listExit != 0 || hashes.Length == 0) throw new GitException(GitError.NoCommits);

        var picked = CommitLog.Sample(hashes, FloorPlan.MaxCandidates);
        string[] logArgs =
        [
            "log", "--no-walk=unsorted", "--stdin", "--no-show-signature", "--no-ext-diff", "--no-textconv",
            "--no-renames", "--no-color", "--date=short", "--format=" + CommitLog.GitFormat,
        ];
        var input = string.Join('\n', picked) + "\n";
        var (exit, log, error) = Run(git, path, input, [.. logArgs, "--numstat"]);
        // Partial clones do not have every file. Playing without line counts beats downloading them.
        if (exit != 0) (exit, log, error) = Run(git, path, input, logArgs);
        if (exit != 0) throw new GitException(GitError.Failed, FirstLine(error));

        var commits = CommitLog.Parse(log);
        if (commits.Count == 0) throw new GitException(GitError.NoCommits);
        return new RepoHistory(RepoName(gitDir.Trim(), path), hashes[0], hashes.Length, commits);
    }

    private static string RepoName(string gitDir, string path)
    {
        var trimmed = gitDir.Replace('\\', '/').TrimEnd('/');
        var name = trimmed.EndsWith("/.git", StringComparison.Ordinal)
            ? Path.GetFileName(trimmed[..^5])
            : Path.GetFileName(Path.GetFullPath(path).TrimEnd('/', '\\'));
        name = Glyphs.Clean(name);
        return name.Length == 0 ? "repo" : name;
    }

    /// <summary>
    /// Looks git up in PATH by hand. Windows would otherwise try the current folder first,
    /// and that folder can be somebody else's repository with its own git.exe in it.
    /// </summary>
    private static string? FindGit()
    {
        var file = OperatingSystem.IsWindows() ? "git.exe" : "git";
        foreach (var entry in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            var folder = entry.Trim().Trim('"');
            if (folder.Length == 0 || !Path.IsPathFullyQualified(folder)) continue;
            var candidate = Path.Combine(folder, file);
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    private static (int Exit, string Output, string Error) Run(string git, string path, string? input, params string[] args)
    {
        var utf8 = new UTF8Encoding(false);
        var start = new ProcessStartInfo(git)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = utf8,
            StandardOutputEncoding = utf8,
            StandardErrorEncoding = utf8,
        };
        start.Environment["GIT_OPTIONAL_LOCKS"] = "0";
        start.Environment["GIT_NO_LAZY_FETCH"] = "1";
        foreach (var arg in (string[])["--no-pager", "-c", "core.quotepath=off", "-c", "i18n.logOutputEncoding=UTF-8", "-C", path, .. args])
            start.ArgumentList.Add(arg);

        try
        {
            using var process = Process.Start(start) ?? throw new GitException(GitError.GitMissing);
            var error = process.StandardError.ReadToEndAsync();
            var output = process.StandardOutput.ReadToEndAsync();
            if (input != null) process.StandardInput.Write(input);
            process.StandardInput.Close();
            process.WaitForExit();
            return (process.ExitCode, output.Result, error.Result);
        }
        catch (Win32Exception e)
        {
            throw new GitException(GitError.GitMissing, e.Message);
        }
    }

    private static string FirstLine(string text) => Glyphs.Clean(text.Split('\n')[0]);
}
