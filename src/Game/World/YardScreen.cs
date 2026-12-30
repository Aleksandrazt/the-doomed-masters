using System;
using System.Collections.Generic;
using System.Linq;
using DoomedMasters.Core.State;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.World;

/// <summary>Мир писателя: четыре двери ведут в его книги, пятая — к другим писателям.
/// Сюда же приходят в гости, тогда говорит ещё и хозяин.</summary>
public partial class YardScreen : Control
{
    private static readonly Color Quiet = new(0.62f, 0.6f, 0.7f);

    // У Андреева зеркало одно на все книги, каждой в нём достался осколок
    private static readonly Vector2 Mirror = new(906, 300);

    // Посреди комнаты Гончарова стоит диван
    private static readonly Vector2 Sofa = new(960, 700);

    // Двери, окна над ними и места для теней нарисованы на фоне именно здесь
    private static readonly Dictionary<string, (Vector2 Door, Vector2 Mark)> Places = new()
    {
        ["crime"] = (new(130, 730), new(262, 424)),
        ["brothers"] = (new(430, 660), new(591, 366)),
        ["demons"] = (new(1230, 660), new(1329, 366)),
        ["idiot"] = (new(1540, 730), new(1658, 424)),
        ["viy"] = (new(100, 700), new(392, 700)),
        ["christmas"] = (new(480, 690), new(770, 700)),
        ["souls"] = (new(1130, 690), new(1112, 700)),
        ["tales"] = (new(1550, 700), new(1500, 700)),
        ["anna"] = (new(40, 730), new(376, 744)),
        ["war_peace"] = (new(450, 660), new(712, 640)),
        ["ivan_ilyich"] = (new(1230, 660), new(1196, 640)),
        ["resurrection_book"] = (new(1580, 730), new(1532, 716)),
        ["izergil"] = (new(130, 712), new(262, 662)),
        ["lower_depths"] = (new(500, 712), new(640, 644)),
        ["chelkash"] = (new(1190, 712), new(1300, 632)),
        ["songs"] = (new(1560, 712), new(1690, 372)),
        ["red_laugh_book"] = (new(60, 712), Mirror),
        ["black_masks"] = (new(420, 660), Mirror),
        ["thought_book"] = (new(1250, 660), Mirror),
        ["eleazar_book"] = (new(1610, 712), Mirror),
        ["seagull"] = (new(105, 716), new(230, 560)),
        ["uncle_vanya"] = (new(465, 690), new(590, 540)),
        ["three_sisters"] = (new(1205, 690), new(1330, 540)),
        ["cherry_orchard"] = (new(1565, 716), new(1690, 560)),
        ["little_tragedies"] = (new(80, 790), new(396, 800)),
        ["captains_daughter"] = (new(465, 728), new(766, 784)),
        ["eugene_onegin"] = (new(1205, 728), new(1146, 784)),
        ["fairy_tales"] = (new(1590, 790), new(1432, 800)),
        ["mtsyri"] = (new(85, 712), new(230, 596)),
        ["hero_of_our_time"] = (new(475, 690), new(610, 596)),
        ["demon"] = (new(1195, 690), new(1200, 596)),
        ["poems"] = (new(1585, 712), new(1580, 596)),
        ["oblomov"] = (new(135, 606), new(260, 366)),
        ["ordinary_story"] = (new(465, 606), new(590, 366)),
        ["precipice"] = (new(1205, 606), new(1330, 366)),
        ["frigate"] = (new(1565, 606), new(1690, 366)),
        ["young_doctor"] = (new(345, 606), new(470, 400)),
        ["white_guard"] = (new(665, 606), new(790, 400)),
        ["fatal_eggs"] = (new(1005, 606), new(1130, 400)),
        ["master_and_margarita"] = (new(1325, 606), new(1450, 400)),
    };

    private static readonly Dictionary<string, Vector2> FarDoors = new()
    {
        ["dostoevsky"] = new(850, 680),
        ["gogol"] = new(830, 560),
        ["tolstoy"] = new(850, 700),
        ["gorky"] = new(850, 762),
        ["andreev"] = new(850, 762),
        ["chekhov"] = new(850, 762),
        ["pushkin"] = new(850, 700),
        ["lermontov"] = new(850, 762),
        ["goncharov"] = new(850, 486),
        ["bulgakov"] = new(1676, 762),
    };

    // Что Толстой решил не выносить во вступлении и где это стоит
    private static readonly Dictionary<string, Vector2> KeptThings = new()
    {
        ["to_mirror"] = new(780, 560),
        ["to_drawing"] = new(1120, 430),
        ["to_chair"] = new(772, 800),
    };

    // Чем мир отмечает пройденную книгу: лампой в окне, тенью, вещью в зале или огнём
    private static readonly Dictionary<string, Action<Backdrop, RouteProgress, IEnumerable<BookMark>>> Marks = new()
    {
        ["dostoevsky"] = (backdrop, _, marks) => backdrop.ShowWindows(marks),
        ["gogol"] = (backdrop, _, marks) => backdrop.ShowShadows(marks),
        ["tolstoy"] = FurnishHall,
        ["gorky"] = (backdrop, _, marks) => backdrop.ShowFires(marks),
        ["andreev"] = (backdrop, _, marks) => backdrop.ShowMirror(marks, Mirror),
        ["chekhov"] = (backdrop, _, marks) => backdrop.ShowSets(marks),
        ["pushkin"] = (backdrop, _, marks) => backdrop.ShowPassers(marks),
        ["lermontov"] = (backdrop, _, marks) => backdrop.ShowBridges(marks),
        ["goncharov"] = (backdrop, _, marks) => backdrop.ShowRoom(marks, Sofa),
        ["bulgakov"] = (backdrop, _, marks) => backdrop.ShowPosters(marks),
    };

    // Здесь на виду и то, что ещё не пройдено
    private static readonly HashSet<string> ShowsAll = ["chekhov", "pushkin", "lermontov", "goncharov", "bulgakov"];

    // Здесь двери привязаны к своим отметкам и плывут вместе с фоном, иначе видно, что они разъехались
    private static readonly HashSet<string> DoorsDrift = ["goncharov", "bulgakov"];

    // Кто живёт в самом мире и ждёт у дверей
    private static readonly Dictionary<string, Action<YardScreen>> Dwellers = new()
    {
        ["pushkin"] = yard => yard.PeopleEmbankment(),
        ["goncharov"] = yard => yard.OfferSofa(),
    };

    private readonly GameData _data;
    private readonly RouteProgress _progress;
    private readonly Backdrop _backdrop;
    private readonly Dictionary<string, Button> _doors = [];
    private Label _words = null!;
    private Control _choices = null!;

    public YardScreen(GameData data, RouteProgress progress, Backdrop backdrop) =>
        (_data, _progress, _backdrop) = (data, progress, backdrop);

    [Signal]
    public delegate void EnteredEventHandler(string quest);

    [Signal]
    public delegate void FarDoorChosenEventHandler();

    [Signal]
    public delegate void AllianceOfferedEventHandler();

    [Signal]
    public delegate void ChallengedEventHandler();

    [Signal]
    public delegate void MemoryChosenEventHandler(string quest);

    [Signal]
    public delegate void MenuChosenEventHandler();

    /// <summary>Показывает на фоне следы пройденных книг, светлые и тёмные.</summary>
    public static void Decorate(Backdrop backdrop, GameData data, RouteProgress progress) =>
        Marks[progress.Travels.Place](backdrop, progress, data.QuestsOf(progress.Travels.Place)
            .Where(q => ShowsAll.Contains(progress.Travels.Place) || progress.IsFinished(q.Id))
            .Select(q => MarkOf(q, progress)));

    private static BookMark MarkOf(Quest quest, RouteProgress progress) =>
        new(quest.Id, Places[quest.Id].Mark, progress.OutcomeOf(quest));

    private static void FurnishHall(Backdrop backdrop, RouteProgress progress, IEnumerable<BookMark> marks)
    {
        foreach (var (thing, place) in KeptThings)
        {
            if (progress.Variables.GetValueOrDefault(thing) is true)
            {
                backdrop.ShowThing(thing, place);
            }
        }

        foreach (var mark in marks)
        {
            backdrop.ShowThing(mark.IsLight ? mark.Book : HallThing.Emptiness, mark.Place);
        }
    }

    /// <summary>Чей это мир.</summary>
    private string World => _progress.Travels.Place;

    private Fate HostFate => _progress.Travels.FateOf(World);

    private IEnumerable<Quest> Quests => _data.QuestsOf(World);

    public override void _Ready()
    {
        this.At(0, 0, Kit.Screen.X, Kit.Screen.Y);
        Kit.Plate(0.9f).At(360, 850, 1200, 200).In(this);
        _words = Kit.Text("", 30, null, Kit.Italic, HorizontalAlignment.Center)
            .At(390, 862, 1140, 92).In(this);
        _words.VerticalAlignment = VerticalAlignment.Center;
        _choices = new Control().In(this);

        foreach (var quest in Quests)
        {
            var place = Places[quest.Id].Door;
            var door = Kit.Button(_data.Text($"yard.{quest.Id}") + Mark(quest), () => Knock(quest), 24)
                .At(place.X, place.Y, 250, 116).In(this);
            door.Modulate = _progress.IsFinished(quest.Id) ? Quiet : Colors.White;
            door.Disabled = HostFate == Fate.Destroyed;
            _doors[quest.Id] = door;
        }

        var far = FarDoors[World];
        Kit.Button(
                _data.Text(_progress.Travels.IsGuest ? "guest.far" : "yard.far", World),
                _progress.Travels.IsGuest ? () => EmitSignal(SignalName.FarDoorChosen) : KnockFar, 24)
            .At(far.X, far.Y, 220, 58).In(this);
        Kit.Button(_data.Text("yard.menu"), () => EmitSignal(SignalName.MenuChosen), 24)
            .At(40, 30, 180, 54).In(this);
        if (HostFate != Fate.Destroyed && Dwellers.TryGetValue(World, out var settle))
        {
            settle(this);
        }

        if (_progress.Travels.IsGuest)
        {
            GreetGuest();
        }
        else
        {
            Say(GreetKey());
        }
    }

    public override void _Process(double delta)
    {
        if (!DoorsDrift.Contains(World))
        {
            return;
        }

        foreach (var (quest, door) in _doors)
        {
            var place = Places[quest];
            door.Position = _backdrop.OnScreen(place.Mark) + place.Door - place.Mark;
        }
    }

    /// <summary>На набережной говорят прохожие, а клякса ходит следом по краю таблички.</summary>
    private void PeopleEmbankment()
    {
        new PassersTalk(_data, [.. Quests.Select(q => MarkOf(q, _progress))]).In(this);
        var look = Convert.ToInt32(_progress.Variables.GetValueOrDefault("pu_blot", 0));
        // Между табличками: на них она закрыла бы надписи
        new LivingBlot(look, 760, 1160).At(800, 852, 0, 0).In(this);
    }

    /// <summary>На диван можно прилечь в любую минуту: это ничего не портит, только свет становится гуще.</summary>
    private void OfferSofa()
    {
        const int cosiest = 3;
        var lain = 0;
        var isTaken = GreetKey() == "yard.done.light";
        var warmth = new ColorRect { Color = new Color(Kit.Gold, 0), MouseFilter = MouseFilterEnum.Ignore }
            .At(0, 0, Kit.Screen.X, Kit.Screen.Y).In(this);
        Kit.Button(_data.Text("yard.sofa", World), () =>
        {
            lain = Math.Min(cosiest, lain + 1);
            Say(isTaken ? "yard.sofa.busy" : $"yard.sofa.{lain}");
            CreateTween().TweenProperty(warmth, "color:a", isTaken ? 0f : 0.05f * lain, 1.2);
        }, 24).At(850, 770, 220, 58).In(this);
    }

    /// <summary>Подпись на двери: пройдена книга или на какой фазе её оставили.</summary>
    private string Mark(Quest quest)
    {
        if (_progress.IsFinished(quest.Id))
        {
            return $"\n{_data.Text("yard.mark.done")}";
        }

        var phase = quest.Phases.Count(_progress.HasReached) + 1;
        return _progress.CheckpointOf(quest.Id) is null ? "" : "\n"
            + string.Format(_data.Text("yard.mark.phase"), phase, quest.Phases.Count + 1);
    }

    /// <summary>Гостю объясняют, как обстоят дела с хозяином. В захваченном мире говорить уже не с кем.</summary>
    private void GreetGuest()
    {
        if (HostFate == Fate.Destroyed)
        {
            Say($"yard.ruin.{_progress.Hero}");
            return;
        }

        var host = _data.Author(World).Name;
        var canUnite = Crossroads.CanUnite(_data, _progress, World);
        Kit.Button($"{_data.Text("guest.host")}: {host}", () => FaceHost(host, canUnite), 24)
            .At(1540, 30, 340, 54).In(this);
        Kit.Clear(_choices);
        // Одной плохо законченной книги довольно, чтобы союза уже не было
        var isSpoiled = Quests.Any(q => _progress.OutcomeOf(q) is QuestOutcome.Dark or QuestOutcome.OtherDark);
        var state = string.Format(
            _data.Text(HostFate switch
            {
                Fate.Ally => "guest.ally",
                Fate.Broken => "guest.broken",
                _ when canUnite => "guest.ready",
                _ when isSpoiled => "guest.spoiled",
                _ => "guest.hello",
            }),
            host, Crossroads.LightBooks(_data, _progress, World), Quests.Count());
        var isGrudge = HostFate == Fate.Open && _progress.Travels.WasBeatenBy(World);
        _words.Text = isGrudge ? $"{string.Format(_data.Text("guest.beaten"), host)} {state}" : state;
        if (canUnite && HostFate == Fate.Open)
        {
            Offer(HostOffers(canUnite));
        }
    }

    private void FaceHost(string host, bool canUnite)
    {
        if (HostFate == Fate.Ally)
        {
            Say("guest.ally", host);
            return;
        }

        Say(HostFate == Fate.Broken ? "guest.broken" : canUnite ? "guest.ready" : "guest.about", host);
        Offer(HostOffers(canUnite));
    }

    private (string Key, Action Pressed)[] HostOffers(bool canUnite)
    {
        var fight = ("guest.fight", (Action)(() => EmitSignal(SignalName.Challenged)));
        return canUnite ? [("guest.talk", () => EmitSignal(SignalName.AllianceOffered)), fight] : [fight];
    }

    /// <summary>Когда пройдено всё, мир встречает по-разному: светлые исходы, тёмные или вперемешку.</summary>
    private string GreetKey()
    {
        if (!Quests.All(q => _progress.IsFinished(q.Id)))
        {
            return "yard.hello";
        }

        var outcomes = Quests.Select(_progress.OutcomeOf).Distinct().ToArray();
        var special = $"yard.done.{outcomes[0].ToString().ToLowerInvariant()}";
        return outcomes.Length == 1 && _data.Texts.ContainsKey($"{special}.{World}") ? special : "yard.done";
    }

    private void KnockFar()
    {
        Say("yard.far.about");
        Offer(("yard.far.enter", () => EmitSignal(SignalName.FarDoorChosen)));
    }

    private void Knock(Quest quest)
    {
        var tone = _progress.Travels.IsGuest ? "guest" : "yard";
        var enter = ("yard.enter", (Action)(() => EmitSignal(SignalName.Entered, quest.Id)));
        if (_progress.IsFinished(quest.Id))
        {
            Say(
                _progress.OutcomeOf(quest) switch
                {
                    QuestOutcome.Light => $"{tone}.light",
                    QuestOutcome.OtherDark => $"{tone}.other_dark",
                    _ => $"{tone}.dark",
                },
                quest.Name);
            if (quest.Enemy is not null)
            {
                Offer(("yard.memory", () => EmitSignal(SignalName.MemoryChosen, quest.Id)));
            }
        }
        else if (_progress.CheckpointOf(quest.Id) is not null)
        {
            Say($"{tone}.started", quest.Name);
            Offer(("yard.resume", enter.Item2));
        }
        else
        {
            Say($"{tone}.new", quest.Name);
            Offer(enter);
        }
    }

    private void Say(string key, string name = "")
    {
        Kit.Clear(_choices);
        _words.Text = string.Format(_data.Text(key, World), name);
    }

    private void Offer(params (string Key, Action Pressed)[] options)
    {
        const float width = 340;
        var left = (Kit.Screen.X - options.Length * (width + 20) + 20) / 2;
        foreach (var (index, option) in options.Index())
        {
            Kit.Button(_data.Text(option.Key, World), option.Pressed, 28)
                .At(left + index * (width + 20), 964, width, 66).In(_choices);
        }
    }
}
