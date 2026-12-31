# Commit Dungeon

**A terminal roguelike that turns any git history into a dungeon.** Every commit is a room. Every big diff is a boss.

[Türkçe README](README.tr.md)

![Gameplay](docs/gameplay.gif)

Start at your latest commit, dig down through the years, and defeat the final boss: the **Initial Commit**.
When you die, `git blame` tells you whose commit killed you.

## How to play your own project

**1. In the browser.** Open **[whitich.github.io/commit-dungeon](https://whitich.github.io/commit-dungeon/)**, type `owner/repo`
and press Open. Nothing to install. Works for every public GitHub repository, and there is a new dungeon of the day for everyone.

**2. On your computer, private projects too.** Download the game from the [releases page](https://github.com/Whitich/commit-dungeon/releases) and unpack it.

- Windows: drag your project folder onto `commit-dungeon.exe`.
- Any system: run it in a terminal with the path of your project, `./commit-dungeon path/to/project`.

You add nothing to your project. The game only reads its git history, and nothing leaves your computer.

The programs are not signed. Windows may say so on the first start: choose *More info*, then *Run anyway*.
On macOS, run `xattr -d com.apple.quarantine commit-dungeon` once.

**3. Let others play your project.** Put this button in your README, with your own `OWNER/REPO`:

```markdown
[![Play this repo](https://img.shields.io/badge/play-this%20repo%20as%20a%20dungeon-5fd7d7)](https://whitich.github.io/commit-dungeon/?repo=OWNER/REPO)
```

It looks like this, and opens the dungeon of this very repository:

[![Play this repo](https://img.shields.io/badge/play-this%20repo%20as%20a%20dungeon-5fd7d7)](https://whitich.github.io/commit-dungeon/?repo=Whitich/commit-dungeon)

## Four heroes, twelve perks, no two runs alike

| Hero | Skill (`F`) |
| --- | --- |
| **Backend Developer** - sturdy | **Force push**: hits everyone around you and throws them into walls |
| **Frontend Developer** - hits hard, breaks easily | **!important**: your next hit does triple damage |
| **SRE** - sees every trap | **Rollback**: gives back the health you just lost |
| **Intern** - weak, learns fast | **Ask online**: something random happens, and it usually helps |

Every level lets you choose one of three perks, from *Garbage collector* to *Retry logic*.
Watch out for elites, drawn as capital letters: *Legacy* monsters have twice the health, *Async* ones act twice,
and *Deprecated* ones break everything around them when they are removed. Use that.

At the end you get your run as a contribution graph, ready to paste anywhere.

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

## More about the terminal version

The terminal version works offline, on private repositories too, and reads the real diff sizes and file types.
The browser version has to estimate those two, because GitHub limits how much a page may ask for.

Playing your own project needs git. To build the game yourself you need git and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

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
| `--daily` | Play the dungeon of the day, the same for everyone |
| `--watch` | Let the game play itself |
| `--lang en\|tr` | Language, also switched with `T` in the game and remembered |
| `--ascii` | Plain ASCII walls, for old terminals |

The game needs a window of at least 80x24. It only reads your repository and never changes it. Nothing leaves your computer.

## Keys

| Key | |
| --- | --- |
| Arrows, `WASD` or `HJKL` | Move. Walk into a monster to attack |
| `X` | Explore automatically until something happens |
| `F` | Use your skill |
| `Space` | Wait a turn and look for traps |
| `Enter` or `>` | Go down the stairs |
| `1` `2` `3` `4` | Coffee, rubber duck, git blame, git stash |
| `T` | Türkçe / English |
| `?` | Help |
| `Q` | Quit |

Tip: when a boss turns into a yellow `!`, step away.

## Contributing

Ideas that make good first pull requests:

- **A new monster:** add it to `MonsterType` in [Entities.cs](src/CommitDungeon.Core/World/Entities.cs) and give it a file type.
- **A new perk:** add it to [Heroes.cs](src/CommitDungeon.Core/World/Heroes.cs) and give it an effect.
- **A new language:** all texts are in [Text.cs](src/CommitDungeon.Core/Localization/Text.cs). A test tells you if you missed one.
- **A new room:** commits are classified in [CommitInfo.cs](src/CommitDungeon.Core/History/CommitInfo.cs) and furnished in [Floor.cs](src/CommitDungeon.Core/World/Floor.cs).

The game itself is in `CommitDungeon.Core`. `CommitDungeon` is the terminal version and `CommitDungeon.Web` the
browser version, which runs the same code as WebAssembly.

Run `dotnet test` before you send it. The tests include a bot that plays hundreds of games to check that
the game stays winnable, but not too easy.

## License

[MIT](LICENSE)
