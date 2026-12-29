using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Мысль, которую слышно только в тишине: короткая строка поверх пейзажа.</summary>
public partial class ThoughtLine : Label
{
    private const float Tall = 90;

    private int _said;
    private Tween? _fade;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        HorizontalAlignment = HorizontalAlignment.Center;
        AddThemeFontOverride("font", Kit.Italic);
        AddThemeFontSizeOverride("font_size", 50);
        AddThemeColorOverride("font_color", Kit.Paper);
        AddThemeColorOverride("font_outline_color", new Color(Kit.Ink, 0.8f));
        AddThemeConstantOverride("outline_size", 10);
        Modulate = Colors.Transparent;
    }

    /// <summary>Пускает новую мысль; пустая убирает прежнюю.</summary>
    public void Think(string thought)
    {
        // Прежняя мысль могла ещё проступать: без остановки она осталась бы на экране
        _fade?.Kill();
        _fade = CreateTween();
        if (thought.Length == 0)
        {
            _fade.TweenProperty(this, "modulate", Colors.Transparent, 0.5);
            return;
        }

        // Каждая приходит немного не туда, где была прошлая
        Text = thought;
        this.At(260 + _said % 3 * 120, 210 + _said * 2 % 5 * 58, 1160, Tall);
        _said++;
        Modulate = Colors.Transparent;
        _fade.TweenProperty(this, "modulate", Colors.White, 1.1);
    }
}
