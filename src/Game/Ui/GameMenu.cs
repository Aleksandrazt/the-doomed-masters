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
    private const float SlotsTop = 230;
    private const float SlotStep = 130;
    private const float SlotsMargin = 90;
    private const float SlotsGap = 24;
    private const int SlotsInColumn = 5;
    private const int HistoryStep = 90;

    private readonly GameData _data;
    private readonly MenuPage _start;
    private readonly IReadOnlyList<string> _history;
    private readonly bool _canSave;
    private readonly bool _canLeaveToYard;
    private readonly string _hero;
    private readonly bool _isIntro;
    private readonly bool _isDuel;
    private ScrollContainer? _scroll;
    private MenuPage _page;
    private Control _body = null!;

    public GameMenu(
        GameData data,
        MenuPage start,
        IReadOnlyList<string> history,
        bool canSave,
        bool canLeaveToYard,
        string hero,
        bool isIntro,
        bool isDuel)
    {
        (_data, _start, _history, _isIntro, _isDuel) = (data, start, history, isIntro, isDuel);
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

    [Signal]
    public delegate void SettingsChangedEventHandler();

    public override void _Ready()
    {
        this.At(0, 0, Kit.Screen.X, Kit.Screen.Y);
        new ColorRect { Color = new Color(Kit.Ink, 0.95f) }
            .At(0, 0, Kit.Screen.X, Kit.Screen.Y).In(this);
        _body = new Control { MouseFilter = MouseFilterEnum.Ignore }.In(this);
        Open(_start);
    }

    /// <summary>Историю листают и стрелками: сюда доходят те, что не понадобились кнопкам.</summary>
    public override void _UnhandledKeyInput(InputEvent input)
    {
        if (_page == MenuPage.History && input is InputEventKey { Pressed: true } key && _scroll is not null)
        {
            _scroll.ScrollVertical += key.Keycode switch
            {
                Key.Up => -HistoryStep,
                Key.Down => HistoryStep,
                Key.Pageup => -HistoryStep * 7,
                Key.Pagedown => HistoryStep * 7,
                _ => 0,
            };
        }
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

        // Загрузка посреди дуэли отменила бы проигрыш
        if (!_isDuel)
        {
            Row("pause.load", () => Open(MenuPage.Load));
        }

        Row("pause.settings", () => Open(MenuPage.Settings));
        if (_canLeaveToYard)
        {
            Row("pause.yard", () => EmitSignal(SignalName.YardChosen));
        }

        Row("pause.quit", () => EmitSignal(SignalName.TitleChosen));
        var note = _data.Text(_isDuel ? "pause.note.duel" : _canSave ? "pause.note" : _isIntro ? "pause.note.intro" : "title.jumps.note");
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
        var scroll = _scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        }.At(310, 190, 1300, 730).In(_body);
        var list = Kit.Text(string.Join("\n\n", _history), Mathf.RoundToInt(28 * Settings.TextScale));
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
        string[] slots = [.. Enumerable.Range(1, SaveStore.Slots).Select(i => $"slot{i}")];
        if (isSaving)
        {
            Column(slots, Left, Wide);
            Kit.Text(_data.Text("save.note"), 24, Kit.Faded, Kit.Italic, HorizontalAlignment.Center)
                .At(Left, SlotsTop + slots.Length * SlotStep, Wide, 80).In(_body);
        }
        else
        {
            // Автосохранений больше, чем входит в один столбец, поэтому свои ячейки стоят отдельно слева
            string[] own = File.Exists(SaveStore.PathOf(SaveStore.BeforeTalk)) ? [.. slots, SaveStore.BeforeTalk] : slots;
            string[][] columns = [own, .. AutoSaves.Keys.Chunk(SlotsInColumn)];
            var width = (Kit.Screen.X - 2 * SlotsMargin - (columns.Length - 1) * SlotsGap) / columns.Length;
            foreach (var (index, column) in columns.Index())
            {
                Column(column, SlotsMargin + index * (width + SlotsGap), width);
            }
        }

        AddBack();

        void Column(string[] column, float x, float width)
        {
            foreach (var (row, slot) in column.Index())
            {
                Slot(slot).At(x, SlotsTop + row * SlotStep, width, SlotStep - 18).In(_body);
            }
        }

        void Press(string slot)
        {
            if (isSaving)
            {
                EmitSignal(SignalName.SaveChosen, slot);
            }
            else if (WhoIsNewer(slot) is { } author)
            {
                AskOlder(slot, author);
            }
            else
            {
                EmitSignal(SignalName.LoadChosen, slot);
            }
        }

        Button Slot(string slot)
        {
            var (about, isUsable) = Describe(slot);
            var button = Kit.Button(
                    $"{SlotName(slot)}\n{about}",
                    () => Press(slot),
                    24);
            button.Disabled = !isSaving && !isUsable;
            return button;
        }
    }

    /// <summary>Загруженная ячейка сразу ведёт автосохранение за собой, и о потере нового предупреждают.</summary>
    private void AskOlder(string slot, string author)
    {
        var dialog = new ColorRect { Color = new Color(Kit.Ink, 0.7f) }
            .At(0, 0, Kit.Screen.X, Kit.Screen.Y).In(_body);
        Kit.Plate(0.97f, Kit.Gold).At(Left, 380, Wide, 290).In(dialog);
        Kit.Text(string.Format(_data.Text("save.older"), author), 30, null, null, HorizontalAlignment.Center)
            .At(Left + 40, 410, Wide - 80, 140).In(dialog);
        Kit.Button(_data.Text("save.older.yes"), () => EmitSignal(SignalName.LoadChosen, slot), 30)
            .At(Left + 40, 570, 350, 70).In(dialog);
        Kit.Button(_data.Text("common.no"), dialog.QueueFree, 30)
            .At(Left + 410, 570, 350, 70).In(dialog);
    }

    /// <summary>Чьё автосохранение новее этой ячейки; null, если загрузка ничего не отнимет.</summary>
    private string? WhoIsNewer(string slot)
    {
        try
        {
            return SaveStore.Read(slot) is { } save
                && _data.Authors.FirstOrDefault(a => a.Id == save.Hero && a.Route is not null) is { } author
                && SaveStore.Read(author.Route!.AutoSave) is { } auto && auto.SavedAt > save.SavedAt
                    ? author.Name
                    : null;
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            return null;
        }
    }

    /// <summary>Автосохранения всех рутов: файл и имя писателя.</summary>
    private Dictionary<string, string> AutoSaves => _data.Authors.Where(a => a.Open)
        .ToDictionary(a => a.Route!.AutoSave, a => a.Name);

    private string SlotName(string slot) => AutoSaves.TryGetValue(slot, out var author)
        ? string.Format(_data.Text("save.auto"), author)
        : slot == SaveStore.BeforeTalk ? _data.Text("save.before_talk")
        : string.Format(_data.Text("save.slot"), slot[^1]);

    private (string About, bool IsUsable) Describe(string slot)
    {
        try
        {
            if (SaveStore.Read(slot) is not { } save)
            {
                return SaveStore.CanRescue(slot)
                    ? (_data.Text("save.rescue"), true)
                    : (_data.Text("save.empty"), false);
            }

            if (_data.Authors.FirstOrDefault(a => a.Id == save.Hero) is not { } author)
            {
                return (_data.Text("save.broken"), false);
            }

            var place = save.Current == RouteProgress.Prologue ? _data.Text("save.prologue")
                : _data.Quests.FirstOrDefault(q => q.Id == save.Current)?.Name
                ?? (_data.Authors.FirstOrDefault(a => a.Id == save.Travels.Place) is { } host
                    ? string.Format(_data.Text("save.guest"), host.Name)
                    : _data.Text("save.yard", save.Hero));
            return ($"{author.Name}. {place}\n{save.SavedAt:dd.MM.yyyy HH:mm}", true);
        }
        catch (InvalidDataException) when (SaveStore.CanRescue(slot))
        {
            return (_data.Text("save.rescue"), true);
        }
        catch (InvalidDataException error)
        {
            // Испорченный файл и файл из новой версии игры: это разные беды, и причину называет само исключение
            return (error.Message, false);
        }
        catch (IOException)
        {
            return (_data.Text("save.broken"), false);
        }
    }

    private void BuildSettings()
    {
        Title("title.settings");
        Slide("settings.volume", 200, 0, 1, Settings.Volume, value => Settings.Volume = value);
        Slide("settings.speed", 310, Settings.SlowestText, Settings.FastestText, Settings.TextSpeed, v => Settings.TextSpeed = v);
        Switch(430, "settings.text_size", $"{Mathf.RoundToInt(Settings.TextScale * 100)}%", () =>
        {
            var now = Array.FindIndex(Settings.TextScales, s => Mathf.IsEqualApprox(s, Settings.TextScale));
            Settings.TextScale = Settings.TextScales[(now + 1) % Settings.TextScales.Length];
        });
        Switch(520, "settings.skip", _data.Text(Settings.SkipsSeenOnly ? "settings.skip.seen" : "settings.skip.all"),
            () => Settings.SkipsSeenOnly = !Settings.SkipsSeenOnly);
        Switch(610, "settings.fullscreen", _data.Text(Settings.Fullscreen ? "settings.on" : "settings.off"),
            () => Settings.Fullscreen = !Settings.Fullscreen);
        Kit.Text(_data.Text("settings.keys"), 24, Kit.Faded, null, HorizontalAlignment.Center)
            .At(Left - 200, 716, Wide + 400, 220).In(_body);
        AddBack();

        void Switch(float y, string key, string state, Action change) =>
            Kit.Button($"{_data.Text(key)}: {state}", () =>
            {
                change();
                EmitSignal(SignalName.SettingsChanged);
                Open(MenuPage.Settings);
            }, 30).At(Left, y, Wide, 76).In(_body);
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
        slider.ValueChanged += now =>
        {
            changed((float)now);
            EmitSignal(SignalName.SettingsChanged);
        };
    }

    private void Title(string key) =>
        Kit.Text(_data.Text(key), 58, Kit.Gold, Kit.Bold, HorizontalAlignment.Center)
            .At(0, 90, Kit.Screen.X, 84).In(_body);

    private void AddBack() =>
        Kit.Button(_data.Text("common.back"), Back, 30).At(810, 966, 300, 66).In(_body);
}
