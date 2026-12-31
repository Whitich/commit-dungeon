using System.Text;
using CommitDungeon.Localization;
using CommitDungeon.World;

namespace CommitDungeon.UI;

/// <summary>The result as text: one row of squares per floor, like a contribution graph.</summary>
public static class Share
{
    public const string WebVersion = "https://whitich.github.io/commit-dungeon/";

    public static string Create(Game game, Language language, string link)
    {
        var text = new StringBuilder();
        text.Append("Commit Dungeon: ").AppendLine(game.History.Name);
        text.AppendLine(game.State == GameState.Won
            ? Text.Get(language, "share.won", game.Score, new LocalizedName(game.Hero.TextKey))
            : Text.Get(language, "share.dead", game.Score, new LocalizedName(game.Hero.TextKey), game.Killer!));
        foreach (var floor in game.Results())
        {
            foreach (var room in floor)
                text.Append(room switch
                {
                    RoomResult.Cleared => "🟩",
                    RoomResult.Seen => "🟨",
                    RoomResult.Boss => "🟪",
                    RoomResult.Death => "🟥",
                    _ => "⬛",
                });
            text.AppendLine();
        }
        return text.Append(link).ToString();
    }
}
