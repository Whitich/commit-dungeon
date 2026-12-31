using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using CommitDungeon.History;
using CommitDungeon.UI;

[assembly: SupportedOSPlatform("browser")]

namespace CommitDungeon.Web;

/// <summary>The bridge between main.js and the game.</summary>
public static partial class Program
{
    private static Session _session = null!;

    public static void Main() => LoadDaily();

    [JSExport]
    internal static void LoadDaily() => Open(DailyHistory.Create(DateOnly.FromDateTime(DateTime.UtcNow)));

    [JSExport]
    internal static void LoadDemo() => Open(DemoHistory.Create());

    /// <param name="log">Commits in the format of <see cref="CommitLog"/>, newest first.</param>
    [JSExport]
    internal static bool LoadLog(string name, int total, string log)
    {
        var commits = CommitLog.Parse(log);
        if (commits.Count == 0) return false;
        Open(new RepoHistory(Glyphs.Clean(name), commits[0].Hash, total, CommitLog.Sample(commits, FloorPlan.MaxCandidates)));
        return true;
    }

    [JSExport]
    internal static void Press(string character, int key)
    {
        _session.Press(new KeyPress(character.Length > 0 ? character[0] : '\0', (Key)key));
        // There is no window to close here: quitting leads back to the title.
        if (_session.Finished) Open(_session.History);
    }

    [JSExport]
    internal static void Tick() => _session.Tick();

    [JSExport]
    internal static int Delay() => _session.Delay;

    [JSExport]
    internal static string Buttons() => _session.Buttons;

    [JSExport]
    internal static string Language() => _session.Language == Localization.Language.Turkish ? "tr" : "en";

    [JSExport]
    internal static string Draw()
    {
        _session.Draw();
        return _session.Screen.Export();
    }

    /// <summary>One digit per thing that just happened, see EffectKind.</summary>
    [JSExport]
    internal static string Sounds() =>
        _session.Game is { } game ? string.Concat(game.Effects.Select(e => (int)e.Kind).Distinct()) : "";

    [JSExport]
    internal static string ShareText(string link) => _session.ShareText(link) ?? "";

    private static void Open(RepoHistory history) => _session = new Session(history, new BrowserStore());

    private sealed class BrowserStore : IStore
    {
        public string? Load(string key) => StoreGet(key);
        public void Save(string key, string value) => StoreSet(key, value);
    }

    [JSImport("globalThis.gameStore.get")]
    private static partial string? StoreGet(string key);

    [JSImport("globalThis.gameStore.set")]
    private static partial void StoreSet(string key, string value);
}
