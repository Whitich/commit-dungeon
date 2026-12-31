using System.Text.RegularExpressions;

namespace CommitDungeon.History;

public enum CommitKind { Change, Feature, Fix, Merge, Revert, Test, Docs }

/// <summary>One commit, already cleaned up so that it is safe to print in a terminal.</summary>
/// <param name="Lines">Added plus deleted lines.</param>
/// <param name="Extension">Extension of the most changed file, lower case, without the dot.</param>
public sealed partial record CommitInfo(
    string Hash, int Parents, string Author, string Date, string Subject, int Lines, string Extension)
{
    public string ShortHash => Hash.Length > 7 ? Hash[..7] : Hash;

    public CommitKind Kind { get; } = Classify(Subject, Parents);

    public static CommitKind Classify(string subject, int parents)
    {
        if (parents > 1) return CommitKind.Merge;
        var s = subject.ToLowerInvariant();
        if (RevertPattern().IsMatch(s)) return CommitKind.Revert;
        if (FixPattern().IsMatch(s)) return CommitKind.Fix;
        if (TestPattern().IsMatch(s)) return CommitKind.Test;
        if (DocsPattern().IsMatch(s)) return CommitKind.Docs;
        if (FeaturePattern().IsMatch(s)) return CommitKind.Feature;
        return CommitKind.Change;
    }

    [GeneratedRegex(@"^(revert|geri al)")]
    private static partial Regex RevertPattern();

    [GeneratedRegex(@"\b(fix(e[sd]|ing)?|hotfix|bug(s|fix)?|patch|düzelt\w*|hata\w*)\b")]
    private static partial Regex FixPattern();

    [GeneratedRegex(@"\b(tests?|testing|specs?)\b")]
    private static partial Regex TestPattern();

    [GeneratedRegex(@"\b(docs?|documentation|readme|changelog|doküman\w*)\b")]
    private static partial Regex DocsPattern();

    [GeneratedRegex(@"\b(feat(ure)?|add(s|ed)?|implement(s|ed)?|introduce[sd]?|ekle\w*)\b")]
    private static partial Regex FeaturePattern();
}

/// <summary>What the game needs to know about a repository. Commits are newest first.</summary>
public sealed record RepoHistory(string Name, string Head, int TotalCommits, IReadOnlyList<CommitInfo> Commits)
{
    /// <summary>The same HEAD always gives the same dungeon.</summary>
    public ulong Seed
    {
        get
        {
            var hash = 14695981039346656037UL; // FNV-1a
            foreach (var c in Head) hash = (hash ^ c) * 1099511628211UL;
            return hash;
        }
    }
}
