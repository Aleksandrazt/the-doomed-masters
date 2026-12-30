using System;
using System.Linq;
using DoomedMasters.Core.Battle;
using DoomedMasters.Core.State;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.Battle;

/// <summary>Показатели бойца: воля, ресурс, убеждённость и состояние.</summary>
public partial class FighterPanel : Control
{
    private const float Wide = 600;
    private const float BarWidth = 552;
    private const int LongName = 12;

    private readonly GameData _data;
    private readonly FighterProfile _profile;
    private readonly bool _isEnemy;
    private readonly int _layerSoftens;
    private ColorRect _will = null!;
    private ColorRect _lost = null!;
    private Label _numbers = null!;
    private Label _resource = null!;
    private Label _conviction = null!;
    private Label _state = null!;

    /// <param name="layerSoftens">На сколько процентов слабее бьёт этот боец за каждый слой халата.</param>
    public FighterPanel(GameData data, FighterProfile profile, bool isEnemy, int layerSoftens = 0) =>
        (_data, _profile, _isEnemy, _layerSoftens) = (data, profile, isEnemy, layerSoftens);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Kit.Plate(0.86f).At(0, 0, Wide, _isEnemy ? 196 : 186).In(this);
        Kit.Text(_profile.Name, 34, Kit.Gold, Kit.Bold).At(24, 8, 360, 46).In(this);
        _numbers = Kit.Text("", 26, null, null, HorizontalAlignment.Right)
            .At(320, 14, 256, 36).In(this);
        Bar(new Color("2a2433"), BarWidth);
        _lost = Bar(new Color("5b2a3a"), 0);
        _will = Bar(_isEnemy ? Kit.Blood : Kit.Amethyst, BarWidth);
        // Длинное название ресурса не должно налезать на убеждённость
        var size = _profile.ResourceName.Length > LongName ? 20 : 26;
        _resource = Kit.Text("", size).At(24, 80, 340, 36).In(this);
        _conviction = Kit.Text("", size, null, null, HorizontalAlignment.Right)
            .At(270, 80, 306, 36).In(this);
        _conviction.Visible = (_isEnemy && _profile.Conviction > 0) || _profile.CandleTurns > 0
            || _profile.ExilePercent > 0;
        _state = Kit.Text("", 22, Kit.Gold, Kit.Italic).At(24, 116, 552, _isEnemy ? 34 : 64).In(this);
    }

    public void Render(FighterSnapshot fighter)
    {
        _numbers.Text = $"{_data.Text("battle.will")} {fighter.Will} / {fighter.MaxWill}";
        var full = (float)_profile.Will;
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(_will, "size:x", BarWidth * fighter.Will / full, 0.3);

        // Навсегда потерянная часть воли видна тёмным куском справа
        var toll = BarWidth * (full - fighter.MaxWill) / full;
        _lost.Position = new Vector2(24 + BarWidth - toll, _lost.Position.Y);
        _lost.Size = new Vector2(toll, _lost.Size.Y);

        _resource.Text = $"{_profile.ResourceName} "
            + Pips(fighter.Resource, Fighter.MaxResource);
        _conviction.Text = fighter.Candle switch
        {
            null => $"{_data.Text("battle.conviction")} " + Pips(fighter.Conviction, _profile.Conviction),
            0 => string.Format(_data.Text("battle.candle.out"), _profile.CandleDamage),
            var left => string.Format(_data.Text("battle.candle"), left),
        };
        var effects = fighter.Effects;
        _state.Text = string.Join(" · ", ((string[])
        [
            fighter.Guarding ? _data.Text("battle.guarding") : "",
            fighter.Effects.ReflectPercent > 0 ? _data.Text("battle.reflecting") : "",
            fighter.Daze switch
            {
                Daze.NoAttack => Own("battle.state.no_attack"),
                Daze.WholeTurn => Own("battle.state.lost"),
                _ => "",
            },
            Turns("battle.state.guard_only", fighter.Effects.GuardOnlyTurns),
            Turns("battle.state.regen", fighter.Effects.RegenTurns),
            Turns("battle.state.swarm", fighter.Effects.SwarmTurns),
            fighter.Effects.PuppetTurns > 0 ? Own("battle.state.puppets") : "",
            Turns("battle.state.circle", fighter.Effects.CircleTurns),
            fighter.Effects.DodgeHits > 0 ? Own("battle.state.dodge") : "",
            fighter.Effects.WeakTurns > 0 ? Own("battle.state.weak") : "",
            fighter.Effects.NoHealing ? Own("battle.state.no_healing") : "",
            Turns("battle.state.skill_toll", fighter.Effects.SkillToll),
            Turns("battle.state.sure", fighter.SureHits),
            .. fighter.Pending.Select(l => $"{_data.Skills[l.SkillId].Name}: {l.Turns}"),
            fighter.Effects.ReviveWill > 0 ? Own("battle.state.revive") : "",
            fighter.Effects.HealingWounds ? Own("battle.state.wounds") : "",
            Turns("battle.state.armor", fighter.Effects.Armor?.Percent ?? 0),
            fighter.Effects.MirrorTurns > 0 ? Own("battle.state.mirror") : "",
            Turns("battle.state.truce", fighter.Effects.TruceTurns),
            fighter.Effects.DeferTurns > 0
                ? string.Format(Own("battle.state.defer"),
                    fighter.Effects.DeferredDamage, fighter.Effects.DeferTurns)
                : "",
            effects is { UntouchedTurns: > 0, Unnoticed: false } ? Own("battle.state.untouched") : "",
            fighter.Effects.NoHealing ? "" : Turns("battle.state.no_healing_turns", fighter.Effects.NoHealingTurns),
            fighter.Underground ? Own("battle.state.underground") : "",
            Turns("battle.state.bonus", fighter.Bonus),
            Turns("battle.state.boost", fighter.Effects.BoostHits),
            fighter.Effects.SoloBook is null ? "" : Own("battle.state.solo"),
            Turns("battle.state.silent", fighter.Effects.SilentTurns),
            Turns("battle.state.ally", fighter.Effects.AllyTurns),
            Turns("battle.state.drowsy", fighter.Drowsiness),
            Turns("battle.state.lent", fighter.Lent),
            fighter.Slips ? Own("battle.state.slips") : "",
            Turns("battle.state.recoil", Left(effects.RecoilTurns)),
            Turns("battle.state.idle", Left(effects.IdleTurns)),
            Turns("battle.state.no_skills_turns", effects.NoSkillTurns),
            effects.FadeStep > 0 ? string.Format(Own("battle.state.fade"), effects.FadePercent) : "",
            Turns("battle.state.undying", effects.UndyingTurns),
            Turns("battle.state.share", effects.ShareTurns),
            Turns("battle.state.vigil", Left(effects.VigilTurns, true)),
            Turns("battle.state.free", effects.FreeSkillTurns),
            Turns("battle.state.strike_only", effects.StrikeOnlyTurns),
            effects.NoSkills ? Own("battle.state.no_skills") : "",
            effects.Steadfast ? Own("battle.state.steadfast") : "",
            Turns("battle.state.aim", fighter.Aim ?? 0),
            Turns("battle.state.wound", effects.WoundDamage),
            effects.WoundDamage == 0 ? Turns("battle.state.wound_taken", effects.WoundTaken) : "",
            Turns("battle.state.unsteady", effects.UnsteadyPercent),
            Turns("battle.state.drain", effects.DrainDamage),
            Turns("battle.state.lock", effects.LockTurns),
            effects.Habit is { } habit ? string.Format(Own("battle.state.habit"), HabitName(habit)) : "",
            effects.Unnoticed ? Turns("battle.state.unnoticed", effects.UntouchedTurns) : "",
            fighter.Chest is { } chest ? string.Format(Own("battle.state.chest"), chest) : "",
            fighter.Coffers switch
            {
                null => "",
                0 => Own("battle.state.bare"),
                var closed => string.Format(Own("battle.state.coffers"), closed),
            },
            Turns("battle.state.anger", fighter.Anger),
            Turns("battle.state.poison", Left(effects.PoisonTurns)),
            effects.Blunted ? Own("battle.state.blunted") : "",
            effects.BrittlePercent > 0 ? Own("battle.state.brittle") : "",
            effects.RepeatPercent > 0 ? Own("battle.state.repeat") : "",
            Turns("battle.state.free_phases", effects.FreePhaseTurns),
            effects.Discount > 0 ? Own("battle.state.discount") : "",
            Turns("battle.state.spring", effects.SpringHeal),
            Turns("battle.state.secrets", fighter.Secrets),
            Turns("battle.state.burn", effects.BurnTurns),
            Turns("battle.state.foresight", effects.ForesightTurns),
            effects.ActionsEachTurn > 0 ? Own("battle.state.two_actions") : "",
            effects.LightningDamage > 0 ? Own("battle.state.lightning") : "",
            fighter.Frenzied ? Own("battle.state.frenzied") : "",
            Turns("battle.state.rises", fighter.RisesLeft),
            fighter.Layers > 0
                ? string.Format(Own("battle.state.layers"), fighter.Layers, fighter.Layers * _layerSoftens) : "",
            Turns("battle.state.absorb", effects.Absorb),
            effects.Stance switch
            {
                null => "",
                { IsLasting: true } => Own("battle.state.stance_lasting"),
                var stance => string.Format(Own("battle.state.stance"), stance.Name, stance.Turns),
            },
            Turns("battle.state.double", effects.DoubleTurns),
            effects.DebtTurns > 0
                ? string.Format(Own("battle.state.debt"), effects.DebtDamage, effects.DebtTurns) : "",
            fighter.Napping ? Own("battle.state.napping") : "",
            effects.Diagnosis is { } diagnosis ? string.Format(Own("battle.state.diagnosis"), HabitName(diagnosis.Habit)) : "",
            Turns("battle.state.stove", effects.StoveTurns),
            Turns("battle.state.still", Left(effects.StillTurns)),
            Turns("battle.state.paper", effects.PaperTurns),
            fighter.Charge is null ? "" : Own("battle.state.ray"),
        ]).Where(s => s.Length > 0));

        // Противнику срок ставят с запасом на ход: отсчёт начнётся с начала его хода
        int Left(int turns, bool always = false) => _isEnemy || always ? Math.Max(0, turns - 1) : turns;

        string HabitName(string habit) => _data.Skills.TryGetValue(habit, out var skill)
            ? $"«{skill.Name}»"
            : _data.Text(habit == Duel.GuardHabit ? "battle.guard" : "battle.strike");

        string Own(string key) => _data.Text(key, _profile.Id);

        string Turns(string key, int turns) =>
            turns > 0 ? string.Format(Own(key), turns) : "";
    }

    private static string Pips(int filled, int total) =>
        new string('●', filled) + new string('○', total - filled);

    private ColorRect Bar(Color color, float width) => new ColorRect
    {
        Color = color,
        MouseFilter = MouseFilterEnum.Ignore,
    }.At(24, 58, width, 16).In(this);
}
