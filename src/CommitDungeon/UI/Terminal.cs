using System.Runtime.InteropServices;
using System.Text;
using CommitDungeon.Localization;

namespace CommitDungeon.UI;

/// <summary>Owns the real terminal while the game runs, and gives it back afterwards.</summary>
public sealed class Terminal : IDisposable
{
    private readonly bool _useColor = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"));
    private readonly Stream _output;
    private (int Width, int Height) _size;
    private bool _closed;

    public Terminal()
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        EnableWindowsAnsi();
        Console.TreatControlCAsInput = true;
        _output = Console.OpenStandardOutput();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Dispose();
        Write("\e[?1049h\e[?25l\e[2J");
    }

    /// <summary>Draws and then waits for a key. Redraws when the window changes size.</summary>
    public ConsoleKeyInfo ReadKey(Screen screen, Action draw, Func<Language> language)
    {
        Show(screen, draw, language());
        while (!Console.KeyAvailable)
        {
            Thread.Sleep(15);
            if (Size() != _size) Show(screen, draw, language());
        }
        return Console.ReadKey(true);
    }

    public void Show(Screen screen, Action draw, Language language)
    {
        var size = Size();
        var output = new StringBuilder();
        if (size != _size) output.Append("\e[2J");
        _size = size;

        if (size.Width < Screen.Width || size.Height < Screen.Height)
        {
            output.Append("\e[2J\e[H").Append(Text.Get(language, "ui.small", Screen.Width, Screen.Height));
        }
        else
        {
            draw();
            output.Append(screen.Render((size.Width - Screen.Width) / 2, (size.Height - Screen.Height) / 2, _useColor));
        }
        Write(output.ToString());
    }

    public void Dispose()
    {
        if (_closed) return;
        _closed = true;
        Write("\e[0m\e[?25h\e[?1049l");
    }

    private void Write(string text)
    {
        _output.Write(Encoding.UTF8.GetBytes(text));
        _output.Flush();
    }

    private static (int Width, int Height) Size() => (Console.WindowWidth, Console.WindowHeight);

    /// <summary>The old Windows console only understands colour codes after being asked to.</summary>
    private static void EnableWindowsAnsi()
    {
        if (!OperatingSystem.IsWindows()) return;
        const int standardOutput = -11;
        const uint virtualTerminal = 0x0004;
        var handle = GetStdHandle(standardOutput);
        if (GetConsoleMode(handle, out var mode)) SetConsoleMode(handle, mode | virtualTerminal);
    }

    [DllImport("kernel32.dll")]
    private static extern nint GetStdHandle(int handle);

    [DllImport("kernel32.dll")]
    private static extern bool GetConsoleMode(nint handle, out uint mode);

    [DllImport("kernel32.dll")]
    private static extern bool SetConsoleMode(nint handle, uint mode);
}
