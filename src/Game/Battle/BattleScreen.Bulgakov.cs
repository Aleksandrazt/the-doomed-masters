using System.Linq;
using DoomedMasters.Core.Battle;
using DoomedMasters.Game.Ui;

namespace DoomedMasters.Game.Battle;

/// <summary>Чего требуют на экране книги Булгакова: скрытые раны, опечатки в кнопках, жулик и повтор приёма.</summary>
public partial class BattleScreen
{
    private void OfferEncore() => ShowModal(
        "battle.encore", string.Format(_data.Text("battle.encore.about"), _duel.Encore!.Name),
        ("battle.again", ActionKind.Again), ("battle.keep", ActionKind.Keep));

    /// <summary>Чем противник занят тайком; пусто — ничем.</summary>
    private string InkRule() => _duel.Enemy.Profile switch
    {
        { HiddenWoundPercent: > 0 } => string.Format(_data.Text("battle.rule.wounds"), _duel.HiddenWounds, _duel.WoundBonus),
        _ when _duel.Swap is not null => _data.Text("battle.rule.swap"),
        _ when _duel.Sign is { } sign => _duel.IsCheatHinted ? $"{sign} {_data.Text("battle.rule.cheat")}" : sign,
        _ => "",
    };

    /// <summary>Ответ на правило противника стоит под репликой, там же, где помощники.</summary>
    private void DrawInkAnswer()
    {
        var profile = _duel.Enemy.Profile;
        if (profile.HiddenWoundPercent > 0)
        {
            Answer("battle.confess", ActionKind.Confess);
        }
        else if (profile.CheatPercent > 0)
        {
            Answer("battle.catch", ActionKind.Catch);
        }

        void Answer(string key, ActionKind kind) =>
            AddButton($"{_buttons.Count + 1}. {_data.Text(key)}", _data.Text($"{key}.about"), new PlayerAction(kind), 26)
                .At(808, 614, 304, 84);
    }

    private bool IsMisprinted(PlayerAction shown) => _duel.Behind(shown) != shown;

    /// <summary>Название на кнопке. У подменённой в нём неверна одна буква.</summary>
    private string PrintedName(PlayerAction shown, string name) => IsMisprinted(shown) ? Misprint.Of(name) : name;

    /// <summary>Пояснение не врёт: оно от того действия, которое случится.</summary>
    private string TrueAbout(PlayerAction shown) => _duel.Behind(shown) is { SkillId: { } id }
        ? SkillAbout(_data.Skills[id])
        : Own($"battle.{_duel.Behind(shown).Kind.ToString().ToLowerInvariant()}.about");

    /// <summary>Подпись на приёме: название как напечатано, а цена и суть — того, что за ним.</summary>
    private string SkillTitle(Skill skill)
    {
        var shown = new PlayerAction(ActionKind.Skill, skill.Id);
        var name = $"{_buttons.Count + 1}. {PrintedName(shown, skill.Name)}{PriceBehind(shown)}";
        return _duel.Behind(shown) is { SkillId: { } id } ? $"{name}\n{_data.Skills[id].Short}" : name;
    }

    /// <summary>Цена того, что случится на самом деле. Удар и защита даровые, но за ними может стоять приём.</summary>
    private string PriceBehind(PlayerAction shown) =>
        _duel.Behind(shown) is { SkillId: { } id } ? $". {SkillPrice(_data.Skills[id])}" : "";

    /// <summary>Что выпало из ящика, видно сразу над тем, кто его бросил.</summary>
    private void PopCrate(BattleEvent happened)
    {
        if (happened is { Kind: BattleEventKind.CrateOpened, SkillId: { } id })
        {
            Pop(happened.Subject, _data.Skills[id].Surprises.First(s => s.Damage == happened.Amount).Name, Kit.Gold, 44);
        }
    }
}
