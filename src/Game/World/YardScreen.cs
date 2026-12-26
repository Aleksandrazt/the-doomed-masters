using System;
using System.Collections.Generic;
using System.Linq;
using DoomedMasters.Core.State;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.World;

/// <summary>Двор-колодец: четыре двери ведут в романы, дальняя — к другим писателям.</summary>
public partial class YardScreen : Control
{
    private static readonly Color Quiet = new(0.62f, 0.6f, 0.7f);

    // Двери и окна над ними нарисованы на фоне двора в этих местах
    private static readonly Dictionary<string, (Vector2 Door, Vector2 Window)> Places = new()
    {
        ["crime"] = (new(130, 730), new(262, 424)),
        ["brothers"] = (new(430, 660), new(591, 366)),
        ["demons"] = (new(1230, 660), new(1329, 366)),
        ["idiot"] = (new(1540, 730), new(1658, 424)),
    };

    private readonly GameData _data;
    private readonly RouteProgress _progress;
    private Label _words = null!;
    private Control _choices = null!;

    public YardScreen(GameData data, RouteProgress progress) =>
        (_data, _progress) = (data, progress);

    [Signal]
    public delegate void EnteredEventHandler(string quest);

    [Signal]
    public delegate void FarDoorChosenEventHandler();

    [Signal]
    public delegate void MemoryChosenEventHandler(string quest);

    [Signal]
    public delegate void MenuChosenEventHandler();

    /// <summary>Окна над дверьми: светлый исход зажигает лампу, тёмный гасит.</summary>
    public static IEnumerable<(Vector2 Place, bool IsLit)> Windows(
        GameData data, RouteProgress progress) => data.Quests
            .Where(q => progress.IsFinished(q.Id))
            .Select(q => (Places[q.Id].Window, progress.OutcomeOf(q) == QuestOutcome.Light));

    public override void _Ready()
    {
        this.At(0, 0, Kit.Screen.X, Kit.Screen.Y);
        Kit.Plate(0.9f).At(360, 850, 1200, 200).In(this);
        _words = Kit.Text("", 30, null, Kit.Italic, HorizontalAlignment.Center)
            .At(390, 862, 1140, 92).In(this);
        _words.VerticalAlignment = VerticalAlignment.Center;
        _choices = new Control().In(this);

        foreach (var quest in _data.Quests)
        {
            var place = Places[quest.Id].Door;
            Kit.Button(_data.Text($"yard.{quest.Id}") + Mark(quest), () => Knock(quest), 24)
                .At(place.X, place.Y, 250, 116).In(this)
                .Modulate = _progress.IsFinished(quest.Id) ? Quiet : Colors.White;
        }

        Kit.Button(_data.Text("yard.far"), KnockFar, 24).At(850, 680, 220, 58).In(this);
        Kit.Button(_data.Text("yard.menu"), () => EmitSignal(SignalName.MenuChosen), 24)
            .At(40, 30, 180, 54).In(this);
        Greet();
    }

    /// <summary>Подпись на двери: пройдена книга или на какой фазе её оставили.</summary>
    private string Mark(Quest quest)
    {
        if (_progress.IsFinished(quest.Id))
        {
            return $"\n{_data.Text("yard.mark.done")}";
        }

        var phase = quest.Phases.Count(_progress.Skills.Contains) + 1;
        return _progress.CheckpointOf(quest.Id) is null ? "" : "\n"
            + string.Format(_data.Text("yard.mark.phase"), phase, quest.Phases.Count + 1);
    }

    private void Greet() => Say(
        _data.Quests.All(q => _progress.IsFinished(q.Id)) ? "yard.done" : "yard.hello");

    private void KnockFar()
    {
        Say("yard.far.about");
        Offer(("yard.far.enter", () => EmitSignal(SignalName.FarDoorChosen)));
    }

    private void Knock(Quest quest)
    {
        var enter = ("yard.enter", (Action)(() => EmitSignal(SignalName.Entered, quest.Id)));
        if (_progress.IsFinished(quest.Id))
        {
            var state = _progress.OutcomeOf(quest) == QuestOutcome.Light ? "yard.light" : "yard.dark";
            Say(state, quest.Name);
            if (quest.Enemy is not null)
            {
                Offer(("yard.memory", () => EmitSignal(SignalName.MemoryChosen, quest.Id)));
            }
        }
        else if (_progress.CheckpointOf(quest.Id) is not null)
        {
            Say("yard.started", quest.Name);
            Offer(("yard.resume", enter.Item2));
        }
        else
        {
            Say("yard.new", quest.Name);
            Offer(enter);
        }
    }

    private void Say(string key, string name = "")
    {
        Kit.Clear(_choices);
        _words.Text = string.Format(_data.Text(key), name);
    }

    private void Offer(params (string Key, Action Pressed)[] options)
    {
        const float width = 340;
        var left = (Kit.Screen.X - options.Length * (width + 20) + 20) / 2;
        foreach (var (index, option) in options.Index())
        {
            Kit.Button(_data.Text(option.Key), option.Pressed, 28)
                .At(left + index * (width + 20), 964, width, 66).In(_choices);
        }
    }
}
