using System.Globalization;
using CommitDungeon.UI;

namespace CommitDungeon.History;

/// <summary>
/// The text format the game reads commits from. Git writes it in the terminal version,
/// and the web page writes the same thing from the GitHub API.
/// </summary>
public static class CommitLog
{
    /// <summary>For git log: record separator, then fields with unit separators. Numstat lines follow.</summary>
    public const string GitFormat = "%x1e%H%x1f%P%x1f%an%x1f%ad%x1f%s";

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

    /// <summary>Evenly spaced picks that always keep the newest and the oldest entry.</summary>
    public static IReadOnlyList<T> Sample<T>(IReadOnlyList<T> all, int max)
    {
        if (all.Count <= max) return all;
        var result = new T[max];
        for (var i = 0; i < max; i++)
            result[i] = all[(int)((long)i * (all.Count - 1) / (max - 1))];
        return result;
    }
}
