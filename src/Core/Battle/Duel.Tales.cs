namespace DoomedMasters.Core.Battle;

/// <summary>Приёмы Пушкина и его противники: сундуки, подарки, чудовища из сна и полёт.</summary>
public sealed partial class Duel
{
    // Столько чудовищ выходит за один «Сон»: остальные ждут следующего хода
    private const int DreamSize = 3;

    private readonly Theme[] _dream;
    private int _step = -1;
    private int _held;

    /// <summary>Где сейчас противник, который умеет летать.</summary>
    public Flight Flight { get; private set; }

    /// <summary>Просит ли схваченный отпустить его за подарок.</summary>
    public bool OffersDeal => Flight == Flight.Held && _held > 0;

    /// <summary>Сколько ещё ходов схваченного можно удержать.</summary>
    public int HoldLeft => Flight == Flight.Held ? Enemy.Profile.HoldTurns - _held : 0;

    /// <summary>Сколько подарков у противника осталось.</summary>
    public int GiftsLeft { get; private set; }

    /// <summary>Кто вышел на этот ход; null — противник всегда один и тот же.</summary>
    public Face? Face => Enemy.Profile.Faces.Count > 0 ? Enemy.Profile.Faces[FaceIndex] : null;

    /// <summary>Кто выйдет следующим; null, если уже никто не сменится.</summary>
    public Face? NextFace => FaceIndex + 1 < Enemy.Profile.Faces.Count
        ? Enemy.Profile.Faces[FaceIndex + 1]
        : null;

    /// <summary>Какие темы у «Сна» в этот ход. За два хода подряд выходят все шесть.</summary>
    public IReadOnlyList<Theme> DreamThemes =>
        [.. _dream.Skip(_turn % 2 * DreamSize).Take(DreamSize)];

    private int FaceIndex => Math.Clamp(_step, 0, Math.Max(0, Enemy.Profile.Faces.Count - 1));

    private bool FollowsScript => Enemy.Profile.Faces.Count > 0 || Enemy.Profile.Pattern.Count > 0;

    /// <summary>Из чего выбирают, применяя приём: его варианты или другие свои приёмы.</summary>
    public IReadOnlyList<string> PicksFor(Skill skill)
    {
        if (skill.Choices.Count > 0)
        {
            return skill.Choices;
        }

        if (skill.SendTurns == 0 && !skill.GivesSkill)
        {
            return [];
        }

        var phases = Player.Profile.Skills
            .Where(id => id != skill.Id && !_skills[id].OncePerBattle && !Player.IsGone(_skills[id]));
        return skill.GivesSkill
            ? [.. phases]
            : [.. phases.SelectMany(id => _skills[id].Choices is { Count: > 0 } ways ? ways : [id])];
    }

    /// <summary>Без выбора такой приём не применить, а если он не назван, берём первое.</summary>
    private bool CanPick(PlayerAction action, Skill skill)
    {
        var picks = PicksFor(skill);
        return skill.NeedsPick
            ? picks.Count > 0 && (action.Pick is null || picks.Contains(action.Pick))
            : action.Pick is null;
    }

    private string Picked(Skill skill) => _lastAction?.Pick ?? PicksFor(skill)[0];

    /// <summary>Нападает ли приём, если выбрать в нём это.</summary>
    private bool Attacks(Skill skill, string? pick) => skill.Choices.Count > 0
        ? _skills[pick ?? skill.Choices[0]].IsAttack
        : skill.IsAttack || (skill.ChestLimit > 0 && Player.Chest > 0)
            || (skill.ChargeLimit > 0 && Player.Charge is not null);

    private static Theme[] ShuffleDream(Random random)
    {
        var themes = Enum.GetValues<Theme>().Where(t => t != Theme.None).ToArray();
        random.Shuffle(themes);
        return themes;
    }

    /// <summary>Кто действует по порядку, а не наугад, берёт следующий шаг.</summary>
    private string FollowScript()
    {
        if (Flight is Flight.Grounded or Flight.Held)
        {
            return WaitHabit;
        }

        _step++;
        if (Face is { } face)
        {
            Enemy.TurnInto(face);
            WeaknessKnown = FaceIndex >= Enemy.Profile.HiddenFaces;
            // Последний остаётся до конца и повторяет свои действия по кругу
            return PossibleOr(face.Does[(_step - FaceIndex) % face.Does.Count]);
        }

        var pattern = Enemy.Profile.Pattern;
        while (GiftsLeft == 0 && IsGift(pattern[_step % pattern.Count]))
        {
            _step++;
        }

        return PossibleOr(pattern[_step % pattern.Count]);
    }

    private string PossibleOr(string habit) => IsPossible(habit, false) ? habit : LastResort;

    private bool IsGift(string habit) => _skills.TryGetValue(habit, out var skill) && skill.GiftDebt > 0;

    /// <summary>Подарок настоящий, но за него придётся платить. Кто ударил, тот от него отказался.</summary>
    private void GiveGift(Skill gift)
    {
        GiftsLeft--;
        if (_hasAttacked)
        {
            Add(BattleEventKind.GiftRefused, Side.Player);
            return;
        }

        Player.Gain(gift.GiftResource);
        Enemy.Anger(gift.GiftDebt);
        Add(BattleEventKind.GiftTaken, Side.Player, gift.GiftDebt);
        if (gift.GiftWill > 0)
        {
            Restore(Side.Player, gift.GiftWill);
        }
    }

    /// <summary>Свой сундук: сначала прячут, а потом забирают всё, что наросло.</summary>
    private void UseChest(Side side, Skill skill)
    {
        var actor = Of(side);
        if (actor.Chest is null)
        {
            actor.Hide(skill.ChestLimit);
            Add(BattleEventKind.ChestHidden, side);
            return;
        }

        var amount = actor.TakeChest();
        Add(BattleEventKind.ChestOpened, side, amount);
        // Забрать своё хода не занимает
        _moreActions += side == Side.Player ? 1 : 0;
        if (amount > 0)
        {
            Hit(side, Strengthen(actor, amount * skill.ChestDamage), skill.Theme);
            actor.AfterAttack();
        }
    }

    /// <summary>Письмо дошло: приём срабатывает сам, без запаса и без хода.</summary>
    private void Deliver(Side side, Skill skill)
    {
        var actor = Of(side);
        var damage = skill.Damage + SpendWill(side, skill) + MemoryDamage(side, skill);
        Perform(side, skill with { Damage = Strengthen(actor, damage) });
        // Приём пришёл в начале хода, поэтому лишнего действия не даёт
        _moreActions = 0;
        if (skill.IsAttack)
        {
            actor.AfterAttack();
        }
    }

    /// <summary>Урон уходит в сундуки, пока они не откроются. Возвращает, сколько досталось хозяину.</summary>
    private int FillCoffers(Side side, int damage)
    {
        var target = Of(side);
        if (target.Profile.Coffers == 0 || damage == 0)
        {
            return damage;
        }

        if (target.Coffers == 0)
        {
            return damage * (100 + target.Profile.BarePercent) / 100;
        }

        var opened = target.StrikeCoffers(damage);
        Add(BattleEventKind.CofferStruck, side, damage);
        if (opened > 0)
        {
            target.Anger(target.Profile.CofferAnger * opened);
            Of(Other(side)).Gain(opened);
            Add(BattleEventKind.CofferOpened, side, target.Coffers);
        }

        return 0;
    }

    /// <summary>Стекло держит, пока держит, а потом бьётся вместе с тем, кто за ним.</summary>
    private int BreakGlass(Side side, int damage)
    {
        var target = Of(side);
        if (target.Effects.BrittlePercent == 0 || damage == 0)
        {
            return damage;
        }

        damage = damage * (100 + target.Effects.BrittlePercent) / 100;
        target.Effects = target.Effects with { BrittlePercent = 0 };
        Add(BattleEventKind.GlassBroken, side);
        return damage;
    }

    /// <summary>Яд подмешан в запас: кто тратит, тот и пьёт. Глоток достаётся и за бесплатный приём.</summary>
    private void DrinkPoison(Side side, int paid)
    {
        var actor = Of(side);
        var amount = actor.Effects.PoisonTurns > 0 ? actor.Effects.PoisonDamage * Math.Max(1, paid) : 0;
        if (amount > 0)
        {
            actor.Hurt(amount);
            Add(BattleEventKind.Poisoned, side, amount);
        }
    }

    /// <summary>Приёмы Пушкина, которые остаются с противником.</summary>
    private void Enchant(Side side, Skill skill)
    {
        var target = Of(Other(side));
        // Отсчёт идёт с начала хода противника, поэтому один ход прибавляем
        target.Effects = target.Effects.Merge(new Effects
        {
            PoisonTurns = skill.PoisonTurns > 0 ? skill.PoisonTurns + 1 : 0,
            PoisonDamage = skill.PoisonDamage,
            Blunted = skill.Blunts,
        });
        if (skill.PoisonTurns > 0)
        {
            Add(BattleEventKind.PoisonMixed, Other(side));
        }

        if (skill.Blunts)
        {
            Add(BattleEventKind.Blunted, Other(side));
        }
    }

    /// <summary>Приёмы Пушкина, которые меняют его самого, и подарки ему.</summary>
    private void KeepVoice(Side side, Skill skill)
    {
        var actor = Of(side);
        actor.Effects = actor.Effects.Merge(new Effects
        {
            DespairPercent = skill.DespairPercent,
            BrittlePercent = skill.BrittlePercent,
            RepeatPercent = skill.RepeatPercent,
            RepeatLimit = skill.RepeatLimit,
            // Отсчёт идёт с начала следующего хода, поэтому текущий прибавляем
            FreePhaseTurns = skill.FreePhaseTurns > 0 ? skill.FreePhaseTurns + 1 : 0,
            Discount = skill.Discount,
            SpringHeal = skill.SpringHeal,
            SoftPercent = skill.SoftPercent,
        });
        if (skill.RestTurns > 0)
        {
            actor.Mute(skill, skill.RestTurns);
        }

        if (skill.ChestLimit > 0)
        {
            UseChest(side, skill);
        }

        if (skill.GiftDebt > 0)
        {
            GiveGift(skill);
        }

        if (skill.SendTurns > 0)
        {
            var sent = Picked(skill);
            actor.Await(new Later(sent, skill.SendTurns, 0, 0, false, _skills[sent].Theme, Casts: true));
            Add(BattleEventKind.LetterSent, side);
        }

        if (skill.GivesSkill)
        {
            ReportGone(side, actor.Forget([Picked(skill)]));
        }
    }

    /// <summary>Падает сверху. Кто закрылся или невидим, в того не попасть, и он сам садится в снег.</summary>
    private bool MissesDive(Side side, Skill skill)
    {
        var target = Of(Other(side));
        if (!skill.Dives || (!target.Guarding && target.Effects.UntouchedTurns == 0))
        {
            return false;
        }

        Flight = Flight.Grounded;
        Add(BattleEventKind.DiveMissed, side);
        Of(side).LoseConviction();
        Add(BattleEventKind.ConvictionLost, side);
        return true;
    }

    private void Grab()
    {
        (Flight, _held) = (Flight.Held, 0);
        Add(BattleEventKind.Grabbed, Side.Enemy);
    }

    /// <summary>Отпускает схваченного, хода это не занимает. Если тот уже просил, то за подарок.</summary>
    private void Release()
    {
        if (OffersDeal)
        {
            Player.Gain(Enemy.Profile.DealResource);
            Add(BattleEventKind.DealTaken, Side.Player);
            Restore(Side.Player, Enemy.Profile.DealWill);
        }

        FlyUp();
        Plan();
    }

    private void FlyUp()
    {
        (Flight, _step) = (Flight.Air, -1);
        Add(BattleEventKind.FlewUp, Side.Enemy);
    }

    /// <summary>Ход того, кто не в воздухе: из снега он взлетает, а схваченный тащит за собой.</summary>
    private void Struggle()
    {
        if (Flight == Flight.Held)
        {
            _held++;
            Enemy.Hurt(Enemy.Profile.DragDamage);
            Add(BattleEventKind.Dragged, Side.Enemy, Enemy.Profile.DragDamage);
            // Кто победил, тому падать уже не больно
            if (Enemy.Will > 0)
            {
                Player.Hurt(Enemy.Profile.DragToll);
                Add(BattleEventKind.Dragged, Side.Player, Enemy.Profile.DragToll);
            }
        }

        if (Enemy.Will > 0 && (Flight == Flight.Grounded || _held >= Enemy.Profile.HoldTurns))
        {
            FlyUp();
        }
    }
}
