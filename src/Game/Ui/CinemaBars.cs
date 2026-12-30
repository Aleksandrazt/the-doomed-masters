using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Полосы сверху и снизу: сцена смотрится как кино, а слова стоят внизу по центру.</summary>
public partial class CinemaBars : Control
{
    private const float Top = 84;
    private const float Bottom = 216;

    /// <summary>Где начинается нижняя полоса.</summary>
    public const float Floor = 1080 - Bottom;

    /// <summary>Насколько середина кадра между полосами выше середины экрана.</summary>
    public const float Lift = (Bottom - Top) / 2;

    private ColorRect _top = null!;
    private ColorRect _bottom = null!;

    /// <summary>Идёт ли сейчас кино.</summary>
    public bool IsOn { get; private set; }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _top = Bar().At(0, -Top, Kit.Screen.X, Top).In(this);
        _bottom = Bar().At(0, Kit.Screen.Y, Kit.Screen.X, Bottom).In(this);
    }

    public void Turn(bool isOn)
    {
        IsOn = isOn;
        var move = CreateTween().SetParallel();
        move.TweenProperty(_top, "position:y", isOn ? 0 : -Top, 1.1).SetTrans(Tween.TransitionType.Sine);
        move.TweenProperty(_bottom, "position:y", Kit.Screen.Y - (isOn ? Bottom : 0), 1.1)
            .SetTrans(Tween.TransitionType.Sine);
    }

    private static ColorRect Bar() => new() { Color = new Color("050409"), MouseFilter = MouseFilterEnum.Ignore };
}
