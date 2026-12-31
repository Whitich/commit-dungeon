using System.Text.RegularExpressions;
using CommitDungeon.History;
using CommitDungeon.Localization;
using CommitDungeon.UI;
using CommitDungeon.World;
using Xunit;

namespace CommitDungeon.Tests;

public class TextTests
{
    public static TheoryData<Language> Languages => [.. Enum.GetValues<Language>()];

    [Fact]
    public void Every_text_exists_in_every_language_with_the_same_placeholders()
    {
        foreach (var (key, texts) in Text.Entries)
        {
            Assert.True(texts.Length == Enum.GetValues<Language>().Length, key);
            Assert.All(texts, t => Assert.False(string.IsNullOrWhiteSpace(t), key));
            Assert.True(texts.Select(Placeholders).Distinct().Count() == 1, key);
        }

        static string Placeholders(string text) =>
            string.Join(' ', Regex.Matches(text, @"\{\d+(:\w+)?\}").Select(m => m.Value).Distinct().Order());
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Fixed_texts_fit_on_the_screen(Language language)
    {
        foreach (var (key, texts) in Text.Entries)
        {
            var text = texts[(int)language];
            if (key.StartsWith("help.")) Assert.True(text.Length <= Screen.Width - 6, key);
            else if (!key.StartsWith("cli.")) Assert.True(text.Length <= Screen.Width - 2, key);
        }
        Assert.True(Text.Get(language, "ui.items", 99, 9, 9, 9).Length <= 46, "items");
        foreach (var hero in Hero.All)
        {
            var skill = Text.Get(language, "ui.skill.wait", new LocalizedName(hero.TextKey + ".skill"), 18);
            Assert.True(48 + skill.Length + Text.Get(language, "ui.keys").Length <= Screen.Width - 2, skill);
            Assert.True(Text.Get(language, hero.TextKey + ".skill").Length + 12 + Text.Get(language, hero.TextKey + ".skill.text").Length < Screen.Width, hero.TextKey);
        }
        foreach (var perk in Perks.All) Assert.True(Text.Get(language, Perks.TextKey(perk) + ".text").Length <= 46, perk.ToString());
        var stats = Text.Get(language, "ui.hp").Length + 2 + 16 + 7 + 4
            + Text.Get(language, "ui.stats", 20, 10, 12, 100, 122, 12_345).Length;
        Assert.True(stats <= Screen.Width, $"status line: {stats}");
    }

    /// <summary>Every message of many games must be printable, whatever the language.</summary>
    [Theory]
    [MemberData(nameof(Languages))]
    public void Whole_games_can_be_drawn(Language language)
    {
        var screen = new Screen();
        var view = new View(screen, ascii: false) { Language = language };
        view.Title(DemoHistory.Create(), 4, 1234);
        view.Heroes();
        view.Help();
        for (var seed = 0; seed < 12; seed++)
        {
            var game = new Game(GameTests.FakeRepo(60, seed), (HeroClass)(seed % 4));
            while (!game.IsOver)
            {
                game.Perform(Autopilot.Decide(game));
                view.Play(game, false);
            }
            foreach (var message in game.Log)
                Assert.True(Text.Get(language, message.Key, message.Args).Length <= Screen.Width - 2, message.Key);
            view.End(game, 100, false);
            Assert.Contains(Text.Get(language, "end.kills", game.Kills), screen.Row(16));
        }
    }
}
