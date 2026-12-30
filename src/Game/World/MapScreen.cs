using System;
using System.Collections.Generic;
using System.Linq;
using DoomedMasters.Core.State;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.World;

/// <summary>Карта: десять миров как созвездие, линиями связаны те, кто друг другу дорог.</summary>
public partial class MapScreen(GameData data, RouteProgress progress) : Control
{
    private static readonly Vector2 Card = new(190, 250);
    private static readonly Color Gone = new(0.32f, 0.16f, 0.18f);

    // Связанные стоят рядом, чтобы линии не пересекались
    private static readonly Dictionary<string, Vector2> Places = new()
    {
        ["tolstoy"] = new(170, 130),
        ["dostoevsky"] = new(520, 190),
        ["gogol"] = new(870, 120),
        ["bulgakov"] = new(1220, 180),
        ["gorky"] = new(1560, 130),
        ["goncharov"] = new(150, 490),
        ["chekhov"] = new(500, 540),
        ["pushkin"] = new(860, 480),
        ["lermontov"] = new(1210, 540),
        ["andreev"] = new(1570, 490),
    };

    private Label _name = null!;
    private Label _about = null!;
    private Control _choice = null!;
    private ReferenceRect _frame = null!;

    [Signal]
    public delegate void WorldChosenEventHandler(string author);

    [Signal]
    public delegate void MenuChosenEventHandler();

    public override void _Ready()
    {
        this.At(0, 0, Kit.Screen.X, Kit.Screen.Y);
        Kit.Text(data.Text("map.title"), 44, Kit.Gold, Kit.Bold, HorizontalAlignment.Center)
            .At(300, 26, 1320, 62).In(this);
        Kit.Button(data.Text("yard.menu"), () => EmitSignal(SignalName.MenuChosen), 24)
            .At(40, 30, 180, 54).In(this);
        foreach (var bond in data.Relations.Bonds)
        {
            Connect(bond);
        }

        foreach (var author in data.Authors.Where(a => a.Open))
        {
            AddCard(author);
        }

        _frame = new ReferenceRect
        {
            BorderColor = Kit.Gold,
            BorderWidth = 3,
            EditorOnly = false,
            MouseFilter = MouseFilterEnum.Ignore,
            Visible = false,
        }.At(0, 0, Card.X + 8, Card.Y + 8).In(this);
        Kit.Plate(0.9f).At(360, 838, 1200, 212).In(this);
        _name = Kit.Text("", 36, Kit.Gold, Kit.Bold).At(400, 852, 700, 50).In(this);
        var others = data.Authors.Where(a => a.Open && a.Id != progress.Hero).ToArray();
        var settled = others.Count(a => progress.Travels.FateOf(a.Id) is Fate.Ally or Fate.Destroyed);
        _about = Kit.Text(string.Format(data.Text("map.hello"), settled, others.Length), 28).At(400, 906, 760, 130).In(this);
        _choice = new Control { MouseFilter = MouseFilterEnum.Ignore }.In(this);
    }

    private void Connect(Pair bond)
    {
        var isWhole = new[] { bond.First, bond.Second }
            .All(id => progress.Travels.FateOf(id) != Fate.Destroyed);
        new Line2D
        {
            Points = [Places[bond.First] + Card / 2, Places[bond.Second] + Card / 2],
            Width = 3,
            DefaultColor = isWhole ? new Color(Kit.Gold, 0.5f) : new Color(Kit.Blood, 0.35f),
        }.In(this);
    }

    private void AddCard(Author author)
    {
        var place = Places[author.Id];
        var fate = progress.Travels.FateOf(author.Id);
        Kit.Plate(0.75f, fate == Fate.Ally ? Kit.Gold : null).At(place.X, place.Y, Card.X, Card.Y).In(this);
        var card = new Control { ClipContents = true, MouseDefaultCursorShape = CursorShape.PointingHand }
            .At(place.X, place.Y, Card.X, Card.Y).In(this);
        var picture = new Portrait().At(-10, 8, 210, 280).In(card);
        picture.Show(author.Id);
        picture.Modulate = fate == Fate.Destroyed ? Gone : Colors.White;
        new ColorRect { Color = new Color(Kit.Ink, 0.8f), MouseFilter = MouseFilterEnum.Ignore }
            .At(0, Card.Y - 66, Card.X, 66).In(card);
        Kit.Text(author.Name, 24, Kit.Gold, Kit.Bold, HorizontalAlignment.Center)
            .At(0, Card.Y - 64, Card.X, 32).In(card);
        Kit.Text(StateOf(author.Id), 20, Kit.Paper, Kit.Italic, HorizontalAlignment.Center)
            .At(0, Card.Y - 32, Card.X, 28).In(card);
        // Прозрачная кнопка: по ней щёлкает и игрок, и проверочный прогон
        var press = Kit.Button(author.Name, () => Choose(author), 24)
            .At(place.X, place.Y, Card.X, Card.Y).In(this);
        press.SelfModulate = Colors.Transparent;
        press.FocusEntered += () => Frame(author);
    }

    private string StateOf(string author) => author == progress.Hero ? data.Text("map.state.home")
        : progress.Travels.FateOf(author) switch
        {
            Fate.Ally => data.Text("map.state.ally"),
            Fate.Broken => data.Text("map.state.broken"),
            Fate.Destroyed => data.Text("map.state.destroyed"),
            _ when !progress.Travels.HasMet(author) => data.Text("map.state.unknown"),
            _ => string.Format(data.Text("map.state.light"),
                Crossroads.LightBooks(data, progress, author), data.QuestsOf(author).Count()),
        };

    private void Frame(Author author)
    {
        _frame.Position = Places[author.Id] - new Vector2(4, 4);
        _frame.Visible = true;
    }

    private void Choose(Author author)
    {
        Frame(author);
        _name.Text = $"{author.Name}. {author.Idea}";
        _about.Text = author.Description;
        Kit.Clear(_choice);
        var key = author.Id == progress.Hero ? "map.home" : "map.enter";
        Kit.Button(data.Text(key), () => EmitSignal(SignalName.WorldChosen, author.Id), 30)
            .At(1200, 906, 320, 84).In(_choice);
    }
}
