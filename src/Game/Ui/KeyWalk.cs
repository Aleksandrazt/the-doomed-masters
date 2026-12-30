using System.Collections.Generic;
using System.Linq;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Водит по кнопкам стрелками, чтобы играть можно было без мыши. Нажимают Enter или пробел.</summary>
public partial class KeyWalk : Node
{
    // Кнопка сбоку хуже кнопки прямо по стрелке, даже если та дальше
    private const float SideCost = 2.5f;

    // После нажатия экран часто перерисован, и на месте прежней кнопки стоит такая же
    private const float SamePlace = 40;

    private Vector2 _last;

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true } key || DirectionOf(key.Keycode) is not { } way)
        {
            return;
        }

        var focused = GetViewport().GuiGetFocusOwner();
        // Ползунок сам двигается влево и вправо
        if (focused is Slider && way.X != 0)
        {
            return;
        }

        var reachable = Reachable();
        var next = focused is not null && reachable.Contains(focused)
            ? reachable.Where(c => c != focused && (Center(c) - Center(focused)).Dot(way) > 1)
                .MinBy(c => Distance(Center(c) - Center(focused), way))
            : reachable.FirstOrDefault(c => Center(c).DistanceTo(_last) < SamePlace)
                // Самая крупная кнопка обычно главная, а из одинаковых подходит первая
                ?? reachable.MaxBy(c => c.Size.X * c.Size.Y);
        if (next is null)
        {
            return;
        }

        _last = Center(next);
        next.FocusMode = Control.FocusModeEnum.Click;
        next.GrabFocus();
        GetViewport().SetInputAsHandled();
    }

    private static Vector2? DirectionOf(Key key) => key switch
    {
        Key.Up => Vector2.Up,
        Key.Down => Vector2.Down,
        Key.Left => Vector2.Left,
        Key.Right => Vector2.Right,
        _ => null,
    };

    private static float Distance(Vector2 path, Vector2 way) =>
        path.Dot(way) + SideCost * Mathf.Abs(path.Cross(way));

    private static Vector2 Center(Control control) => control.GetGlobalRect().GetCenter();

    /// <summary>То же, до чего достала бы мышь: кнопки под открытым окном не в счёт.</summary>
    private List<Control> Reachable()
    {
        var drawn = Visible(GetParent()).ToList();
        return [.. drawn.Where((control, index) =>
            control is BaseButton { Disabled: false } or Slider
            && !drawn.Skip(index + 1).Any(above => above.MouseFilter == Control.MouseFilterEnum.Stop
                && !control.IsAncestorOf(above) && above.GetGlobalRect().HasPoint(Center(control))))];
    }

    private static IEnumerable<Control> Visible(Node root) => root.GetChildren().SelectMany(child =>
        child is Control { Visible: false } ? []
        : child is Control control ? Visible(child).Prepend(control)
        : Visible(child));
}
