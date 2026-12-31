namespace CommitDungeon.World;

/// <summary>Skills and perks: what makes one run different from the next.</summary>
public sealed partial class Game
{
    private int FullRecharge => Hero.Recharge * (10 - 3 * Player.Has(Perk.CiCd)) / 10;

    private bool UseSkill()
    {
        if (Player.Recharge > 0)
        {
            Say("log.skill.wait", Tone.Dim, Player.Recharge);
            return false;
        }

        var tookTurn = Hero.Class switch
        {
            HeroClass.Backend => ForcePush(),
            HeroClass.Frontend => MakeImportant(),
            HeroClass.Sre => Rollback(),
            _ => AskStackOverflow(),
        };
        if (tookTurn) Player.Recharge = FullRecharge + 1;
        return tookTurn;
    }

    /// <summary>Hits everything around the player and sends it flying. Walls hurt.</summary>
    private bool ForcePush()
    {
        var targets = Floor.Monsters.Where(m => m.Position.Touches(Player.Position)).ToList();
        if (targets.Count == 0)
        {
            Say("log.skill.nobody", Tone.Dim);
            return false;
        }

        Say("log.skill.push", Tone.Good);
        foreach (var monster in targets)
        {
            if (monster.Hp <= 0 || State != GameState.Playing) continue;
            var direction = monster.Position - Player.Position;
            var damage = Player.Attack;
            monster.WindingUp = false;
            for (var i = 0; i < 3; i++)
            {
                var next = monster.Position + direction;
                if (!IsFree(next) || (monster.IsBoss && !monster.Room.ContainsInside(next)))
                {
                    damage += 3 + Depth;
                    break;
                }
                monster.Position = next;
            }
            DamageMonster(monster, damage);
        }
        return true;
    }

    /// <summary>The next hit does triple damage and cannot miss.</summary>
    private bool MakeImportant()
    {
        if (Player.Important) return false;
        Player.Important = true;
        Say("log.skill.important", Tone.Good);
        return true;
    }

    /// <summary>Back to the health of a few turns ago.</summary>
    private bool Rollback()
    {
        var gain = RollbackGain;
        if (gain <= 0)
        {
            Say("log.skill.norollback", Tone.Dim);
            return false;
        }
        Say("log.skill.rollback", Tone.Good, Heal(gain));
        return true;
    }

    public int RollbackGain => _healthHistory.Count == 0 ? 0 : _healthHistory.Max() - Player.Hp;

    /// <summary>Copies the first answer without reading it. Usually helps.</summary>
    private bool AskStackOverflow()
    {
        switch (_rng.Range(1, 10))
        {
            case <= 4 when VisibleMonsters.Any():
                Say("log.skill.answer.damage", Tone.Good);
                DamageAllVisible(5 + 2 * Player.Level + Depth);
                break;
            case <= 7 when Player.Hp < Player.MaxHp:
                Say("log.skill.answer.heal", Tone.Good, Heal(6 + 2 * Player.Level));
                break;
            case <= 8:
                Say("log.skill.answer.item", Tone.Good);
                PickUp(_rng.Pick<ItemKind>([ItemKind.Coffee, ItemKind.Blame, ItemKind.Stash, ItemKind.Duck]));
                break;
            case 9:
                Player.Important = true;
                Say("log.skill.answer.important", Tone.Good);
                break;
            default:
                Say("log.skill.answer.duplicate", Tone.Warning);
                if (CurrentRoom is { } room) SpawnTodo(Player.Position, room);
                break;
        }
        return true;
    }

    private void OfferPerks()
    {
        var left = Perks.All.Where(p => Player.Has(p) < Perks.Limit(p)).ToList();
        var choices = new List<Perk>();
        while (choices.Count < 3)
        {
            var perk = _rng.Pick(left);
            left.Remove(perk);
            choices.Add(perk);
        }
        PerkChoices = choices;
        State = GameState.Perk;
    }

    private void ChoosePerk(int choice)
    {
        if (choice < 0 || choice >= PerkChoices.Count) return;
        var perk = PerkChoices[choice];
        Player.Perks[perk] = Player.Has(perk) + 1;
        State = GameState.Playing;
        _pendingPerks--;
        Say("log.perk", Tone.Good, new Localization.LocalizedName(Perks.TextKey(perk)));
        switch (perk)
        {
            case Perk.StrictMode:
                Player.Attack++;
                break;
            case Perk.TypeSafety:
                Player.Defense++;
                break;
            case Perk.MoreRam:
                Player.MaxHp += 10;
                Heal(10);
                break;
        }
        if (_pendingPerks > 0) OfferPerks();
    }
}
