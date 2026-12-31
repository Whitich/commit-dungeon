using System.Text;

namespace CommitDungeon.UI;

/// <summary>A fixed 80x24 grid of coloured characters.</summary>
public sealed class Screen
{
    public const int Width = 80;
    public const int Height = 24;

    private readonly record struct Cell(char Char, int Color, bool Bold);

    private const char Covered = '\0'; // second half of a wide character
    private readonly Cell[,] _cells = new Cell[Width, Height];

    public Screen() => Clear();

    public void Clear()
    {
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                _cells[x, y] = new Cell(' ', Palette.Text, false);
    }

    public void Put(int x, int y, string text, int color = Palette.Text, bool bold = false)
    {
        if (y is < 0 or >= Height) return;
        foreach (var c in text)
        {
            var width = Glyphs.Width(c);
            if (x < 0 || x + width > Width) return;
            _cells[x, y] = new Cell(c, color, bold);
            if (width == 2) _cells[x + 1, y] = new Cell(Covered, color, bold);
            x += width;
        }
    }

    public void Put(int x, int y, char c, int color, bool bold = false)
    {
        if (x is >= 0 and < Width && y is >= 0 and < Height) _cells[x, y] = new Cell(c, color, bold);
    }

    public void Center(int y, string text, int color = Palette.Text, bool bold = false) =>
        Put((Width - Glyphs.Width(text)) / 2, y, text, color, bold);

    public string Row(int y)
    {
        var row = new StringBuilder();
        for (var x = 0; x < Width; x++)
            if (_cells[x, y].Char != Covered) row.Append(_cells[x, y].Char);
        return row.ToString();
    }

    /// <summary>For the web page: all characters, then as many styles (colour, plus 256 when bold).</summary>
    public string Export()
    {
        var output = new char[2 * Width * Height];
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                var cell = _cells[x, y];
                output[y * Width + x] = cell.Char;
                output[Width * Height + y * Width + x] = (char)(cell.Color + (cell.Bold ? 256 : 0));
            }
        return new string(output);
    }

    /// <summary>The whole screen as one string of terminal codes.</summary>
    public string Render(int left, int top, bool useColor)
    {
        var output = new StringBuilder(8192);
        for (var y = 0; y < Height; y++)
        {
            output.Append($"\e[{top + y + 1};{left + 1}H");
            (int Color, bool Bold)? current = null;
            for (var x = 0; x < Width; x++)
            {
                var cell = _cells[x, y];
                if (cell.Char == Covered) continue;
                if (useColor && cell.Char != ' ' && current != (cell.Color, cell.Bold))
                {
                    output.Append($"\e[0;{(cell.Bold ? "1;" : "")}38;5;{cell.Color}m");
                    current = (cell.Color, cell.Bold);
                }
                output.Append(cell.Char);
            }
            if (useColor) output.Append("\e[0m");
        }
        return output.ToString();
    }
}

/// <summary>Colours from the 256 colour palette, picked to be readable on a dark background.</summary>
public static class Palette
{
    public const int Text = 252;
    public const int Dim = 244;
    public const int Dark = 239;
    public const int Wall = 246;
    public const int Good = 114;
    public const int Bad = 203;
    public const int Warning = 221;
    public const int Accent = 80;
    public const int Merge = 177;
    public const int Player = 231;
}
