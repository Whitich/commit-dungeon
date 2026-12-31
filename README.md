# Commit Dungeon

**A terminal roguelike that turns any git history into a dungeon.** Every commit is a room. Every big diff is a boss.

[Türkçe README](README.tr.md)

![Gameplay](docs/gameplay.gif)

Start at your latest commit, dig down through the years, and defeat the final boss: the **Initial Commit**.
When you die, `git blame` tells you whose commit killed you.

## Your history is the level

The dungeon is not just seeded by your repository, it is made of it:

| In your history | In the dungeon |
| --- | --- |
| Any commit | A room, with its message and author shown when you walk in |
| The biggest diff of a floor | A boss that guards the stairs |
| `fix:` commits | Hidden traps |
| Merge commits | A junction with a shrine: keep *ours* or take *theirs* |
| Test commits | A chance of armour |
| Docs commits | Outdated Docs, and a rubber duck |
| Reverts | A `git stash` to escape with |
| The file type that changed most | The monster: Null References in C# and Java, Callback Imps in JavaScript, Segfault Hounds in C, Rust and Go... |
| Lines changed | How many monsters there are, and your score |

The same `HEAD` always gives the same dungeon, so you can race a teammate on the same repo. Push a commit and it changes.
Big repositories are sampled down to at most 7 floors of 8 rooms.

## Play

You need git and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/Whitich/commit-dungeon
cd commit-dungeon
dotnet run --project src/CommitDungeon -- --demo           # an invented history
dotnet run --project src/CommitDungeon -- /path/to/a/repo  # a real one
```

To have it as a command everywhere:

```bash
dotnet pack src/CommitDungeon -o dist
dotnet tool install --global commit-dungeon --add-source dist
cd any/git/repo
commit-dungeon
```

| Option | |
| --- | --- |
| `--demo` | Play an invented history, no repository needed |
| `--watch` | Let the game play itself |
| `--lang en\|tr` | Language, also switched with `T` in the game and remembered |
| `--ascii` | Plain ASCII walls, for old terminals |

The game needs a window of at least 80x24. It only reads your repository and never changes it. Nothing leaves your computer.

## Keys

| Key | |
| --- | --- |
| Arrows, `WASD` or `HJKL` | Move. Walk into a monster to attack |
| `X` | Explore automatically until something happens |
| `Space` | Wait a turn and look for traps |
| `Enter` or `>` | Go down the stairs |
| `1` `2` `3` `4` | Coffee, rubber duck, git blame, git stash |
| `T` | Türkçe / English |
| `?` | Help |
| `Q` | Quit |

Tip: when a boss turns into a yellow `!`, step away.

## Contributing

Ideas that make good first pull requests:

- **A new monster:** add it to `MonsterType` in [Entities.cs](src/CommitDungeon/World/Entities.cs) and give it a file type.
- **A new language:** all texts are in [Text.cs](src/CommitDungeon/Localization/Text.cs). A test tells you if you missed one.
- **A new room:** commits are classified in [CommitInfo.cs](src/CommitDungeon/History/CommitInfo.cs) and furnished in [Floor.cs](src/CommitDungeon/World/Floor.cs).

Run `dotnet test` before you send it. The tests include a bot that plays hundreds of games to check that
the game stays winnable, but not too easy.

## License

[MIT](LICENSE)
