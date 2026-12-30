using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DoomedMasters.Core.Battle;
using DoomedMasters.Core.State;
using DoomedMasters.Game.Ui;
using Godot;
using Side = DoomedMasters.Core.Battle.Side;
using Theme = DoomedMasters.Core.Battle.Theme;

namespace DoomedMasters.Game.Battle;

/// <summary>Экран боя: показывает события дуэли по порядку и передаёт ей действия игрока.</summary>
public partial class BattleScreen : Control
{
    private const double ShortPause = 0.28;
    private const double SpeechPause = 1.1;
    private const float LungeDistance = 90;

    // Вокруг этих точек на портретах разыгрываются приёмы
    private static readonly Vector2 PlayerHeart = new(330, 520);
    private static readonly Vector2 EnemyHeart = new(1590, 520);

    private static readonly Dictionary<BattleEventKind, (string Text, Color Color)> Popups = new()
    {
        [BattleEventKind.Weakness] = ("battle.pop.weakness", Kit.Gold),
        [BattleEventKind.Resisted] = ("battle.pop.resisted", Kit.Faded),
        [BattleEventKind.Dispute] = ("battle.pop.dispute", Kit.Gold),
        [BattleEventKind.GuardRaised] = ("battle.pop.guard", Kit.Faded),
        [BattleEventKind.GuardHeld] = ("battle.pop.guard_held", Kit.Gold),
        [BattleEventKind.ReflectRaised] = ("battle.pop.reflect", Kit.Amethyst),
        [BattleEventKind.Reflected] = ("battle.pop.reflected", Kit.Amethyst),
        [BattleEventKind.ExtraAction] = ("battle.pop.extra", Kit.Gold),
        [BattleEventKind.TurnLost] = ("battle.pop.turn_lost", Kit.Faded),
        [BattleEventKind.ConvictionLost] = ("battle.pop.conviction", Kit.Paper),
        [BattleEventKind.Dazed] = ("battle.pop.dazed", Kit.Amethyst),
        [BattleEventKind.Unshaken] = ("battle.pop.unshaken", Kit.Faded),
        [BattleEventKind.EffectsPassed] = ("battle.pop.passed", Kit.Amethyst),
        [BattleEventKind.SwarmCalled] = ("battle.pop.swarm", Kit.Amethyst),
        [BattleEventKind.Swarmed] = ("battle.pop.swarm", Kit.Amethyst),
        [BattleEventKind.Revived] = ("battle.pop.revived", Kit.Gold),
        [BattleEventKind.HealingHurt] = ("battle.pop.healing_hurt", Kit.Blood),
        [BattleEventKind.Missed] = ("battle.pop.missed", Kit.Faded),
        [BattleEventKind.Untouched] = ("battle.pop.untouched", Kit.Faded),
        [BattleEventKind.Weakened] = ("battle.pop.weakened", Kit.Amethyst),
        [BattleEventKind.Stolen] = ("battle.pop.stolen", Kit.Amethyst),
        [BattleEventKind.Cleansed] = ("battle.pop.cleansed", Kit.Gold),
        [BattleEventKind.Backfired] = ("battle.pop.backfired", Kit.Blood),
        [BattleEventKind.HealingBlocked] = ("battle.pop.no_healing", Kit.Blood),
        [BattleEventKind.RegenTorn] = ("battle.pop.torn", Kit.Blood),
        [BattleEventKind.PuppetsFought] = ("battle.pop.puppets", Kit.Gold),
        [BattleEventKind.TruceCalled] = ("battle.pop.truce", Kit.Gold),
        [BattleEventKind.Waited] = ("battle.pop.waited", Kit.Faded),
        [BattleEventKind.Postponed] = ("battle.pop.postponed", Kit.Amethyst),
        [BattleEventKind.DeferredCame] = ("battle.pop.deferred", Kit.Blood),
        [BattleEventKind.EffectsErased] = ("battle.pop.erased", Kit.Paper),
        [BattleEventKind.Rewound] = ("battle.pop.rewound", Kit.Amethyst),
        [BattleEventKind.Risen] = ("battle.pop.risen", Kit.Amethyst),
        [BattleEventKind.TalkHeard] = ("battle.pop.talk", Kit.Gold),
        [BattleEventKind.TalkDrowned] = ("battle.pop.talk_drowned", Kit.Faded),
        [BattleEventKind.TalkBroken] = ("battle.pop.talk_broken", Kit.Blood),
        [BattleEventKind.Silenced] = ("battle.pop.silenced", Kit.Amethyst),
        [BattleEventKind.GuardBroken] = ("battle.pop.guard_broken", Kit.Gold),
        [BattleEventKind.AllyStruck] = ("battle.pop.ally", Kit.Gold),
        [BattleEventKind.Drowsed] = ("battle.pop.drowsed", Kit.Amethyst),
        [BattleEventKind.FellAsleep] = ("battle.pop.asleep", Kit.Amethyst),
        [BattleEventKind.Recoiled] = ("battle.pop.recoiled", Kit.Blood),
        [BattleEventKind.Idled] = ("battle.pop.idled", Kit.Blood),
        [BattleEventKind.Shared] = ("battle.pop.shared", Kit.Amethyst),
        [BattleEventKind.Scattered] = ("battle.pop.scattered", Kit.Amethyst),
        [BattleEventKind.MaxWillCut] = ("battle.pop.max_will", Kit.Blood),
        [BattleEventKind.LookedAway] = ("battle.pop.looked_away", Kit.Gold),
        [BattleEventKind.WillDropped] = ("battle.pop.will_dropped", Kit.Amethyst),
        [BattleEventKind.MoodChanged] = ("battle.pop.mood", Kit.Gold),
        [BattleEventKind.Foreseen] = ("battle.pop.foreseen", Kit.Blood),
        [BattleEventKind.Surprised] = ("battle.pop.surprised", Kit.Gold),
        [BattleEventKind.CandleBurned] = ("battle.pop.candle", Kit.Blood),
        [BattleEventKind.Tired] = ("battle.pop.tired", Kit.Blood),
        [BattleEventKind.LaterLost] = ("battle.pop.later_lost", Kit.Blood),
        [BattleEventKind.WoundClosed] = ("battle.pop.wound_closed", Kit.Faded),
        [BattleEventKind.Wasted] = ("battle.pop.wasted", Kit.Blood),
        [BattleEventKind.TimeJumped] = ("battle.pop.time", Kit.Gold),
        [BattleEventKind.Locked] = ("battle.pop.locked", Kit.Amethyst),
        [BattleEventKind.SkillsGone] = ("battle.pop.gone", Kit.Blood),
        [BattleEventKind.UltimateReturned] = ("battle.pop.returned", Kit.Gold),
        [BattleEventKind.HabitSet] = ("battle.pop.habit", Kit.Amethyst),
        [BattleEventKind.AskRefused] = ("battle.pop.refused", Kit.Gold),
        [BattleEventKind.ActionTaken] = ("battle.pop.taken", Kit.Blood),
        [BattleEventKind.ActionReturned] = ("battle.pop.given_back", Kit.Gold),
        [BattleEventKind.WoundBled] = ("battle.pop.wound", Kit.Blood),
        [BattleEventKind.ChestHidden] = ("battle.pop.chest_hidden", Kit.Amethyst),
        [BattleEventKind.ChestOpened] = ("battle.pop.chest_opened", Kit.Gold),
        [BattleEventKind.PoisonMixed] = ("battle.pop.poison_mixed", Kit.Amethyst),
        [BattleEventKind.Poisoned] = ("battle.pop.poisoned", Kit.Amethyst),
        [BattleEventKind.Blunted] = ("battle.pop.blunted", Kit.Gold),
        [BattleEventKind.HandStayed] = ("battle.pop.hand_stayed", Kit.Gold),
        [BattleEventKind.LetterSent] = ("battle.pop.letter_sent", Kit.Amethyst),
        [BattleEventKind.GlassBroken] = ("battle.pop.glass_broken", Kit.Blood),
        [BattleEventKind.CofferStruck] = ("battle.pop.coffer_struck", Kit.Faded),
        [BattleEventKind.CofferOpened] = ("battle.pop.coffer_opened", Kit.Gold),
        [BattleEventKind.GiftTaken] = ("battle.pop.gift_taken", Kit.Blood),
        [BattleEventKind.GiftRefused] = ("battle.pop.gift_refused", Kit.Gold),
        [BattleEventKind.DiveMissed] = ("battle.pop.dive_missed", Kit.Gold),
        [BattleEventKind.Grabbed] = ("battle.pop.grabbed", Kit.Gold),
        [BattleEventKind.FlewUp] = ("battle.pop.flew_up", Kit.Faded),
        [BattleEventKind.DealTaken] = ("battle.pop.deal_taken", Kit.Gold),
        [BattleEventKind.Misfired] = ("battle.pop.misfired", Kit.Faded),
        [BattleEventKind.Foresaw] = ("battle.pop.foresaw", Kit.Amethyst),
        [BattleEventKind.BurntOut] = ("battle.pop.burnt_out", Kit.Blood),
        [BattleEventKind.LightningStruck] = ("battle.pop.lightning", Kit.Gold),
        [BattleEventKind.StepTaken] = ("battle.pop.step", Kit.Faded),
        [BattleEventKind.RepeatPunished] = ("battle.pop.repeat", Kit.Blood),
        [BattleEventKind.Absorbed] = ("battle.pop.absorbed", Kit.Gold),
        [BattleEventKind.PutOff] = ("battle.pop.put_off", Kit.Amethyst),
        [BattleEventKind.DoubleStruck] = ("battle.pop.double_struck", Kit.Gold),
        [BattleEventKind.DebtCame] = ("battle.pop.debt_came", Kit.Blood),
        [BattleEventKind.StanceChanged] = ("battle.pop.stance", Kit.Gold),
        [BattleEventKind.Cradled] = ("battle.pop.cradled", Kit.Amethyst),
        [BattleEventKind.Wrapped] = ("battle.pop.wrapped", Kit.Amethyst),
        [BattleEventKind.Unwrapped] = ("battle.pop.unwrapped", Kit.Gold),
        [BattleEventKind.AdviceTaken] = ("battle.pop.advice_taken", Kit.Faded),
        [BattleEventKind.AdviceRefused] = ("battle.pop.advice_refused", Kit.Gold),
        [BattleEventKind.Diagnosed] = ("battle.pop.diagnosed", Kit.Gold),
        [BattleEventKind.DiagnosisProved] = ("battle.pop.diagnosis_proved", Kit.Gold),
        [BattleEventKind.StoveOut] = ("battle.pop.stove_out", Kit.Faded),
        [BattleEventKind.RayLit] = ("battle.pop.ray_lit", Kit.Blood),
        [BattleEventKind.Freed] = ("battle.pop.freed", Kit.Gold),
        [BattleEventKind.EncoreOffered] = ("battle.pop.encore", Kit.Gold),
        [BattleEventKind.WoundHidden] = ("battle.pop.wound_hidden", Kit.Faded),
        [BattleEventKind.Confessed] = ("battle.pop.confessed", Kit.Gold),
        [BattleEventKind.Misprinted] = ("battle.pop.misprinted", Kit.Blood),
        [BattleEventKind.Caught] = ("battle.pop.caught", Kit.Gold),
        [BattleEventKind.CatchFailed] = ("battle.pop.catch_failed", Kit.Blood),
    };

    private static readonly Dictionary<BattleEventKind, string> Sounds = new()
    {
        [BattleEventKind.Struck] = "strike",
        [BattleEventKind.Argued] = "axe",
        [BattleEventKind.GuardRaised] = "guard",
        [BattleEventKind.GuardHeld] = "guard",
        [BattleEventKind.Reflected] = "strike",
        [BattleEventKind.Weakness] = "weakness",
        [BattleEventKind.Healed] = "heal",
        [BattleEventKind.Swarmed] = "strike",
        [BattleEventKind.HealingHurt] = "strike",
        [BattleEventKind.Revived] = "bell",
        [BattleEventKind.LastWord] = "bell",
        [BattleEventKind.Pleaded] = "bell",
        [BattleEventKind.LaterCame] = "weakness",
        [BattleEventKind.Backfired] = "bell",
        [BattleEventKind.PuppetsFought] = "strike",
        [BattleEventKind.RegenTorn] = "guard",
        [BattleEventKind.Postponed] = "guard",
        [BattleEventKind.DeferredCame] = "axe",
        [BattleEventKind.Rewound] = "bell",
        [BattleEventKind.Risen] = "bell",
        [BattleEventKind.TalkHeard] = "choice",
        [BattleEventKind.TalkDrowned] = "guard",
        [BattleEventKind.TalkBroken] = "axe",
        [BattleEventKind.GuardBroken] = "axe",
        [BattleEventKind.AllyStruck] = "strike",
        [BattleEventKind.FellAsleep] = "bell",
        [BattleEventKind.Recoiled] = "strike",
        [BattleEventKind.Shared] = "strike",
        [BattleEventKind.Scattered] = "weakness",
        [BattleEventKind.MaxWillCut] = "bell",
        [BattleEventKind.WillDropped] = "bell",
        [BattleEventKind.MoodChanged] = "bell",
        [BattleEventKind.Foreseen] = "axe",
        [BattleEventKind.Surprised] = "choice",
        [BattleEventKind.WoundBled] = "strike",
        [BattleEventKind.TimeJumped] = "bell",
        [BattleEventKind.Locked] = "guard",
        [BattleEventKind.SkillsGone] = "axe",
        [BattleEventKind.UltimateReturned] = "heal",
        [BattleEventKind.HabitSet] = "guard",
        [BattleEventKind.AskRefused] = "choice",
        [BattleEventKind.ActionTaken] = "guard",
        [BattleEventKind.ActionReturned] = "tick",
        [BattleEventKind.ChestHidden] = "guard",
        [BattleEventKind.ChestOpened] = "weakness",
        [BattleEventKind.Poisoned] = "strike",
        [BattleEventKind.Blunted] = "guard",
        [BattleEventKind.HandStayed] = "guard",
        [BattleEventKind.LetterSent] = "choice",
        [BattleEventKind.GlassBroken] = "axe",
        [BattleEventKind.CofferStruck] = "guard",
        [BattleEventKind.CofferOpened] = "weakness",
        [BattleEventKind.GiftTaken] = "choice",
        [BattleEventKind.GiftRefused] = "guard",
        [BattleEventKind.DiveMissed] = "axe",
        [BattleEventKind.Grabbed] = "weakness",
        [BattleEventKind.FlewUp] = "bell",
        [BattleEventKind.DealTaken] = "choice",
        [BattleEventKind.Dragged] = "strike",
        [BattleEventKind.Misfired] = "tick",
        [BattleEventKind.Foresaw] = "bell",
        [BattleEventKind.BurntOut] = "bell",
        [BattleEventKind.LightningStruck] = "axe",
        [BattleEventKind.StepTaken] = "tick",
        [BattleEventKind.RepeatPunished] = "axe",
        [BattleEventKind.Absorbed] = "guard",
        [BattleEventKind.PutOff] = "bell",
        [BattleEventKind.DoubleStruck] = "strike",
        [BattleEventKind.DebtCame] = "axe",
        [BattleEventKind.StanceChanged] = "tick",
        [BattleEventKind.Cradled] = "bell",
        [BattleEventKind.Wrapped] = "guard",
        [BattleEventKind.Unwrapped] = "weakness",
        [BattleEventKind.AdviceTaken] = "tick",
        [BattleEventKind.AdviceRefused] = "choice",
        [BattleEventKind.Diagnosed] = "choice",
        [BattleEventKind.DiagnosisProved] = "strike",
        [BattleEventKind.StoveOut] = "tick",
        [BattleEventKind.CrateOpened] = "axe",
        [BattleEventKind.RayLit] = "bell",
        [BattleEventKind.Freed] = "bell",
        [BattleEventKind.EncoreOffered] = "choice",
        [BattleEventKind.Confessed] = "weakness",
        [BattleEventKind.Misprinted] = "tick",
        [BattleEventKind.Caught] = "weakness",
        [BattleEventKind.CatchFailed] = "tick",
    };

    // Где на экране то, о чём говорит урок
    private static readonly Dictionary<string, Rect2> Marks = new()
    {
        ["will"] = new(40, 74, 580, 34),
        ["resource"] = new(40, 102, 360, 40),
        ["conviction"] = new(1550, 102, 330, 40),
        ["intent"] = new(1290, 224, 600, 46),
    };

    // Какая реплика противника отвечает на событие
    private static readonly Dictionary<(BattleEventKind, Side), string> EnemyLines = new()
    {
        [(BattleEventKind.Struck, Side.Enemy)] = "strike",
        [(BattleEventKind.GuardRaised, Side.Enemy)] = "guard",
        [(BattleEventKind.GuardHeld, Side.Player)] = "guardHeld",
        [(BattleEventKind.Dispute, Side.Enemy)] = "dispute",
        [(BattleEventKind.Weakness, Side.Enemy)] = "weakness",
        [(BattleEventKind.Reflected, Side.Enemy)] = "reflected",
        [(BattleEventKind.Argued, Side.Enemy)] = "argued",
        [(BattleEventKind.Spoke, Side.Enemy)] = "spoke",
        [(BattleEventKind.TurnStarted, Side.Player)] = "tempt",
        [(BattleEventKind.TalkHeard, Side.Enemy)] = "talkHeard",
        [(BattleEventKind.TalkDrowned, Side.Enemy)] = "talkDrowned",
        [(BattleEventKind.TalkBroken, Side.Enemy)] = "talkBroken",
        [(BattleEventKind.LaterCame, Side.Enemy)] = "later",
        [(BattleEventKind.CofferOpened, Side.Enemy)] = "coffer",
        [(BattleEventKind.GiftTaken, Side.Player)] = "giftTaken",
        [(BattleEventKind.GiftRefused, Side.Player)] = "giftRefused",
        [(BattleEventKind.DiveMissed, Side.Enemy)] = "diveMissed",
        [(BattleEventKind.Grabbed, Side.Enemy)] = "grabbed",
        [(BattleEventKind.Dragged, Side.Enemy)] = "dragged",
        [(BattleEventKind.FlewUp, Side.Enemy)] = "flewUp",
    };

    // А это говорит сам писатель, раньше противника
    private static readonly Dictionary<(BattleEventKind Kind, Side Subject), string> HeroLines = new()
    {
        [(BattleEventKind.TalkTried, Side.Player)] = "talkTried",
        [(BattleEventKind.Untouched, Side.Enemy)] = "untouched",
    };

    private readonly GameData _data;
    private readonly Duel _duel;
    private readonly bool _isMemory;
    private readonly bool _isTutorial;
    private readonly Dictionary<string, int> _linesSaid = [];
    private readonly HashSet<string> _hintsShown = [];
    private readonly List<Button> _buttons = [];
    private readonly List<ActionKind> _kinds = [];

    private readonly List<Quest> _books;
    private readonly IReadOnlyList<LessonStep> _lesson;
    private int _lessonStep;
    private ReferenceRect _pointer = null!;
    private readonly List<Button> _tabs = [];
    private int _book;
    private int _pops;
    private FighterPanel _playerPanel = null!;
    private FighterPanel _enemyPanel = null!;
    private Portrait _player = null!;
    private Portrait _enemy = null!;
    private Label _knowledge = null!;
    private Label _intent = null!;
    private Label _foretold = null!;
    private Control _intentPlate = null!;
    private Label _speaker = null!;
    private Label _speech = null!;
    private Label _about = null!;
    private Label _hint = null!;
    private Label _rule = null!;
    private Control _rulePlate = null!;
    private CandleView? _candle;
    private Control _showsBehind = null!;
    private Control _shows = null!;
    private Control _actions = null!;
    private Control _modal = null!;

    public BattleScreen(GameData data, Duel duel, bool isMemory)
    {
        (_data, _duel, _isMemory) = (data, duel, isMemory);
        _isTutorial = duel.Enemy.Profile.GuardHint.Length > 0;
        _books = [.. data.QuestsOf(duel.Player.Profile.Id)];
        if (_books.Count == 0)
        {
            // У читателя своих книг нет, но приёмы должны где-то лежать
            _books.Add(new Quest("", "", data.Text("lesson.book"), "", duel.Player.Profile.Skills, null, null, null, ""));
        }

        _lesson = data.Lessons.GetValueOrDefault(duel.Enemy.Profile.Id) ?? [];
        _book = Math.Max(0, _books.FindLastIndex(Knows));
    }

    [Signal]
    public delegate void FinishedEventHandler(string result);

    public override void _Ready()
    {
        this.At(0, 0, Kit.Screen.X, Kit.Screen.Y);
        _showsBehind = new Control { MouseFilter = MouseFilterEnum.Ignore }.In(this);
        _player = new Portrait().At(20, 190, 620, 826).In(this);
        _enemy = new Portrait().At(1280, 190, 620, 826).In(this);
        // Кто становится меньше, тот не должен уйти под панель действий: она начинается с 800
        _enemy.PivotOffset = new Vector2(310, 610);
        _player.Show(_duel.Player.Profile.Id);
        _enemy.Show(EnemyPicture);
        _player.Speak(true);
        _enemy.Speak(true);

        _shows = new Control { MouseFilter = MouseFilterEnum.Ignore }.In(this);

        _playerPanel = new FighterPanel(_data, _duel.Player.Profile, false, _duel.Enemy.Profile.LayerSoftens)
            .At(30, 24, 600, 160).In(this);
        _enemyPanel = new FighterPanel(_data, _duel.Enemy.Profile, true)
            .At(1290, 24, 600, 200).In(this);
        _knowledge = Kit.Text("", 24, Kit.Faded).At(1314, 172, 552, 34).In(this);
        _intentPlate = Kit.Plate(0.7f, new Color(Kit.Gold, 0.2f)).In(this);
        _intent = Kit.Text("", 28, Kit.Gold, Kit.Italic, HorizontalAlignment.Center)
            .At(1290, 226, 600, 40).In(this);
        // Что делает названный приём, видно по наведению, как и у своих кнопок
        _intent.MouseFilter = MouseFilterEnum.Stop;
        _intent.MouseEntered += TellIntent;
        _intent.MouseExited += () => _about.Text = "";
        _foretold = Kit.Text("", 24, Kit.Gold, Kit.Italic, HorizontalAlignment.Center)
            .At(1290, 264, 600, 36).In(this);
        ShowIntent("", []);

        Kit.Plate(0.62f, new Color(Kit.Gold, 0.18f)).At(650, 300, 620, 300).In(this);
        Kit.Plate(0.8f, new Color(Kit.Gold, 0.25f)).At(650, 24, 620, 190).In(this);
        _speaker = Kit.Text("", 28, Kit.Gold, Kit.Bold, HorizontalAlignment.Center)
            .At(670, 318, 580, 40).In(this);
        _speech = Kit.Text("", 33, null, Kit.Italic, HorizontalAlignment.Center)
            .At(675, 364, 570, 226).In(this);
        _hint = Kit.Text("", 25, Kit.Paper, null, HorizontalAlignment.Center)
            .At(670, 38, 580, 170).In(this);
        _hint.Text = _isMemory ? _data.Text("battle.memory.about") : "";

        _rulePlate = Kit.Plate(0.8f, new Color(Kit.Blood, 0.5f)).At(650, 222, 620, 70).In(this);
        _rule = Kit.Text("", 24, Kit.Paper, Kit.Italic, HorizontalAlignment.Center).At(664, 224, 592, 66).In(this);
        _rule.VerticalAlignment = VerticalAlignment.Center;
        if (_duel.Player.Profile.CandleTurns > 0)
        {
            _candle = new CandleView(_duel.Player.Profile.CandleTurns).At(960, 782, 0, 0).In(this);
        }

        Kit.Plate(0.92f).At(30, 800, 1860, 268).In(this);
        _about = Kit.Text("", 24, Kit.Faded, null, HorizontalAlignment.Center)
            .At(390, 990, 1480, 72).In(this);
        _actions = new Control().At(0, 0, 0, 0).In(this);
        _pointer = new ReferenceRect
        {
            BorderColor = Kit.Gold,
            BorderWidth = 4,
            EditorOnly = false,
            MouseFilter = MouseFilterEnum.Ignore,
            Visible = false,
        }.In(this);
        _modal = new Control { Visible = false }.At(0, 0, Kit.Screen.X, Kit.Screen.Y).In(this);
        if (_isMemory)
        {
            Kit.Button(_data.Text("battle.leave"), () => Leave(BattleOutcome.Lost), 22)
                .At(850, 130, 220, 50).In(this);
        }

        Render(_duel.Player, _duel.Enemy);
        SayLine("start");
        ShowTurn();
    }

    public override void _UnhandledKeyInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        if (key.Keycode == Key.Tab && _tabs.Count > 0)
        {
            TurnPage();
            return;
        }

        if (key.Keycode == Key.I)
        {
            TellIntent();
            return;
        }

        var index = (int)(key.Keycode - Key.Key1);
        if (index >= 0 && index < _buttons.Count && !_buttons[index].Disabled)
        {
            _buttons[index].EmitSignal(BaseButton.SignalName.Pressed);
        }
    }

    private void TellIntent() => _about.Text =
        _data.Skills.TryGetValue(_duel.ShownIntent, out var skill) ? skill.Description : "";

    private void Render(Fighter player, Fighter enemy)
    {
        _playerPanel.Render(player.Snapshot());
        _enemyPanel.Render(enemy.Snapshot());
    }

    private void ShowTurn()
    {
        // Того, кого не победить, вчитываться бесполезно, зато видно, сколько осталось
        _knowledge.Text = _duel.TurnsLeft > 0
            ? string.Format(_data.Text("battle.endure"), _duel.TurnsLeft)
            : _duel.TalksLeft > 0
            ? string.Format(_data.Text("battle.talks"), _duel.TalksLeft, _duel.BlowsLeft)
            : string.Format(
                _data.Text("battle.weakness"), Known(_duel.WeaknessKnown, p => p.Weakness))
            + "     "
            + string.Format(
                _data.Text("battle.resistance"), Known(_duel.ResistanceKnown, p => p.Resistance));

        ShowRule();
        _enemy.Show(EnemyPicture);
        _enemy.Speak(true);
        switch (_duel.Phase)
        {
            case BattlePhase.PlayerTurn:
                ShowIntent(string.Format(_data.Text(IntentKey()), IntentName()), _duel.Foretold);
                ShowActions();
                break;
            case BattlePhase.LastWord:
                ShowHint("hint.lastword");
                ShowModal("battle.lastword", _data.Text("battle.lastword.about"),
                    ("battle.argue", ActionKind.Argue), ("battle.speak", ActionKind.Speak));
                break;
            case BattlePhase.Encore:
                OfferEncore();
                break;
            case BattlePhase.FinalChoice:
                ShowModal("battle.lastword", _duel.Enemy.Profile.Plead,
                    ("battle.spare", ActionKind.Spare), ("battle.finish", ActionKind.Finish));
                break;
            default:
                ShowEnd();
                break;
        }
    }

    /// <summary>Когда противников много, на экране стоит тот, чей сейчас ход.</summary>
    private string EnemyPicture => _duel.Face?.Id ?? _duel.Enemy.Profile.Id;

    /// <summary>Правило, которое навязал противник: чем оно грозит и когда сменится или чего он ждёт.</summary>
    private void ShowRule()
    {
        _rule.Text = (_duel.Mood, _duel.Foreseen) switch
        {
            _ when _duel.Asked is { } asked => string.Format(
                _data.Text("battle.asked"), _duel.Enemy.Profile.Asks[AskKey(asked)], ActionName(asked)),
            _ when _duel.Taken.Count > 0 => string.Format(
                _data.Text("battle.taken"), string.Join(", ", _duel.Taken.Select(ActionName)), _duel.ReturnsLeft),
            ({ } mood, _) when _duel.NextMood is { } next => string.Format(
                _data.Text("battle.rule.turns"), mood.Name, mood.About, _duel.MoodTurnsLeft, next.Name),
            ({ } mood, _) => string.Format(_data.Text("battle.rule"), mood.Name, mood.About),
            (_, { } foreseen) => string.Format(_data.Text("battle.foreseen"), ActionName(foreseen)),
            _ when _duel.Face is { } face => _duel.NextFace is { } next
                ? string.Format(_data.Text("battle.face"), face.Name, next.Name)
                : string.Format(_data.Text("battle.face.last"), face.Name),
            _ when _duel.Flight != Flight.None => FlightText(),
            _ when _duel.GiftsLeft > 0 => string.Format(_data.Text("battle.gifts"), _duel.GiftsLeft),
            _ when _duel.PacesLeft > 0 => PacesText(),
            _ when _duel.Enemy.Profile is { LayersLimit: > 0 and var limit } =>
                string.Format(_data.Text("battle.rule.layers"), _duel.Player.Layers, limit),
            _ when _duel.Advice is { } advice => string.Format(
                _data.Text("battle.rule.advice"), AdviceName(advice), _duel.Enemy.Profile.AdvicePercent,
                _duel.Rightness, _duel.Enemy.Profile.RightnessLimit),
            _ => InkRule(),
        };
        _rulePlate.Visible = _rule.Text.Length > 0;
    }

    /// <summary>Сколько шагов до противника и не ждёт ли он, что игрок повторится.</summary>
    private string PacesText() =>
        string.Format(
            _data.Text(_duel.PaceBonus > 0 ? "battle.paces" : "battle.paces.far"), _duel.PacesLeft, _duel.PaceBonus)
        + (_duel.RepeatIsWatched ? " " + _data.Text("battle.repeat_watched") : "");

    private string FlightText() => _duel.Flight switch
    {
        Flight.Air => _data.Text("battle.flight.air"),
        Flight.Grounded => _data.Text("battle.flight.grounded"),
        _ when _duel.OffersDeal => string.Format(_data.Text("battle.flight.deal"),
            _duel.Enemy.Profile.DealWill, _duel.Enemy.Profile.DealResource, _duel.HoldLeft),
        _ => string.Format(_data.Text("battle.flight.held"), _duel.HoldLeft),
    };

    private string AdviceName(Advice advice) => advice.Kind == ActionKind.Skill
        ? string.Format(_data.Text("battle.advice.skill"), _data.Text($"theme.{advice.Theme.ToString().ToLowerInvariant()}"))
        : _data.Text($"battle.advice.{advice.Kind.ToString().ToLowerInvariant()}");

    private static string AskKey(PlayerAction asked) => asked.Kind.ToString().ToLowerInvariant();

    private string ActionName(PlayerAction action) => action.SkillId is { } skill
        ? $"«{_data.Skills[skill].Name}»"
        : action.Book is { } book ? string.Format(_data.Text("battle.book"), book)
        : _data.Text($"battle.{action.Kind.ToString().ToLowerInvariant()}");

    /// <summary>Подпись, которая у каждого писателя своя: ресурсы называются по-разному.</summary>
    private string Own(string key) => _data.Text(key, _duel.Player.Profile.Id);

    private string Known(bool known, Func<FighterProfile, Theme> theme) => known
        ? _data.Text($"theme.{theme(_duel.Enemy.Profile).ToString().ToLowerInvariant()}")
        : _data.Text("battle.unknown");

    /// <summary>Лжец только обещает, и подпись об этом предупреждает.</summary>
    private string IntentKey() => _duel.Enemy.Profile.LiePercent == 0 ? "battle.intent"
        : _duel.IntentIsSure ? "battle.intent.true"
        : "battle.intent.claimed";

    /// <summary>Ближайший ход противника, а под ним те, что видны наперёд: в одну строку они не входят.</summary>
    private void ShowIntent(string intent, IReadOnlyList<string> foretold)
    {
        _intent.Text = intent;
        // В «Колыбели» важнее знать, кто когда проспит
        var cradled = intent.Length > 0 && _duel.IsCradled;
        _foretold.Text = cradled
            ? string.Format(_data.Text("battle.foretold.sleep"), _duel.EnemySleepsIn, _duel.PlayerSleepsIn)
            : foretold.Count == 0 ? ""
            : string.Format(_data.Text("battle.foretold"), string.Join(" → ", foretold.Select(HabitName)));
        _intentPlate.At(1290, 224, 600, _foretold.Text.Length == 0 ? 46 : 80);
    }

    private string IntentName() => HabitName(_duel.ShownIntent);

    private string HabitName(string habit) => habit switch
    {
        Duel.WaitHabit when _duel.Flight is Flight.Grounded or Flight.Held => _data.Text("battle.wait.flight"),
        Duel.WaitHabit => _data.Text("battle.wait"),
        Duel.StrikeHabit when _duel.Enemy.Profile.StrikeDamage is > 0 and var force =>
            string.Format(_data.Text("battle.strike.force"), force),
        Duel.StrikeHabit => _data.Text("battle.strike"),
        Duel.GuardHabit => _data.Text("battle.guard"),
        Duel.LostHabit => _data.Text("battle.lost_turn"),
        var skill => $"«{_data.Skills[skill].Name}»",
    };

    private void ShowActions()
    {
        ShowTurnHint();
        DrawActions();
        Teach();
    }

    /// <summary>Урок ведёт за руку: пока он идёт, доступно только то, о чём говорит учитель.</summary>
    private void Teach()
    {
        _pointer.Visible = false;
        // Если названное сейчас нельзя сделать, ждать его бесполезно
        while (_lessonStep < _lesson.Count && _lesson[_lessonStep].Action is { } wanted
            && _buttons.Zip(_kinds).All(b => b.Second != wanted || b.First.Disabled))
        {
            _lessonStep++;
        }

        if (_lessonStep >= _lesson.Count)
        {
            return;
        }

        var step = _lesson[_lessonStep];
        (_speaker.Text, _speech.Text) = (_duel.Enemy.Profile.Name, step.Text);
        _hint.Text = "";
        if (step.Action is { } action)
        {
            foreach (var (button, kind) in _buttons.Zip(_kinds))
            {
                button.Disabled |= kind != action;
                if (kind == action)
                {
                    PointAt(new Rect2(button.Position, button.Size));
                }
            }

            return;
        }

        ClearActions();
        _buttons.Add(Kit.Button(_data.Text("lesson.next"), () =>
        {
            _lessonStep++;
            ShowActions();
        }, 32).At(760, 870, 400, 90).In(_actions));
        if (step.Look is { } look)
        {
            PointAt(Marks[look]);
        }
    }

    private void PointAt(Rect2 place)
    {
        var frame = place.Grow(7);
        _pointer.At(frame.Position.X, frame.Position.Y, frame.Size.X, frame.Size.Y);
        _pointer.Visible = true;
    }

    /// <summary>Слева простые действия, справа приёмы выбранной книги.</summary>
    private void DrawActions()
    {
        ClearActions();
        var y = 814f;
        Add("battle.strike", ActionKind.Strike);
        Add("battle.guard", ActionKind.Guard);
        if (_duel.Enemy.Profile.EnduresFor > 0)
        {
            Add("battle.look", ActionKind.Look);
        }
        else if (_duel.Enemy.Profile.Talks > 0)
        {
            Add("battle.talk", ActionKind.Talk);
        }
        else if (_duel.Flight == Flight.Grounded)
        {
            Add("battle.grab", ActionKind.Grab);
        }
        else if (_duel.Flight == Flight.Held)
        {
            Add("battle.release", ActionKind.Release);
        }
        else
        {
            Add("battle.read", ActionKind.Read);
            if (_duel.Enemy.Profile.LiePercent > 0)
            {
                var read = _buttons[^1];
                read.Hover(() => _about.Text = _data.Text("battle.read.about.liar"));
            }
            else if (_duel.Enemy.Profile.MisprintsEvery > 0)
            {
                _buttons[^1].Hover(() => _about.Text = _data.Text("battle.read.about.misprint"));
            }
        }

        DrawTabs();

        var skills = _books[_book].Skills.Where(Owned).Select(id => _data.Skills[id]).ToArray();
        const float left = 390;
        const float width = 484;
        foreach (var (index, skill) in skills.Index())
        {
            var action = new PlayerAction(ActionKind.Skill, skill.Id);
            AddButton(SkillTitle(skill), TrueAbout(action), action, 25)
                .At(left + index * (width + 14), 876, width, 104);
        }

        if (skills.Length == 0)
        {
            Kit.Text(_data.Text(_books.Any(Knows) ? "battle.skill.none" : "battle.skill.first"), 27, Kit.Faded, Kit.Italic,
                HorizontalAlignment.Center).At(left, 910, 1480, 40).In(_actions);
        }

        DrawHelpers();
        DrawInkAnswer();

        void Add(string key, ActionKind kind)
        {
            var action = new PlayerAction(kind);
            AddButton($"{_buttons.Count + 1}. {PrintedName(action, _data.Text(key))}{PriceBehind(action)}", TrueAbout(action), action, 28)
                .At(50, y, 316, 74);
            y += 82;
        }
    }

    /// <summary>Кого можно позвать в этом бою: они не из книг игрока, поэтому стоят отдельно, под репликой.</summary>
    private void DrawHelpers()
    {
        // Втроём в один ряд они заслонили бы противника
        const int inRow = 2;
        const float width = 304;
        foreach (var (index, id) in _duel.Enemy.Profile.Helpers.Index())
        {
            var helper = _data.Skills[id];
            AddButton($"{_buttons.Count + 1}. {helper.Name}\n{helper.Short}", helper.Description,
                new PlayerAction(ActionKind.Skill, id), 22)
                .At(650 + index % inRow * (width + 12), 614 + index / inRow * 92, width, 84);
        }
    }

    private void DrawTabs()
    {
        // Пока нет ни одного приёма, пустые вкладки только сбивают с толку
        if (!_books.Any(Knows))
        {
            return;
        }

        const float width = 362;
        foreach (var (index, book) in _books.Index())
        {
            var tab = Kit.Button(book.Name, () => ShowBook(index), 22)
                .At(390 + index * (width + 10), 814, width, 50).In(_actions);
            tab.Disabled = !Knows(book);
            if (index == _book && Knows(book))
            {
                tab.AddThemeColorOverride("font_color", Kit.Gold);
                tab.AddThemeStyleboxOverride(
                    "normal", Kit.Box(new Color("33264a"), Kit.Gold, 3, 8));
            }

            _tabs.Add(tab);
        }
    }

    private Button AddButton(string title, string about, PlayerAction action, int size)
    {
        var button = Kit.Button(title, () => Choose(action), size).In(_actions);
        button.Disabled = !_duel.CanAct(_duel.Behind(action));
        button.Hover(() => _about.Text = about, () => _about.Text = "");
        _buttons.Add(button);
        _kinds.Add(action.Kind);
        return button;
    }

    /// <summary>Кто отдаёт за приём книгу, сначала выбирает какую. Если книга одна, выбирать не из чего.</summary>
    private void Choose(PlayerAction action)
    {
        if (action.SkillId is { } chosen && _data.Skills[chosen].NeedsPick)
        {
            ChoosePick(action, _data.Skills[chosen]);
            return;
        }

        var books = action.SkillId is { } id && _data.Skills[id].LosesBook
            ? _books.Where(b => b.Skills.Any(s => Owned(s) && !_duel.Player.IsGone(_data.Skills[s]))).ToArray()
            : [];
        if (books.Length == 0)
        {
            Act(action);
            return;
        }

        OpenModal(_data.Text("battle.give_book"), _data.Text("battle.give_book.about"));
        const float height = 62;
        foreach (var (index, book) in books.Index())
        {
            Option(book.Name, () => Act(action with { Book = book.Name }), index);
        }

        Option(_data.Text("common.back"), () =>
        {
            _modal.Visible = false;
            DrawActions();
        }, books.Length);

        void Option(string text, Action pressed, int index) =>
            _buttons.Add(Kit.Button($"{index + 1}. {text}", pressed, 26)
                .At(610, 450 + index * (height + 4), 700, height).In(_modal));
    }

    /// <summary>Приём с выбором: какой из вариантов применить, отправить или отдать.</summary>
    private void ChoosePick(PlayerAction action, Skill skill)
    {
        const float height = 76;
        var key = skill.GivesSkill ? "battle.pick.give" : skill.SendTurns > 0 ? "battle.pick.send"
            : skill.Id == GameData.CallAlly ? "battle.pick.ally" : "battle.pick.way";
        var picks = _duel.PicksFor(skill);
        // Пока вариантов мало, они идут крупно друг под другом и вместе с «Назад» помещаются в окно
        var (columns, width, size) = picks.Count <= 3 ? (1, 700f, 26) : (3, 242f, 19);
        OpenModal(skill.Name, _data.Text(key));
        foreach (var (index, pick) in picks.Index())
        {
            // Союзника узнают по имени, а не по названию приёма
            Option($"{index + 1}. {_data.Skills[pick].Speaker ?? _data.Skills[pick].Name}\n{_data.Skills[pick].Short}",
                () => Act(action with { Pick = pick }), index);
        }

        Option(_data.Text("common.back"), () =>
        {
            _modal.Visible = false;
            DrawActions();
        }, picks.Count);

        void Option(string text, Action pressed, int index) =>
            _buttons.Add(Kit.Button(text, pressed, size)
                .At(960 - (columns * (width + 8) - 8) / 2 + index % columns * (width + 8), 440 + index / columns * (height + 4), width, height).In(_modal));
    }

    private bool Owned(string skill) => _duel.Player.Profile.Skills.Contains(skill);

    private bool Knows(Quest book) => book.Skills.Any(Owned);

    private void ShowBook(int index)
    {
        _book = index;
        DrawActions();
        Teach();
    }

    /// <summary>Открывает следующую книгу, в которой есть приёмы.</summary>
    private void TurnPage()
    {
        var next = Enumerable.Range(1, _books.Count)
            .Select(step => (_book + step) % _books.Count)
            .FirstOrDefault(index => Knows(_books[index]), _book);
        ShowBook(next);
    }

    private string SkillPrice(Skill skill) => _duel.Player.IsGone(skill)
        ? _data.Text("battle.skill.gone")
        : _duel.IsTaken(new PlayerAction(ActionKind.Skill, skill.Id))
            ? _data.Text("battle.skill.taken")
        : _duel.Player.HasSpent(skill)
            ? _data.Text("battle.skill.spent")
        : skill.ChargeLimit > 0 && _duel.Player.Charge is { } charge
            ? string.Format(_data.Text("battle.skill.ray"), skill.ChargeBase + (charge * skill.ChargeStep))
        : skill.ChestLimit > 0 && _duel.Player.Chest is { } kept
            ? string.Format(_data.Text("battle.skill.chest"), kept)
        : skill.DamagePerResource > 0
            ? _data.Text("battle.skill.all")
        : _duel.Player.MutedFor(skill) is > 0 and var muted
            ? string.Format(_data.Text("battle.skill.muted"), muted)
            : string.Format(_data.Text("battle.skill.cost"), _duel.Player.CostOf(skill));

    private string SkillAbout(Skill skill)
    {
        var theme = _data.Text($"theme.{skill.Theme.ToString().ToLowerInvariant()}");
        return $"{string.Format(_data.Text("battle.theme"), theme)}. "
            + skill.Description + DropAbout(skill) + MemoryAbout(skill);
    }

    /// <summary>Приём, который помнит бой, говорит, сколько он стоит прямо сейчас.</summary>
    private string MemoryAbout(Skill skill)
    {
        if (skill.Dreams)
        {
            return " " + string.Format(_data.Text("battle.skill.dream"), string.Join(", ",
                _duel.DreamThemes.Select(t => _data.Text($"theme.{t.ToString().ToLowerInvariant()}"))));
        }

        if (skill.WoundAsDamage > 0 || skill.PlayedDamage > 0 || skill.LostAsDamage > 0 || skill.HealedLimit > 0
            || skill.TurnDamage > 0 || skill.BestLimit > 0 || skill.ReturnsTurns > 0)
        {
            return " " + string.Format(
                _data.Text("battle.skill.hits"), skill.Damage + _duel.MemoryDamage(Side.Player, skill));
        }

        return !skill.ReturnsUltimate ? ""
            : _duel.Player.LastUltimate(skill.Book, _data.Skills) is { } spent
                ? " " + string.Format(_data.Text("battle.skill.returns"), $"«{_data.Skills[spent].Name}»")
                : " " + _data.Text("battle.skill.returns_none");
    }

    /// <summary>Приём, который роняет волю обоим, опасно применять вслепую.</summary>
    private string DropAbout(Skill skill) => skill.DropsWillTo == 0 ? "" : " " + string.Format(
        _data.Text("battle.skill.drop"),
        _duel.Player.WillAfterDrop(skill.DropsWillTo), _duel.Enemy.WillAfterDrop(skill.DropsWillTo));

    private void ShowTurnHint()
    {
        if (!_isTutorial)
        {
            if (!_isMemory)
            {
                _hint.Text = _duel.Enemy.Profile.Hint;
            }

            return;
        }

        var axe = _data.Skills.ContainsKey(_duel.EnemyIntent);
        if (axe && _hintsShown.Contains("hint.start"))
        {
            _hint.Text = _duel.Enemy.Profile.GuardHint;
            return;
        }

        ShowHint(_hintsShown.Contains("hint.start") ? "hint.resource" : "hint.start");
    }

    private void ShowHint(string key)
    {
        if (_isMemory)
        {
            return;
        }

        _hintsShown.Add(key);
        _hint.Text = Own(key);
    }

    private void ShowModal(
        string title, string words, params (string Key, ActionKind Kind)[] options)
    {
        OpenModal(_data.Text(title), words);
        foreach (var (index, option) in options.Index())
        {
            var about = option.Kind == ActionKind.Speak ? SpeakAbout() : _data.Text($"{option.Key}.about");
            var text = $"{index + 1}. {_data.Text(option.Key)}\n{about}";
            var button = Kit.Button(text, () => Act(new PlayerAction(option.Kind)), 26)
                .At(610, 530 + index * 122, 700, 110).In(_modal);
            _buttons.Add(button);
        }
    }

    /// <summary>Чем кончится разговор: одного можно уговорить, другой только потеряет ход.</summary>
    private string SpeakAbout() => !_duel.CanTalkOut ? _data.Text("battle.speak.about.never")
        : _duel.TalkLimit >= _duel.Enemy.Profile.Will ? _data.Text("battle.speak.about.always")
        : string.Format(_data.Text("battle.speak.about"), _duel.TalkLimit);

    /// <summary>Окно поверх боя: заголовок, пояснение и место для кнопок.</summary>
    private void OpenModal(string title, string about)
    {
        ClearActions();
        Kit.Clear(_modal);
        _modal.Visible = true;
        new ColorRect { Color = new Color(Kit.Ink, 0.55f) }
            .At(0, 0, Kit.Screen.X, Kit.Screen.Y).In(_modal);
        Kit.Plate(0.96f, Kit.Gold).At(560, 280, 800, 500).In(_modal);
        Kit.Text(title, 50, Kit.Gold, Kit.Bold, HorizontalAlignment.Center)
            .At(600, 304, 720, 70).In(_modal);
        Kit.Text(about, 30, null, Kit.Italic, HorizontalAlignment.Center)
            .At(610, 384, 700, 130).In(_modal);
    }

    private void ShowEnd()
    {
        if (_duel.Outcome is BattleOutcome.Spared or BattleOutcome.Killed or BattleOutcome.Talked
            or BattleOutcome.Looked or BattleOutcome.Endured or BattleOutcome.Alike)
        {
            Leave(_duel.Outcome);
            return;
        }

        ClearActions();
        ShowIntent("", []);
        (_rule.Text, _rulePlate.Visible) = ("", false);
        _speaker.Text = "";
        _speech.Text = _data.Text(
            _duel.Outcome == BattleOutcome.Lost ? "battle.lost" : "battle.won");
        var button = Kit.Button(_data.Text("battle.continue"), () => Leave(_duel.Outcome), 32)
            .At(760, 870, 400, 90).In(_actions);
        _buttons.Add(button);
    }

    private void Leave(BattleOutcome outcome) =>
        EmitSignal(SignalName.Finished, outcome.ToString().ToLowerInvariant());

    private void ClearActions()
    {
        Kit.Clear(_actions);
        _buttons.Clear();
        _kinds.Clear();
        _tabs.Clear();
        _about.Text = "";
    }

    private async void Act(PlayerAction action)
    {
        ClearActions();
        _pointer.Visible = false;
        if (_lessonStep < _lesson.Count && _lesson[_lessonStep].Action == action.Kind)
        {
            _lessonStep++;
        }

        _modal.Visible = false;
        ShowIntent("", []);
        foreach (var happened in _duel.Press(action))
        {
            await Show(happened);
            // Пока шла пауза, игрок мог выйти в меню
            if (!IsInsideTree())
            {
                return;
            }
        }

        ShowTurn();
    }

    private async Task Show(BattleEvent happened)
    {
        _playerPanel.Render(happened.Player);
        _enemyPanel.Render(happened.Enemy);
        _candle?.Burn(happened.Player.Candle ?? 0);
        if (Sounds.TryGetValue(happened.Kind, out var sound))
        {
            SoundBank.Play(sound, (float)GD.RandRange(0.92, 1.08));
        }

        Move(happened);
        if (Popups.TryGetValue(happened.Kind, out var popup))
        {
            Pop(happened.Subject, string.Format(Own(popup.Text), happened.Amount), popup.Color, 38);
        }

        PopCrate(happened);
        var spoke = Speak(happened);
        var quiet = happened.Kind is BattleEventKind.TurnStarted or BattleEventKind.Finished;
        var pause = spoke ? SpeechPause : quiet ? 0.05 : ShortPause;
        if (happened is { Kind: BattleEventKind.LaterCame, SkillId: { } late })
        {
            Pop(happened.Subject, _data.Skills[late].Name, Kit.Gold, 44);
        }

        if (happened is { Kind: BattleEventKind.SkillUsed, SkillId: { } skill })
        {
            pause = Math.Max(pause, Perform(_data.Shows[skill], happened.Subject));
        }

        await Pause(pause);
    }

    /// <summary>Разыгрывает приём и отвечает, сколько ждать до урона.</summary>
    private double Perform(SkillShow show, Side side)
    {
        var (own, foe) = side == Side.Player ? (PlayerHeart, EnemyHeart) : (EnemyHeart, PlayerHeart);
        SoundBank.Play(show.Sound);
        foreach (var layer in show.Layers)
        {
            new ShowLayerView(layer, own, foe)
                .In(ShowLayerView.IsBehind(layer.Kind) ? _showsBehind : _shows);
        }

        return show.Pause;
    }

    private void Move(BattleEvent happened)
    {
        var isPlayer = happened.Subject == Side.Player;
        var portrait = isPlayer ? _player : _enemy;
        switch (happened.Kind)
        {
            // Лечащий приём ни на кого не бросается
            case BattleEventKind.SkillUsed when !_data.Skills[happened.SkillId!].IsAttack:
                break;
            case BattleEventKind.Struck or BattleEventKind.SkillUsed:
                portrait.Lunge(isPlayer ? LungeDistance : -LungeDistance);
                break;
            case BattleEventKind.Damaged or BattleEventKind.Reflected or BattleEventKind.Argued
                or BattleEventKind.TollPaid or BattleEventKind.Swarmed or BattleEventKind.HealingHurt
                or BattleEventKind.Backfired or BattleEventKind.DeferredCame or BattleEventKind.Recoiled
                or BattleEventKind.Idled or BattleEventKind.Shared or BattleEventKind.MaxWillCut
                or BattleEventKind.WillDropped or BattleEventKind.Foreseen or BattleEventKind.CandleBurned or BattleEventKind.Tired
                or BattleEventKind.WoundBled or BattleEventKind.Poisoned or BattleEventKind.Dragged
                or BattleEventKind.LightningStruck or BattleEventKind.BurntOut or BattleEventKind.DebtCame
                or BattleEventKind.DiagnosisProved:
                portrait.Shake(new Color(1.8f, 0.5f, 0.5f));
                Pop(happened.Subject, $"-{happened.Amount}", Kit.Blood.Lightened(0.25f), 72);
                break;
            case BattleEventKind.Risen or BattleEventKind.Rewound:
                _enemy.Grow(Stature(happened.Enemy));
                break;
            case BattleEventKind.Healed or BattleEventKind.Revived:
                portrait.Shake(new Color(1.7f, 1.5f, 0.8f));
                Pop(happened.Subject, $"+{happened.Amount}", Kit.Gold, 72);
                break;
        }
    }

    /// <summary>Кто поднимается с меньшими силами, тот и ростом меньше.</summary>
    private float Stature(FighterSnapshot enemy) => _duel.Enemy.Profile.Rises > 0
        ? Mathf.Max(0.3f, enemy.MaxWill / (float)_duel.Enemy.Profile.Will)
        : 1;

    private bool Speak(BattleEvent happened)
    {
        if (happened is { Kind: BattleEventKind.SkillUsed, SkillId: { } id })
        {
            return happened.Subject == Side.Enemy
                ? SayLine(id)
                : SayOnce(
                    _data.Skills[id].Speaker is { Length: > 0 } speaker ? speaker : _duel.Player.Profile.Name,
                    id, [_data.Skills[id].Quote]);
        }

        if (HeroLines.TryGetValue((happened.Kind, happened.Subject), out var own)
            && _duel.Player.Profile.Lines.TryGetValue(own, out var lines))
        {
            return SayOnce(_duel.Player.Profile.Name, own, lines);
        }

        if (EnemyLines.TryGetValue((happened.Kind, happened.Subject), out var key) && SayLine(key))
        {
            return true;
        }

        return happened is { Kind: BattleEventKind.Damaged, Subject: Side.Enemy }
            && happened.Enemy.Will * 2 < _duel.Enemy.Profile.Will
            && SayLine("half");
    }

    private bool SayLine(string key) =>
        _duel.Enemy.Profile.Lines.TryGetValue(key, out var lines)
        && SayOnce(_duel.Enemy.Profile.Name, key, lines);

    /// <summary>Каждая реплика звучит один раз за бой, чтобы противник не повторялся.</summary>
    private bool SayOnce(string speaker, string key, IReadOnlyList<string> lines)
    {
        var id = $"{speaker}:{key}";
        var said = _linesSaid.GetValueOrDefault(id);
        if (said >= lines.Count || lines[said].Length == 0)
        {
            return false;
        }

        _linesSaid[id] = said + 1;
        _speaker.Text = speaker;
        _speech.Text = lines[said];
        return true;
    }

    private void Pop(Side side, string text, Color color, int size)
    {
        var x = side == Side.Player ? 80 : 1340;
        // Соседние надписи встают лесенкой ниже лица и не закрывают ни его, ни друг друга
        var y = 600 + (_pops++ % 4 * 62);
        var label = Kit.Text(text, size, color, Kit.Bold, HorizontalAlignment.Center)
            .At(x, y, 500, size * 1.4f).In(this);
        label.AddThemeColorOverride("font_outline_color", Kit.Ink);
        label.AddThemeConstantOverride("outline_size", 14);
        var rise = CreateTween().SetParallel();
        rise.TweenProperty(label, "position:y", y - 70, 1.3)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        rise.TweenProperty(label, "modulate:a", 0f, 0.5).SetDelay(0.8);
        rise.Chain().TweenCallback(Callable.From(label.QueueFree));
    }

    private async Task Pause(double seconds)
    {
        await ToSignal(GetTree().CreateTimer(seconds, processAlways: false), SceneTreeTimer.SignalName.Timeout);
    }
}
