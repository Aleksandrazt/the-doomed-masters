using System;
using System.IO;
using System.Linq;
using DoomedMasters.Core.State;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.World;

/// <summary>Экран выбора писателя.</summary>
public partial class TitleScreen : Control
{
    private const float CardWidth = 162;
    private static readonly Color Locked = new(0.16f, 0.14f, 0.22f);

    private readonly GameData _data;
    private readonly bool _canJump;
    private Label _name = null!;
    private Label _idea = null!;
    private Label _about = null!;
    private Control _dialog = null!;
    private Control _jumps = null!;
    private Control _buttons = null!;
    private ReferenceRect _frame = null!;
    private readonly Gallery _gallery;
    private Author _chosen;

    /// <param name="data">Данные игры.</param>
    /// <param name="gallery">Какие финалы уже видели.</param>
    /// <param name="canJump">Показывать ли переход к сцене: он нужен для проверки, а игроку раскрыл бы сюжет.</param>
    public TitleScreen(GameData data, Gallery gallery, bool canJump) =>
        (_data, _gallery, _canJump, _chosen) = (data, gallery, canJump, LastPlayed(data));

    [Signal]
    public delegate void StartedEventHandler(string author);

    [Signal]
    public delegate void ContinuedEventHandler(string slot);

    [Signal]
    public delegate void MenuChosenEventHandler(int page);

    [Signal]
    public delegate void JumpedEventHandler(int index);

    [Signal]
    public delegate void IntroChosenEventHandler();

    [Signal]
    public delegate void MeetingRehearsedEventHandler(string author, int kind);

    public override void _Ready()
    {
        this.At(0, 0, Kit.Screen.X, Kit.Screen.Y);
        Centered(_data.Text("title"), 84, Kit.Paper, Kit.Bold, 60);
        Centered(_data.Text("title.epigraph"), 34, Kit.Gold, Kit.Italic, 168);
        Centered(_data.Text("title.prompt"), 30, Kit.Faded, Kit.Regular, 250);

        var left = (Kit.Screen.X - _data.Authors.Count * CardWidth) / 2;
        foreach (var (index, author) in _data.Authors.Index())
        {
            AddCard(author, left + index * CardWidth);
        }

        _frame = new ReferenceRect
        {
            BorderColor = Kit.Gold,
            BorderWidth = 3,
            EditorOnly = false,
            MouseFilter = MouseFilterEnum.Ignore,
        }.At(0, 316, CardWidth - 2, 318).In(this);

        Kit.Plate().At(460, 660, 1000, 210).In(this);
        _name = Kit.Text("", 42, Kit.Gold, Kit.Bold).At(500, 680, 500, 60).In(this);
        _idea = Kit.Text("", 32, Kit.Paper, Kit.Italic, HorizontalAlignment.Right)
            .At(960, 688, 460, 50).In(this);
        _about = Kit.Text("", 30).At(500, 750, 920, 110).In(this);
        BuildCorners();
        _buttons = new Control { MouseFilter = MouseFilterEnum.Ignore }.In(this);
        _jumps = new Control { MouseFilter = MouseFilterEnum.Ignore, Visible = false }.In(this);
        Choose(_chosen);
    }

    /// <summary>Кто играл последним, тот и выбран сначала.</summary>
    private static Author LastPlayed(GameData data) => data.Authors.Where(a => a.Open)
        .MaxBy(a => CheckAutoSave(a).SavedAt)!;

    /// <summary>Выбирает писателя: кнопки внизу и список сцен теперь о нём.</summary>
    private void Choose(Author author)
    {
        _chosen = author;
        LookAt(author);
        Kit.Clear(_buttons);
        BuildButtons();
    }

    private void AddCard(Author author, float x)
    {
        var card = new Control().At(x, 320, CardWidth - 6, 310).In(this);
        card.ClipContents = true;
        var picture = new Portrait().At(-37, 10, 230, 306).In(card);
        picture.Show(author.Id);
        picture.Modulate = author.Open ? Colors.White : Locked;
        var name = Kit.Text(author.Name, 23, author.Open ? Kit.Gold : Kit.Faded, null,
            HorizontalAlignment.Center).At(0, 274, CardWidth - 6, 34);
        var strip = new ColorRect
        {
            Color = new Color(Kit.Ink, 0.75f),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        strip.At(0, 268, CardWidth - 6, 42).In(card);
        name.In(card);
        foreach (var (place, ending) in _gallery.Of(author.Id).Index())
        {
            new ColorRect { Color = RouteEndScreen.ColorOf(ending), MouseFilter = MouseFilterEnum.Ignore }
                .At(8 + place * 24, 8, 18, 18).In(card);
        }

        // Прозрачная кнопка поверх картинки: до неё доходят и мышь, и стрелки
        var press = Kit.Button(author.Name, () => Choose(author), 23)
            .At(x, 320, CardWidth - 6, 310).In(this);
        press.SelfModulate = Colors.Transparent;
        press.Disabled = !author.Open;
        press.Hover(() => LookAt(author), () => LookAt(_chosen));
        press.Pressed += () =>
        {
            // Рамка бывает только у того, кто ходит стрелками: ведём его сразу к началу игры
            if (press.HasFocus() && _buttons.GetChildren().OfType<Button>().FirstOrDefault(b => !b.Disabled) is { } next)
            {
                next.FocusMode = FocusModeEnum.Click;
                next.GrabFocus();
            }
        };
    }

    /// <summary>Рассказывает о писателе. Если он ещё не выбран, кнопки внизу не о нём и потому гаснут.</summary>
    private void LookAt(Author author)
    {
        Describe(author);
        _frame.Position = FrameOf(author);
        _buttons.Modulate = author == _chosen ? Colors.White : new Color(1, 1, 1, 0.35f);
    }

    private Vector2 FrameOf(Author author) => new(
        ((Kit.Screen.X - _data.Authors.Count * CardWidth) / 2)
            + (_data.Authors.Index().Single(pair => pair.Item == author).Index * CardWidth) - 2, 316);

    private void Describe(Author author)
    {
        _name.Text = author.Name;
        _idea.Text = author.Idea;
        var seen = _gallery.Of(author.Id)
            .Select(e => _data.Text($"ending.{e.ToString().ToLowerInvariant()}").ToLowerInvariant()).ToArray();
        var endings = seen.Length == 0 ? "" : " " + string.Format(_data.Text("title.endings"), string.Join(", ", seen));
        _about.Text = author.Open
            ? author.Description + endings
            : $"{author.Description} {_data.Text("title.locked")}.";
    }

    private void BuildButtons()
    {
        var (savedAt, isBroken) = CheckAutoSave(_chosen);
        var canRescue = isBroken && SaveStore.CanRescue(_chosen.Route!.AutoSave);
        var hasSave = savedAt is not null;
        var x = hasSave || isBroken ? 960f : 710f;
        if (hasSave || isBroken)
        {
            var text = _data.Text("title.continue");
            var resume = Kit.Button(
                    canRescue ? _data.Text("title.rescue") : isBroken ? $"{text}: {_data.Text("save.broken")}" : text,
                    () => EmitSignal(SignalName.Continued, _chosen.Route!.AutoSave), isBroken ? 24 : 34)
                .At(440, 890, 500, 76).In(_buttons);
            resume.Disabled = isBroken && !canRescue;
        }

        Kit.Button(string.Format(_data.Text("title.new"), _chosen.Name), Start, 32)
            .At(x + 20, 890, 500, 76).In(_buttons);
    }

    private void BuildCorners()
    {
        if (_canJump)
        {
            Small("title.jumps", 280, 280, ShowJumps);
        }

        Small("title.load", 40, 220, () => EmitSignal(SignalName.MenuChosen, (int)MenuPage.Load));
        Small("title.intro", 1230, 170, () => EmitSignal(SignalName.IntroChosen));
        Small("title.settings", 1420, 220,
            () => EmitSignal(SignalName.MenuChosen, (int)MenuPage.Settings));
        Small("title.quit", 1660, 220, () => GetTree().Quit());
        Centered(_data.Text("title.demo"), 22, Kit.Faded, Kit.Regular, 1012);

        void Small(string key, float left, float width, Action pressed) =>
            Kit.Button(_data.Text(key), pressed, 24).At(left, 1000, width, 54).In(this);
    }

    private static (DateTime? SavedAt, bool IsBroken) CheckAutoSave(Author author)
    {
        try
        {
            var slot = author.Route!.AutoSave;
            var savedAt = SaveStore.Read(slot)?.SavedAt;
            // Основного файла нет, но цела прошлая запись: прохождение ещё можно вернуть
            return (savedAt, savedAt is null && SaveStore.CanRescue(slot));
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            return (null, true);
        }
    }

    /// <summary>Начинает заново, но сначала спрашивает, если есть что потерять.</summary>
    private void Start()
    {
        var (savedAt, isBroken) = CheckAutoSave(_chosen);
        if (savedAt is null && !isBroken)
        {
            EmitSignal(SignalName.Started, _chosen.Id);
            return;
        }

        _dialog = Shade().In(this);
        Kit.Plate(0.97f, Kit.Gold).At(560, 380, 800, 290).In(_dialog);
        var warning = string.Format(
            _data.Text(isBroken ? "title.new.broken" : "title.new.warning"), _chosen.Name);
        Kit.Text(warning, 32, null, null, HorizontalAlignment.Center)
            .At(600, 410, 720, 130).In(_dialog);
        Kit.Button(_data.Text("common.yes"), () => EmitSignal(SignalName.Started, _chosen.Id), 30)
            .At(600, 570, 350, 70).In(_dialog);
        Kit.Button(_data.Text("common.no"), () => _dialog.QueueFree(), 30)
            .At(970, 570, 350, 70).In(_dialog);
    }

    /// <summary>Закрывает то, что открыто поверх выбора писателя.</summary>
    public void Back()
    {
        if (IsInstanceValid(_dialog))
        {
            _dialog.QueueFree();
        }
        else
        {
            _jumps.Visible = false;
        }
    }

    /// <summary>Список сцен выбранного писателя столбцами по книгам.</summary>
    private void ShowJumps()
    {
        const float width = 450;
        Kit.Clear(_jumps);
        _jumps.Visible = true;
        Shade().In(_jumps);
        var x = 40f;
        var own = _data.Jumps.Index().Where(pair => _data.AuthorOf(pair.Item) == _chosen.Id);
        foreach (var group in own.GroupBy(pair => pair.Item.Group))
        {
            Kit.Text(group.Key, 26, Kit.Gold, Kit.Bold, HorizontalAlignment.Center)
                .At(x, 70, width, 40).In(_jumps);
            foreach (var (row, (index, jump)) in group.Index())
            {
                Kit.Button(jump.Name, () => EmitSignal(SignalName.Jumped, index), 22)
                    .At(x, 126 + row * 76, width, 64).In(_jumps);
            }

            x += width + 10;
        }

        Kit.Text(_data.Text("title.jumps.note"), 26, Kit.Faded, Kit.Italic,
            HorizontalAlignment.Center).At(0, 910, Kit.Screen.X, 40).In(_jumps);
        Kit.Button(_data.Text("title.back"), () => _jumps.Visible = false, 28)
            .At(810, 966, 300, 62).In(_jumps);
        Kit.Button(_data.Text("title.meetings"), ShowMeetings, 26)
            .At(1540, 966, 340, 62).In(_jumps);
    }

    /// <summary>Встречи и финалы, чтобы проверять их без долгого прохождения.</summary>
    private void ShowMeetings()
    {
        Kit.Clear(_jumps);
        Shade().In(_jumps);
        Kit.Text($"{_data.Text("title.meetings")}: {_chosen.Name}", 40, Kit.Gold, Kit.Bold,
            HorizontalAlignment.Center).At(0, 150, Kit.Screen.X, 60).In(_jumps);
        foreach (var kind in Enum.GetValues<Rehearsal>())
        {
            Kit.Button(_data.Text($"title.meetings.{kind.ToString().ToLowerInvariant()}"),
                () => EmitSignal(SignalName.MeetingRehearsed, _chosen.Id, (int)kind), 28)
                .At(560, 270 + (int)kind * 100, 800, 80).In(_jumps);
        }

        Kit.Text(_data.Text("title.jumps.note"), 26, Kit.Faded, Kit.Italic,
            HorizontalAlignment.Center).At(0, 910, Kit.Screen.X, 40).In(_jumps);
        Kit.Button(_data.Text("title.back"), ShowJumps, 28).At(810, 966, 300, 62).In(_jumps);
    }

    private static Control Shade()
    {
        var shade = new Control().At(0, 0, Kit.Screen.X, Kit.Screen.Y);
        new ColorRect { Color = new Color(Kit.Ink, 0.93f) }
            .At(0, 0, Kit.Screen.X, Kit.Screen.Y).In(shade);
        return shade;
    }

    private void Centered(string text, int size, Color color, Font font, float y) =>
        Kit.Text(text, size, color, font, HorizontalAlignment.Center)
            .At(0, y, Kit.Screen.X, size * 1.4f).In(this);
}
