using CommitDungeon.History;
using CommitDungeon.Localization;
using CommitDungeon.UI;
using CommitDungeon.World;
using Xunit;

namespace CommitDungeon.Tests;

public class SessionTests
{
    private sealed class MemoryStore : Dictionary<string, string>, IStore
    {
        public string? Load(string key) => this.GetValueOrDefault(key);
        public void Save(string key, string value) => this[key] = value;
    }

    private static string Draw(Session session)
    {
        session.Draw();
        return string.Join('\n', Enumerable.Range(0, Screen.Height).Select(session.Screen.Row));
    }

    [Fact]
    public void Starts_in_English_and_switches_to_Turkish_anywhere()
    {
        var store = new MemoryStore();
        var session = new Session(DemoHistory.Create(), store);
        Assert.Contains("Every commit is a room", Draw(session));
        session.Press(new KeyPress('t'));
        Assert.Contains("Her commit bir oda", Draw(session));

        Assert.Equal(Language.Turkish, new Session(DemoHistory.Create(), store).Language);

        session.Press(new KeyPress('\r', Key.Enter));
        Assert.Contains("NÖBETÇİ", Draw(session));
        session.Press(new KeyPress('T'));
        Assert.Contains("ON CALL", Draw(session));
        session.Press(new KeyPress('4'));
        Assert.Equal(HeroClass.Intern, session.Game!.Hero.Class);
        Assert.Contains("Ask online", Draw(session));
    }

    [Fact]
    public void Remembers_the_best_score_and_shares_the_result()
    {
        var store = new MemoryStore();
        var session = new Session(DemoHistory.Create(), store);
        session.Press(new KeyPress('\r', Key.Enter));
        session.Press(new KeyPress('1'));
        Assert.Null(session.ShareText("link"));
        while (!session.Game!.IsOver) session.Game.Perform(Autopilot.Decide(session.Game));
        Assert.True(session.Delay > 0);
        session.Tick();

        Assert.True(session.IsNewBest);
        Assert.Contains(store, v => v.Key.StartsWith("best:") && v.Value == session.Game.Score.ToString());
        var share = session.ShareText("https://example.com")!;
        Assert.Contains("🟩", share);
        Assert.EndsWith("https://example.com", share);

        session.Press(new KeyPress('r'));
        session.Press(new KeyPress('2'));
        Assert.False(session.Game.IsOver);
    }

    /// <summary>Random keys must never crash the game or lead to a page without a way out.</summary>
    [Fact]
    public void Survives_a_cat_on_the_keyboard()
    {
        var random = new Random(7);
        const string keys = "wasdwasdxxxxxff1234 >t?\r";
        for (var run = 0; run < 25; run++)
        {
            var session = new Session(GameTests.FakeRepo(40, run), new MemoryStore());
            for (var i = 0; i < 2500; i++)
            {
                var c = keys[random.Next(keys.Length)];
                session.Press(new KeyPress(c, c == '\r' ? Key.Enter : Key.None));
                for (var t = 0; t < 400 && session.Delay > 0; t++) session.Tick();
                Assert.Equal(0, session.Delay);
                if (i % 20 == 0) session.Draw();
            }
            Assert.False(session.Finished);
        }
    }
}
