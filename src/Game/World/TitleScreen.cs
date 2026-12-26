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
    private Label _name = null!;
    private Label _idea = null!;
    private Label _about = null!;
    private Control _dialog = null!;
    private Control _jumps = null!;

    public TitleScreen(GameData data) => _data = data;

    [Signal]
    public delegate void StartedEventHandler();

    [Signal]
    public delegate void ContinuedEventHandler();

    [Signal]
    public delegate void MenuChosenEventHandler(int page);

    [Signal]
    public delegate void JumpedEventHandler(int index);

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

        Kit.Plate().At(460, 660, 1000, 210).In(this);
        _name = Kit.Text("", 42, Kit.Gold, Kit.Bold).At(500, 680, 500, 60).In(this);
        _idea = Kit.Text("", 32, Kit.Paper, Kit.Italic, HorizontalAlignment.Right)
            .At(960, 688, 460, 50).In(this);
        _about = Kit.Text("", 30).At(500, 750, 920, 110).In(this);
        BuildButtons();
        BuildJumps();
        Describe(_data.Authors[0]);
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
        card.MouseEntered += () => Describe(author);
        card.GuiInput += input =>
        {
            if (author.Open && input is InputEventMouseButton { Pressed: true })
            {
                Start();
            }
        };
    }

    private void Describe(Author author)
    {
        _name.Text = author.Name;
        _idea.Text = author.Idea;
        _about.Text = author.Open
            ? author.Description
            : $"{author.Description} {_data.Text("title.locked")}.";
    }

    private void BuildButtons()
    {
        var (hasSave, isBroken) = CheckAutoSave();
        var x = hasSave || isBroken ? 960f : 710f;
        if (hasSave || isBroken)
        {
            var text = _data.Text("title.continue");
            var resume = Kit.Button(
                    isBroken ? $"{text}: {_data.Text("save.broken")}" : text,
                    () => EmitSignal(SignalName.Continued), isBroken ? 24 : 34)
                .At(440, 890, 500, 76).In(this);
            resume.Disabled = isBroken;
        }

        Kit.Button(_data.Text("title.new"), Start, 34).At(x + 20, 890, 500, 76).In(this);
        Small("title.jumps", 40, 280, () => _jumps.Visible = true);
        Small("title.load", 340, 220, () => EmitSignal(SignalName.MenuChosen, (int)MenuPage.Load));
        Small("title.settings", 1420, 220,
            () => EmitSignal(SignalName.MenuChosen, (int)MenuPage.Settings));
        Small("title.quit", 1660, 220, () => GetTree().Quit());
        Centered(_data.Text("title.demo"), 22, Kit.Faded, Kit.Regular, 1012);

        void Small(string key, float left, float width, Action pressed) =>
            Kit.Button(_data.Text(key), pressed, 24).At(left, 1000, width, 54).In(this);
    }

    private static (bool HasSave, bool IsBroken) CheckAutoSave()
    {
        try
        {
            return (SaveStore.Read(SaveStore.Auto) is not null, false);
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            return (false, true);
        }
    }

    /// <summary>Начинает заново, но сначала спрашивает, если есть что потерять.</summary>
    private void Start()
    {
        var (hasSave, isBroken) = CheckAutoSave();
        if (!hasSave && !isBroken)
        {
            EmitSignal(SignalName.Started);
            return;
        }

        _dialog = Shade().In(this);
        Kit.Plate(0.97f, Kit.Gold).At(560, 380, 800, 290).In(_dialog);
        var warning = _data.Text(isBroken ? "title.new.broken" : "title.new.warning");
        Kit.Text(warning, 32, null, null, HorizontalAlignment.Center)
            .At(600, 410, 720, 130).In(_dialog);
        Kit.Button(_data.Text("common.yes"), () => EmitSignal(SignalName.Started), 30)
            .At(600, 570, 350, 70).In(_dialog);
        Kit.Button(_data.Text("common.no"), () => _dialog.QueueFree(), 30)
            .At(970, 570, 350, 70).In(_dialog);
    }

    /// <summary>Список сцен столбцами по книгам.</summary>
    private void BuildJumps()
    {
        const float width = 360;
        _jumps = Shade().In(this);
        _jumps.Visible = false;
        var x = 40f;
        foreach (var group in _data.Jumps.Index().GroupBy(pair => pair.Item.Group))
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
