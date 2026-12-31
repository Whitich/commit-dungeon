using System.Runtime.InteropServices;
using System.Text;
using CommitDungeon.Localization;
using CommitDungeon.UI;

namespace CommitDungeon;

/// <summary>Owns the real terminal while the game runs, and gives it back afterwards.</summary>
public sealed class Terminal : IDisposable
{
    private readonly bool _useColor = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"));
    private readonly Stream _output;
    private (int Width, int Height) _size;
    private bool _closed;

    public Terminal()
    {
        EnableWindowsAnsi();
        Console.TreatControlCAsInput = true;
        _output = Console.OpenStandardOutput();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Dispose();
        Write("\e[?1049h\e[?25l\e[2J");
    }

    public void Run(Session session)
    {
        while (!session.Finished)
        {
            Show(session);
            if (WaitForKey(session.Delay))
            {
                var key = Console.ReadKey(true);
                if (key.KeyChar == '\u0003' || (key.Key == ConsoleKey.C && key.Modifiers.HasFlag(ConsoleModifiers.Control))) return;
                session.Press(new KeyPress(key.KeyChar, Translate(key.Key)));
            }
            else if (session.Delay > 0) session.Tick();
        }
    }

    /// <returns>False when the time is up, or when the window changed and needs a new drawing.</returns>
    private bool WaitForKey(int milliseconds)
    {
        var end = Environment.TickCount64 + milliseconds;
        while (!Console.KeyAvailable)
        {
            if (milliseconds > 0 && Environment.TickCount64 >= end) return false;
            if (milliseconds == 0 && Size() != _size) return false;
            Thread.Sleep(8);
        }
        return true;
    }

    private void Show(Session session)
    {
        var size = Size();
        var output = new StringBuilder();
        if (size != _size) output.Append("\e[2J");
        _size = size;

        if (size.Width < Screen.Width || size.Height < Screen.Height)
        {
            output.Append("\e[2J\e[H").Append(Text.Get(session.Language, "ui.small", Screen.Width, Screen.Height));
        }
        else
        {
            session.Draw();
            output.Append(session.Screen.Render((size.Width - Screen.Width) / 2, (size.Height - Screen.Height) / 2, _useColor));
        }
        Write(output.ToString());
    }

    public void Dispose()
    {
        if (_closed) return;
        _closed = true;
        Write("\e[0m\e[?25h\e[?1049l");
    }

    private static Key Translate(ConsoleKey key) => key switch
    {
        ConsoleKey.UpArrow => Key.Up,
        ConsoleKey.RightArrow => Key.Right,
        ConsoleKey.DownArrow => Key.Down,
        ConsoleKey.LeftArrow => Key.Left,
        ConsoleKey.Enter => Key.Enter,
        ConsoleKey.Escape => Key.Escape,
        _ => Key.None,
    };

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
