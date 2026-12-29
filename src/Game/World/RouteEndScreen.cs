using System.Linq;
using DoomedMasters.Core.State;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.World;

/// <summary>Экран между прохождениями: чем кончился рут и какие финалы ещё не видели.</summary>
public partial class RouteEndScreen(GameData data, RouteProgress progress, Gallery gallery) : Control
{
    private const float Row = 58;

    [Signal]
    public delegate void NextChosenEventHandler();

    [Signal]
    public delegate void StayChosenEventHandler();

    public override void _Ready()
    {
        this.At(0, 0, Kit.Screen.X, Kit.Screen.Y);
        var hero = data.Author(progress.Hero);
        var ending = progress.Travels.Ending!.Value;
        Kit.Text(NameOf(ending), 72, ColorOf(ending), Kit.Bold, HorizontalAlignment.Center)
            .At(0, 36, Kit.Screen.X, 96).In(this);
        Kit.Text(string.Format(data.Text("end.hero"), hero.Name, hero.Idea), 30, Kit.Faded, Kit.Italic,
            HorizontalAlignment.Center).At(0, 134, Kit.Screen.X, 44).In(this);
        ShowFates();
        ShowGallery();
        Kit.Button(data.Text("end.next"), () => EmitSignal(SignalName.NextChosen), 32)
            .At(430, 950, 520, 80).In(this);
        Kit.Button(data.Text("end.stay"), () => EmitSignal(SignalName.StayChosen), 32)
            .At(970, 950, 520, 80).In(this);
    }

    private void ShowFates()
    {
        Kit.Plate(0.9f).At(120, 206, 760, 710).In(this);
        Kit.Text(data.Text("end.fates"), 34, Kit.Gold, Kit.Bold).At(160, 224, 680, 50).In(this);
        foreach (var (index, author) in data.Authors.Where(a => a.Open && a.Id != progress.Hero).Index())
        {
            var isAlly = progress.Travels.FateOf(author.Id) == Fate.Ally;
            var y = 296 + index * (Row + 8);
            Kit.Text(author.Name, 30).At(160, y, 340, 44).In(this);
            Kit.Text(data.Text(isAlly ? "map.state.ally" : "map.state.destroyed"), 30,
                isAlly ? Kit.Gold : Kit.Blood, Kit.Italic, HorizontalAlignment.Right).At(500, y, 340, 44).In(this);
        }
    }

    private void ShowGallery()
    {
        Kit.Plate(0.9f).At(920, 206, 880, 710).In(this);
        Kit.Text(data.Text("end.gallery"), 34, Kit.Gold, Kit.Bold).At(960, 224, 800, 50).In(this);
        foreach (var (index, author) in data.Authors.Where(a => a.Open).Index())
        {
            var y = 290 + index * Row;
            Kit.Text(author.Name, 28).At(960, y, 260, 42).In(this);
            var seen = gallery.Of(author.Id);
            foreach (var (column, ending) in System.Enum.GetValues<Ending>().Index())
            {
                var isSeen = seen.Contains(ending);
                Kit.Text(isSeen ? NameOf(ending) : "·", 26, isSeen ? ColorOf(ending) : Kit.Faded, null,
                    HorizontalAlignment.Center).At(1210 + column * 190, y, 190, 42).In(this);
            }
        }
    }

    private string NameOf(Ending ending) => data.Text($"ending.{ending.ToString().ToLowerInvariant()}");

    /// <summary>Цвет финала один на всех экранах.</summary>
    public static Color ColorOf(Ending ending) => ending switch
    {
        Ending.Compromise => Kit.Gold,
        Ending.Tragedy => Kit.Amethyst,
        _ => Kit.Blood,
    };
}
