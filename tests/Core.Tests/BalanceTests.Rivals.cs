using DoomedMasters.Core.Battle;
using DoomedMasters.Core.State;

namespace DoomedMasters.Core.Tests;

/// <summary>Бои писателей друг с другом.</summary>
public partial class BalanceTests
{
    private const int RivalFights = 100;

    // Итог усредняют по всем соперникам, поэтому на каждого хватает меньшего числа боёв
    private const int DuoFights = 40;

    // Манеры придуманы для боёв с боссами своих книг, а человек подбирает ту, что подходит к сопернику
    private static readonly Func<Duel, PlayerAction>[] Manners =
        [Thoughtful, Proud, Uneasy, Patient, Artful, Lonely, Sleepy, Inky];

    public static TheoryData<string> Writers() => [.. TestData.Game.Rivals.Keys];

    [Theory]
    [MemberData(nameof(Writers))]
    public void Писателя_побеждают_со_всеми_приёмами_а_без_них_почти_никогда(string hero)
    {
        var game = TestData.Game;
        var progress = Rehearsals.Prepare(game, hero, Rehearsal.Guest);
        var unfair = new List<string>();
        foreach (var rival in game.Rivals.Keys.Where(id => id != hero))
        {
            var enemy = game.RivalOf(rival, progress);
            var best = Manners.Max(manner => WinsOver(enemy, hero, [.. progress.Skills], manner));
            var bare = Manners.Max(manner => WinsOver(enemy, hero, [], manner));
            var result = $"{hero} против {rival}: {best}%, без приёмов {bare}%";
            output.WriteLine(result);
            if (best < 40 || bare > 20)
            {
                unfair.Add(result);
            }
        }

        Assert.Empty(unfair);
    }

    /// <summary>
    /// Общий приём сравниваем с обычным приёмом того же союзника. Своих приёмов у героя в этих боях нет,
    /// иначе он побеждает почти всегда и разницы не видно.
    /// </summary>
    [Theory]
    [MemberData(nameof(Writers))]
    public void Парный_приём_помогает_но_не_затмевает_обычного_союзника(string hero)
    {
        var progress = Rehearsals.Prepare(TestData.Game, hero, Rehearsal.Guest);
        var unfair = new List<string>();
        foreach (var ally in TestData.Game.Rivals.Keys)
        {
            if (TestData.Game.Relations.DuoOf(hero, ally) is not { } duo)
            {
                continue;
            }

            var paired = TestData.Game.WithAllies(hero, [ally]);
            var usual = TestData.Game;
            var foes = usual.Rivals.Keys.Where(id => id != hero && id != ally)
                .Select(id => usual.RivalOf(id, progress) with { Helpers = [GameData.CallAlly] }).ToArray();
            var together = foes.Average(foe => BestWith(paired, duo.Skill, foe));
            var apart = foes.Average(foe => BestWith(usual, GameData.AllySkill(ally), foe));
            var alone = foes.Average(foe => BestWith(usual, null, foe));
            var result = $"{hero}, {duo.Skill}: вместе {together:0}%, обычный союзник {apart:0}%, один {alone:0}%";
            output.WriteLine(result);
            if (together <= alone || together > apart + 35)
            {
                unfair.Add(result);
            }
        }

        Assert.Empty(unfair);

        int BestWith(GameData game, string? pick, FighterProfile foe)
        {
            var call = new PlayerAction(ActionKind.Skill, GameData.CallAlly, Pick: pick);
            return Manners.Max(manner => WinRate(
                seed => new Duel(game.Fighters[hero] with { Skills = [] }, foe.Facing(0), game.Skills, new Random(seed)),
                duel => pick is not null && duel.CanAct(call) ? call : manner(duel),
                DuoFights));
        }
    }

    private static int WinsOver(
        FighterProfile enemy, string hero, string[] skills, Func<Duel, PlayerAction> manner) =>
        WinRate(seed => TestData.Fight(enemy, skills, seed, 0, hero), manner);

    private static int WinRate(Func<int, Duel> start, Func<Duel, PlayerAction> manner, int fights = RivalFights) =>
        Enumerable.Range(0, fights).AsParallel()
            .WithDegreeOfParallelism(Math.Max(1, Environment.ProcessorCount / 2))
            .Count(seed => IsWon(start(seed), manner)) * 100 / fights;

    private static bool IsWon(Duel duel, Func<Duel, PlayerAction> manner)
    {
        // Слишком долгий бой человек бросит, поэтому победой он не считается
        for (var i = 0; i < MaxActions && duel.Phase != BattlePhase.Over; i++)
        {
            var action = duel.Phase == BattlePhase.LastWord ? new PlayerAction(ActionKind.Argue)
                : duel.Phase == BattlePhase.Encore ? new PlayerAction(ActionKind.Again)
                : duel.Phase == BattlePhase.FinalChoice ? new PlayerAction(ActionKind.Finish)
                : manner(duel);
            // Чужая манера не знает всех запретов этого соперника
            duel.Act(new[] { action, Guard, Strike }.First(duel.CanAct));
        }

        return duel.Phase == BattlePhase.Over && duel.Outcome != BattleOutcome.Lost;
    }
}
