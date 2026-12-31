using System.Globalization;
using System.Text;

namespace CommitDungeon.UI;

public static class Glyphs
{
    /// <summary>
    /// Makes text from a repository safe to print: no control characters (a commit message could
    /// otherwise send escape codes to the terminal), no emoji or combining marks that break the layout.
    /// </summary>
    public static string Clean(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.IsWhiteSpace(rune) || Rune.IsControl(rune))
            {
                if (result.Length > 0 && result[^1] != ' ') result.Append(' ');
                continue;
            }
            if (rune.Value > 0xFFFF || rune.Value is >= 0x2300 and <= 0x23FF or >= 0x2600 and <= 0x27BF or >= 0x2B00 and <= 0x2BFF or 0xFFFD) continue;
            if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.Format or UnicodeCategory.PrivateUse
                or UnicodeCategory.OtherNotAssigned or UnicodeCategory.EnclosingMark or UnicodeCategory.NonSpacingMark
                or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator) continue;
            result.Append(rune.ToString());
        }
        return result.ToString().Trim();
    }

    /// <summary>Chinese, Japanese and Korean characters take two cells in a terminal.</summary>
    public static int Width(char c) =>
        c is >= '\u1100' and <= '\u115F' or >= '\u2E80' and <= '\uA4CF' or >= '\uAC00' and <= '\uD7A3'
            or >= '\uF900' and <= '\uFAFF' or >= '\uFE30' and <= '\uFE6F' or >= '\uFF00' and <= '\uFF60'
            or >= '\uFFE0' and <= '\uFFE6' ? 2 : 1;

    public static int Width(string text) => text.Sum(Width);

    public static string Truncate(string text, int width)
    {
        if (Width(text) <= width) return text;
        var used = 0;
        var length = 0;
        while (used + Width(text[length]) <= width - 3) used += Width(text[length++]);
        return text[..length].TrimEnd() + "...";
    }
}
