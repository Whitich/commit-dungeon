using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using CommitDungeon.UI;

namespace CommitDungeon.History;

public enum GitError { GitMissing, NotARepo, NoCommits, Failed }

public sealed class GitException(GitError error, string detail = "") : Exception(detail)
{
    public GitError Error { get; } = error;
}

/// <summary>Reads a repository by calling git. Never writes to it.</summary>
public static class GitReader
{
    /// <summary>Big repositories are sampled, so that starting a game stays quick.</summary>
    public const int MaxCandidates = FloorPlan.MaxRooms * 3;

    public static RepoHistory Load(string path)
    {
        var git = FindGit() ?? throw new GitException(GitError.GitMissing);
        if (!Directory.Exists(path)) throw new GitException(GitError.NotARepo, path);

        var (rootExit, gitDir, rootError) = Run(git, path, null, "rev-parse", "--absolute-git-dir");
        if (rootExit != 0) throw new GitException(GitError.NotARepo, FirstLine(rootError));

        var (listExit, list, _) = Run(git, path, null, "rev-list", "HEAD");
        var hashes = list.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (listExit != 0 || hashes.Length == 0) throw new GitException(GitError.NoCommits);

        var picked = Sample(hashes, MaxCandidates);
        string[] logArgs =
        [
            "log", "--no-walk=unsorted", "--stdin", "--no-show-signature", "--no-ext-diff", "--no-textconv",
            "--no-renames", "--no-color", "--date=short", "--format=%x1e%H%x1f%P%x1f%an%x1f%ad%x1f%s",
        ];
        var input = string.Join('\n', picked) + "\n";
        var (exit, log, error) = Run(git, path, input, [.. logArgs, "--numstat"]);
        // Partial clones do not have every file. Playing without line counts beats downloading them.
        if (exit != 0) (exit, log, error) = Run(git, path, input, logArgs);
        if (exit != 0) throw new GitException(GitError.Failed, FirstLine(error));

        var commits = Parse(log);
        if (commits.Count == 0) throw new GitException(GitError.NoCommits);
        return new RepoHistory(RepoName(gitDir.Trim(), path), hashes[0], hashes.Length, commits);
    }

    /// <summary>Evenly spaced picks that always keep the newest and the oldest entry.</summary>
    public static IReadOnlyList<T> Sample<T>(IReadOnlyList<T> all, int max)
    {
        if (all.Count <= max) return all;
        var result = new T[max];
        for (var i = 0; i < max; i++)
            result[i] = all[(int)((long)i * (all.Count - 1) / (max - 1))];
        return result;
    }

    public static List<CommitInfo> Parse(string log)
    {
        var commits = new List<CommitInfo>();
        foreach (var record in log.Split('\x1e', StringSplitOptions.RemoveEmptyEntries))
        {
            var lines = record.Split('\n');
            var fields = lines[0].Split('\x1f');
            if (fields.Length < 5) continue;

            long total = 0;
            var biggest = -1;
            var extension = "";
            foreach (var line in lines.Skip(1))
            {
                var parts = line.TrimEnd('\r').Split('\t', 3);
                if (parts.Length < 3) continue;
                // Binary files show "-" instead of a number.
                int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var added);
                int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var deleted);
                total += (long)added + deleted;
                if (added + deleted <= biggest) continue;
                biggest = added + deleted;
                var file = parts[2].Trim('"');
                var dot = file.LastIndexOf('.');
                extension = dot > file.LastIndexOf('/') ? file[(dot + 1)..].ToLowerInvariant() : "";
            }

            var parents = fields[1].Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
            commits.Add(new CommitInfo(fields[0].Trim(), parents, Glyphs.Clean(fields[2]), Glyphs.Clean(fields[3]),
                Glyphs.Clean(string.Join(' ', fields.Skip(4))), (int)Math.Min(total, int.MaxValue), extension));
        }
        return commits;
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
