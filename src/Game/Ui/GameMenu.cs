using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DoomedMasters.Core.State;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Меню поверх игры: пауза, история, сохранение, загрузка и настройки.</summary>
public partial class GameMenu : Control
{
    private const float Left = 560;
    private const float Wide = 800;

    private readonly GameData _data;
    private readonly MenuPage _start;
    private readonly IReadOnlyList<string> _history;
    private readonly bool _canSave;
    private readonly bool _canLeaveToYard;
    private readonly string _hero;
    private MenuPage _page;
    private Control _body = null!;

    public GameMenu(
        GameData data,
        MenuPage start,
        IReadOnlyList<string> history,
        bool canSave,
        bool canLeaveToYard,
        string hero)
    {
        (_data, _start, _history) = (data, start, history);
        (_canSave, _canLeaveToYard, _hero) = (canSave, canLeaveToYard, hero);
    }

    [Signal]
    public delegate void ClosedEventHandler();

    [Signal]
    public delegate void YardChosenEventHandler();

    [Signal]
    public delegate void TitleChosenEventHandler();

    [Signal]
    public delegate void SaveChosenEventHandler(string slot);

    [Signal]
    public delegate void LoadChosenEventHandler(string slot);

    public override void _Ready()
    {
        this.At(0, 0, Kit.Screen.X, Kit.Screen.Y);
        new ColorRect { Color = new Color(Kit.Ink, 0.95f) }
            .At(0, 0, Kit.Screen.X, Kit.Screen.Y).In(this);
        _body = new Control { MouseFilter = MouseFilterEnum.Ignore }.In(this);
        Open(_start);
    }

    /// <summary>Возвращает на страницу назад, а с первой закрывает меню.</summary>
    public void Back()
    {
        if (_page == _start)
        {
            EmitSignal(SignalName.Closed);
            return;
        }

        Open(_start);
    }

    /// <summary>Перерисовывает страницу, например после записи в ячейку.</summary>
    public void Refresh(string message)
    {
        Open(_page);
        Kit.Text(message, 28, Kit.Gold, Kit.Italic, HorizontalAlignment.Center)
            .At(Left - 200, 880, Wide + 400, 80).In(_body);
    }

    private void Open(MenuPage page)
    {
        _page = page;
        Kit.Clear(_body);
        switch (page)
        {
            case MenuPage.Pause:
                BuildPause();
                break;
            case MenuPage.History:
                BuildHistory();
                break;
            case MenuPage.Save:
                BuildSlots("pause.save", isSaving: true);
                break;
            case MenuPage.Load:
                BuildSlots("pause.load", isSaving: false);
                break;
            case MenuPage.Settings:
                BuildSettings();
                break;
        }
    }

    private void BuildPause()
    {
        Title("pause.title");
        var y = 230f;
        Row("pause.resume", () => EmitSignal(SignalName.Closed));
        if (_history.Count > 0)
        {
            Row("pause.history", () => Open(MenuPage.History));
        }

        if (_canSave)
        {
            Row("pause.save", () => Open(MenuPage.Save));
        }

        Row("pause.load", () => Open(MenuPage.Load));
        Row("pause.settings", () => Open(MenuPage.Settings));
        if (_canLeaveToYard)
        {
            Row("pause.yard", () => EmitSignal(SignalName.YardChosen));
        }

        Row("pause.quit", () => EmitSignal(SignalName.TitleChosen));
        var note = _data.Text(_canSave ? "pause.note" : "title.jumps.note");
        Kit.Text(note, 24, Kit.Faded, Kit.Italic, HorizontalAlignment.Center)
            .At(Left, y + 10, Wide, 40).In(_body);

        void Row(string key, Action pressed)
        {
            Kit.Button(_data.Text(key, _hero), pressed, 32).At(Left + 100, y, Wide - 200, 74).In(_body);
            y += 90;
        }
    }

    private void BuildHistory()
    {
        Title("pause.history");
        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        }.At(310, 190, 1300, 730).In(_body);
        var list = Kit.Text(string.Join("\n\n", _history), 28);
        list.CustomMinimumSize = new Vector2(1260, 0);
        list.In(scroll);
        AddBack();
        ScrollDown(scroll);
    }

    private async void ScrollDown(ScrollContainer scroll)
    {
        // Высота текста известна только после раскладки
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (IsInstanceValid(scroll) && scroll.IsInsideTree())
        {
            scroll.ScrollVertical = (int)scroll.GetVScrollBar().MaxValue;
        }
    }

    private void BuildSlots(string title, bool isSaving)
    {
        Title(title);
        var slots = Enumerable.Range(1, SaveStore.Slots).Select(i => $"slot{i}");
        var y = 230f;
        foreach (var slot in isSaving ? slots : AutoSaves.Keys.Concat(slots))
        {
            var (about, isUsable) = Describe(slot);
            var button = Kit.Button(
                    $"{SlotName(slot)}\n{about}",
                    () => EmitSignal(isSaving ? SignalName.SaveChosen : SignalName.LoadChosen, slot),
                    28)
                .At(Left, y, Wide, 112).In(_body);
            button.Disabled = !isSaving && !isUsable;
            y += 130;
        }

        if (isSaving)
        {
            Kit.Text(_data.Text("save.note"), 24, Kit.Faded, Kit.Italic, HorizontalAlignment.Center)
                .At(Left, y, Wide, 80).In(_body);
        }

        AddBack();
    }

    /// <summary>Автосохранения всех рутов: файл и имя писателя.</summary>
    private Dictionary<string, string> AutoSaves => _data.Authors.Where(a => a.Open)
        .ToDictionary(a => a.Route!.AutoSave, a => a.Name);

    private string SlotName(string slot) => AutoSaves.TryGetValue(slot, out var author)
        ? string.Format(_data.Text("save.auto"), author)
        : string.Format(_data.Text("save.slot"), slot[^1]);

    private (string About, bool IsUsable) Describe(string slot)
    {
        try
        {
            if (SaveStore.Read(slot) is not { } save)
            {
                return (_data.Text("save.empty"), false);
            }

            var place = _data.Quests.FirstOrDefault(q => q.Id == save.Current)?.Name
                ?? _data.Text("save.yard", save.Hero);
            var author = _data.Authors.FirstOrDefault(a => a.Id == save.Hero)?.Name;
            return ($"{author}. {place}, {save.SavedAt:dd.MM.yyyy HH:mm}", true);
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            return (_data.Text("save.broken"), false);
        }
    }

    private void BuildSettings()
    {
        Title("title.settings");
        Slide("settings.volume", 260, 0, 1, Settings.Volume, value => Settings.Volume = value);
        Slide("settings.speed", 400, 25, 160, Settings.TextSpeed, v => Settings.TextSpeed = v);
        var state = _data.Text(Settings.Fullscreen ? "settings.on" : "settings.off");
        Kit.Button($"{_data.Text("settings.fullscreen")}: {state}", () =>
        {
            Settings.Fullscreen = !Settings.Fullscreen;
            Settings.Save();
            Open(MenuPage.Settings);
        }, 30).At(Left, 550, Wide, 76).In(_body);
        AddBack();
    }

    private void Slide(
        string key, float y, float min, float max, float value, Action<float> changed)
    {
        Kit.Text(_data.Text(key), 30).At(Left, y, 400, 44).In(_body);
        var slider = new HSlider
        {
            MinValue = min,
            MaxValue = max,
            Step = (max - min) / 20,
            Value = value,
            FocusMode = FocusModeEnum.None,
        }.At(Left, y + 52, Wide, 40).In(_body);
        slider.ValueChanged += now => changed((float)now);
        slider.DragEnded += _ => Settings.Save();
    }

    private void Title(string key) =>
        Kit.Text(_data.Text(key), 58, Kit.Gold, Kit.Bold, HorizontalAlignment.Center)
            .At(0, 90, Kit.Screen.X, 84).In(_body);

    private void AddBack() =>
        Kit.Button(_data.Text("common.back"), Back, 30).At(810, 966, 300, 66).In(_body);
}
