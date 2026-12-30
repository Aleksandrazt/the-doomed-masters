namespace DoomedMasters.Core.Battle;

/// <summary>Неизменяемое описание бойца из файла данных.</summary>
public sealed record FighterProfile
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string ResourceName { get; init; }
    public required int Will { get; init; }
    public required int StrikeDamage { get; init; }
    public int Conviction { get; init; } = 3;
    public Theme Weakness { get; init; }
    public Theme Resistance { get; init; }

    /// <summary>Черта «Подполье»: после полученного урона следующий приём дешевле на 1.</summary>
    public bool Underground { get; init; }

    /// <summary>С кем приёмы этого бойца ведут личный спор.</summary>
    public IReadOnlyList<string> DisputesWith { get; init; } = [];

    public IReadOnlyList<string> Skills { get; init; } = [];

    /// <summary>Как часто противник выбирает «strike», «guard» или приём.</summary>
    public IReadOnlyDictionary<string, int> Habits { get; init; } = new Dictionary<string, int>();

    /// <summary>Что даёт бойцу число из сцены, см. <see cref="WithEdge"/>.</summary>
    public EdgeKind Edge { get; init; }

    /// <summary>
    /// Насколько крепче боец за каждую единицу этого числа: один запас можно отобрать, волю нет.
    /// </summary>
    public int WillPerEdge { get; init; }

    /// <summary>На сколько больше ударов в каждом приёме; отрицательное — на столько меньше.</summary>
    public int ExtraHits { get; init; }

    /// <summary>С каким запасом ресурса боец входит в бой.</summary>
    public int StartResource { get; init; }

    /// <summary>Как часто боец бьёт мимо, в процентах: так дерутся вслепую.</summary>
    public int MissPercent { get; init; }

    /// <summary>Сколько первых ударов слепой боец нанесёт точно.</summary>
    public int SureHits { get; init; }

    /// <summary>Какую долю урона от удара боец забирает себе, в процентах.</summary>
    public int DrainPercent { get; init; }

    /// <summary>
    /// Сколько ходов нужно выстоять. Такого бойца ничто не берёт, зато на него можно взглянуть.
    /// </summary>
    public int EnduresFor { get; init; }

    /// <summary>Неуязвим: победить нельзя, можно только выстоять или договориться.</summary>
    public bool Untouchable => EnduresFor > 0 || Talks > 0;

    /// <summary>Сколько раз с бойцом нужно заговорить; 0 — это обычный бой.</summary>
    public int Talks { get; init; }

    /// <summary>После скольких ударов говорить с бойцом уже поздно.</summary>
    public int BlowsBeforeBreak { get; init; }

    /// <summary>Черта «Человек»: на сколько процентов каждая атака подряд сильнее прошлой.</summary>
    public int StreakPercent { get; init; }

    /// <summary>Больше этого числа процентов черта не даёт.</summary>
    public int StreakLimit { get; init; }

    /// <summary>На сколько сильнее боец бьёт за каждую единицу запаса.</summary>
    public int PowerPerResource { get; init; }

    /// <summary>От какого по счёту удара боец уворачивается: 2 — от каждого второго; 0 — ни от какого.</summary>
    public int SlipsEvery { get; init; }

    /// <summary>Насколько крепче боец за каждый приём игрока сверх <see cref="ExpectedSkills"/>.</summary>
    public int WillPerExtraSkill { get; init; }

    /// <summary>На сколько приёмов у игрока рассчитан бой.</summary>
    public int ExpectedSkills { get; init; }

    /// <summary>При какой доле воли, в процентах, разговор останавливает бой.</summary>
    public int TalkEndsAt { get; init; }

    /// <summary>При какой доле воли, в процентах, боец просит закончить.</summary>
    public int PleadsAt { get; init; }

    /// <summary>
    /// Черта «Непротивление»: удар по закрывшемуся бойцу отнимает у нападавшего убеждённость,
    /// но не чаще, чем раз в столько ходов; 0 — черты нет.
    /// </summary>
    public int NonResistanceEvery { get; init; }

    /// <summary>На сколько сильнее боец бьёт с каждым своим ходом.</summary>
    public int GrowsBy { get; init; }

    /// <summary>Сколько тайн игрока боец может произнести вслух.</summary>
    public int Secrets { get; init; }

    /// <summary>С какой силой, в процентах, боец повторяет прошлое действие игрока; 0 — не повторяет.</summary>
    public int EchoPercent { get; init; }

    /// <summary>На сколько процентов сильнее повтор за каждую ошибку игрока в сценах.</summary>
    public int EchoPerEdge { get; init; }

    /// <summary>Сколько раз боец поднимется, когда у него кончится воля.</summary>
    public int Rises { get; init; }

    /// <summary>Какая доля прежней воли будет у поднявшегося, в процентах.</summary>
    public int RisePercent { get; init; }

    /// <summary>Как часто боец врёт о том, что готовит, в процентах.</summary>
    public int LiePercent { get; init; }

    /// <summary>Сколько раз ложь о намерении раскроется сама.</summary>
    public int Truths { get; init; }

    /// <summary>Правила, которые боец навязывает бою, по очереди. Последнее сменяется первым.</summary>
    public IReadOnlyList<Mood> Moods { get; init; } = [];

    /// <summary>Боец заранее пишет ход игрока. Столько воли теряет тот, кто сделал как написано; 0 — не пишет.</summary>
    public int ForeseenDamage { get; init; }

    /// <summary>Черта «Некто в сером»: через сколько ходов догорит свеча; 0 — свечи нет.</summary>
    public int CandleTurns { get; init; }

    /// <summary>Сколько воли за ход теряют оба, когда свеча догорела.</summary>
    public int CandleDamage { get; init; }

    /// <summary>На сколько процентов точнее боец целится после каждого промаха.</summary>
    public int AimsBy { get; init; }

    /// <summary>На сколько процентов точнее он целится за каждую ошибку игрока в сценах.</summary>
    public int AimPerEdge { get; init; }

    /// <summary>Черта «Упущенное»: сколько запаса теряет противник, закончивший ход с полным.</summary>
    public int WasteTakes { get; init; }

    /// <summary>Раз во сколько ходов боец просит уступить ему одно действие; 0 — не просит.</summary>
    public int AsksEvery { get; init; }

    /// <summary>Сколько раз боец попросит вне очереди.</summary>
    public int ExtraAsks { get; init; }

    /// <summary>Сколько уступленных действий вернётся к игроку само.</summary>
    public int Returns { get; init; }

    /// <summary>Чем боец объясняет просьбу: по виду действия, «strike», «guard», «read» или «skill».</summary>
    public IReadOnlyDictionary<string, string> Asks { get; init; } = new Dictionary<string, string>();

    /// <summary>Черта «Многоголосие»: на сколько процентов сильнее приём, если его тема не та, что у прошлого.</summary>
    public int VoicePercent { get; init; }

    /// <summary>Сколько сундуков принимают урон вместо бойца и сколько выдерживает каждый.</summary>
    public int Coffers { get; init; }

    public int CofferWill { get; init; }

    /// <summary>На сколько сильнее боец бьёт за каждый открытый сундук.</summary>
    public int CofferAnger { get; init; }

    /// <summary>На сколько процентов сильнее удары по бойцу, когда сундуков не осталось.</summary>
    public int BarePercent { get; init; }

    /// <summary>Действия бойца по порядку и по кругу. Пусто — он выбирает по <see cref="Habits"/>.</summary>
    public IReadOnlyList<string> Pattern { get; init; } = [];

    /// <summary>Сколько подарков он успеет сделать.</summary>
    public int Gifts { get; init; }

    /// <summary>Кто выходит от лица бойца, по одному за ход. Последний остаётся до конца.</summary>
    public IReadOnlyList<Face> Faces { get; init; } = [];

    /// <summary>У скольких первых из них слабость не видна.</summary>
    public int HiddenFaces { get; init; }

    /// <summary>Сколько ходов бойца можно держать, если схватить; 0 — он не летает.</summary>
    public int HoldTurns { get; init; }

    /// <summary>Сколько воли за ход теряет схваченный и сколько тот, кто его держит.</summary>
    public int DragDamage { get; init; }

    public int DragToll { get; init; }

    /// <summary>Сколько воли и запаса он даёт за то, чтобы его отпустили.</summary>
    public int DealWill { get; init; }

    public int DealResource { get; init; }

    /// <summary>Черта «Изгнанник»: на сколько процентов сильнее удар за каждое потерянное деление убеждённости.</summary>
    public int ExilePercent { get; init; }

    /// <summary>На сколько процентов сильнее бьёт боец, у которого не осталось воли; с полной прибавки нет.</summary>
    public int WoundedPercent { get; init; }

    /// <summary>При какой доле воли, в процентах, боец начинает бить дважды; 0 — никогда.</summary>
    public int FrenzyBelow { get; init; }

    /// <summary>Приём, которым боец отвечает тому, кто закрылся.</summary>
    public string? GuardAnswer { get; init; }

    /// <summary>Сколько шагов между бойцами: каждый ход на шаг ближе, и все удары сильнее на столько процентов.</summary>
    public int Paces { get; init; }

    public int PacePercent { get; init; }

    /// <summary>На какой раз подряд одно и то же действие игрока встречает двойной ответ; 0 — ни на какой.</summary>
    public int PunishesRepeat { get; init; }

    /// <summary>Удар сильнее этого числа возвращается, и какая его доля, в процентах; 0 — не возвращается.</summary>
    public int ReturnsOver { get; init; }

    public int ReturnPercent { get; init; }

    /// <summary>Сколько воли игрок потерял ещё до боя за каждую единицу числа из сцены.</summary>
    public int TollPerEdge { get; init; }

    public int OpeningToll { get; init; }

    /// <summary>
    /// Черта «Послеобеденный час»: на сколько процентов слабее следующий удар по тому, кто в свой ход не нападал.
    /// Два хода подряд не срабатывает.
    /// </summary>
    public int NapPercent { get; init; }

    /// <summary>До скольких слоёв боец окутывает игрока; 0 — не окутывает.</summary>
    public int LayersLimit { get; init; }

    /// <summary>Сколько слоёв есть с самого начала.</summary>
    public int Layers { get; init; }

    /// <summary>Сколько воли каждый слой лечит игроку за ход и на сколько процентов ослабляет его удары.</summary>
    public int LayerHeal { get; init; }

    public int LayerSoftens { get; init; }

    /// <summary>Приём, которым боец сжимает, когда слоёв набралось до предела, и сколько их останется после.</summary>
    public string? LayersAnswer { get; init; }

    public int LayersAfter { get; init; }

    /// <summary>Кого игрок может позвать на помощь в этом бою.</summary>
    public IReadOnlyList<string> Helpers { get; init; } = [];

    /// <summary>Сколько воли игроку прибавило каждое угощение и сколько слоёв они дадут самое большее.</summary>
    public int TreatWill { get; init; }

    public int TreatLayers { get; init; }

    // С одного слова никого не переубедить: иначе бой кончился бы, не начавшись
    private const int FewestTalks = 3;

    /// <summary>Насколько крепче игрок входит в этот бой.</summary>
    public int OpeningGift { get; init; }

    /// <summary>Сколько раз боец должен оказаться прав, чтобы ударить всерьёз; 0 — он не советует.</summary>
    public int RightnessLimit { get; init; }

    public string? RightnessAnswer { get; init; }

    /// <summary>На сколько процентов сильнее действие, которое он посоветовал.</summary>
    public int AdvicePercent { get; init; }

    /// <summary>Черта «Рукописи не горят»: раз за бой ослабленный приём можно тут же повторить даром.</summary>
    public bool Encores { get; init; }

    /// <summary>На сколько процентов сильнее боец бьёт за каждую рану, которую игрок скрывает; 0 — раны не в счёт.</summary>
    public int HiddenWoundPercent { get; init; }

    /// <summary>Сколько ран должно открыться, чтобы боец растерялся.</summary>
    public int StunnedByWounds { get; init; }

    /// <summary>Сколько ран игрок скрывает ещё до боя.</summary>
    public int StartWounds { get; init; }

    /// <summary>Раз во сколько ходов боец меняет местами две кнопки игрока; 0 — не меняет.</summary>
    public int MisprintsEvery { get; init; }

    /// <summary>Сколько лишних ходов с подменой будет в начале боя.</summary>
    public int ExtraMisprints { get; init; }

    /// <summary>Как часто боец жульничает, в процентах, и сколько запаса крадёт.</summary>
    public int CheatPercent { get; init; }

    public int CheatSteals { get; init; }

    /// <summary>О скольких первых уловках игроку подскажут.</summary>
    public int HintedCheats { get; init; }

    /// <summary>На сколько сильнее бьёт боец, которого поймали зря.</summary>
    public int WrongedAnger { get; init; }

    /// <summary>Чем боец себя выдаёт перед уловкой и что делает, когда играет честно.</summary>
    public IReadOnlyList<string> CheatSigns { get; init; } = [];

    public IReadOnlyList<string> IdleSigns { get; init; } = [];

    /// <summary>Подсказка, как с ним драться.</summary>
    public string Hint { get; init; } = "";

    /// <summary>Подсказка, когда он готовит приём. Есть только у противника учебного боя.</summary>
    public string GuardHint { get; init; } = "";

    /// <summary>Что видит игрок, когда боец просит закончить.</summary>
    public string Plead { get; init; } = "";

    /// <summary>Реплики по событиям боя.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Lines { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>Учитывает то, что игрок успел сделать в сценах до боя.</summary>
    public FighterProfile WithEdge(int edge) => Edge switch
    {
        EdgeKind.FewerHits => this with { ExtraHits = -edge },
        EdgeKind.MoreHits => this with { ExtraHits = edge },
        EdgeKind.SureHits => this with { SureHits = edge },
        EdgeKind.Resource => this with
        {
            StartResource = edge,
            Will = Will + (WillPerEdge * edge),
        },
        EdgeKind.Turns => this with { EnduresFor = EnduresFor + edge },
        EdgeKind.Secrets => this with { Secrets = edge, Will = Will + (WillPerEdge * edge) },
        EdgeKind.Echo => this with
        {
            EchoPercent = EchoPercent + (EchoPerEdge * edge),
            StrikeDamage = StrikeDamage + (StrikeDamage * EchoPerEdge * edge / 100),
        },
        EdgeKind.Rises => this with { Rises = Rises + edge },
        EdgeKind.Truths => this with { Truths = edge },
        EdgeKind.Will => this with { Will = Will + (WillPerEdge * edge) },
        EdgeKind.Aim => this with { MissPercent = Math.Max(0, MissPercent - (AimPerEdge * edge)) },
        EdgeKind.Asks => this with { ExtraAsks = edge, Returns = Math.Max(0, Returns - edge) },
        EdgeKind.Coffers => this with { Coffers = Math.Max(0, Coffers - edge) },
        EdgeKind.Gifts => this with { Gifts = Math.Max(0, Gifts - edge) },
        EdgeKind.Masks => this with { HiddenFaces = edge },
        EdgeKind.Air => this with { Pattern = [.. Enumerable.Repeat(Pattern[0], edge), .. Pattern] },
        EdgeKind.Toll => this with { OpeningToll = TollPerEdge * edge },
        EdgeKind.Doubt => this with
        {
            Conviction = Math.Max(1, Conviction - edge),
            Will = Will - (WillPerEdge * edge),
        },
        EdgeKind.Treats => this with { Layers = Math.Min(TreatLayers, edge), OpeningGift = TreatWill * edge },
        EdgeKind.FewerTalks => this with { Talks = Math.Max(FewestTalks, Talks - edge) },
        EdgeKind.HiddenWounds => this with { StartWounds = edge },
        EdgeKind.Misprints => this with { ExtraMisprints = edge },
        EdgeKind.Hints => this with { HintedCheats = edge },
        _ => this,
    };

    /// <summary>Готовит противника к игроку, который знает столько приёмов.</summary>
    public FighterProfile Facing(int playerSkills) => this with
    {
        Will = Will + (Math.Max(0, playerSkills - ExpectedSkills) * WillPerExtraSkill),
    };
}
