using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Портрет персонажа: дышит, вздрагивает от удара и уходит в тень, когда молчит.</summary>
public partial class Portrait : TextureRect
{
    private static readonly Color Silent = new(0.7f, 0.68f, 0.74f);

    private Vector2 _home;
    private Tween? _light;
    private string _character = "";
    private float _growth = 1;
    private float _grown = 1;

    /// <summary>Стоит ли здесь кто-нибудь.</summary>
    public bool IsShown => _character.Length > 0;

    public override void _Ready()
    {
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.KeepAspectCentered;
        MouseFilter = MouseFilterEnum.Ignore;
        _home = Position;
        PivotOffset = new Vector2(Size.X / 2, Size.Y);
        Modulate = Colors.Transparent;
    }

    public override void _Process(double delta)
    {
        var breath = Mathf.Sin(Time.GetTicksMsec() / 1000f * 1.5f + _home.X);
        _grown = Mathf.Lerp(_grown, _growth, Mathf.Min(1, (float)delta * 4));
        Scale = new Vector2(1 - breath * 0.003f, 1 + breath * 0.007f) * _grown;
    }

    /// <summary>Плавно меняет рост: одни противники с каждым разом всё меньше.</summary>
    public void Grow(float growth) => _growth = growth;

    /// <summary>Показывает персонажа; пустое имя убирает портрет.</summary>
    public void Show(string character)
    {
        if (character == _character)
        {
            return;
        }

        _character = character;
        if (character.Length == 0)
        {
            Light(Colors.Transparent, 0.3);
            return;
        }

        Texture = GameFiles.Art(character);
        Modulate = Colors.Transparent;
    }

    /// <summary>Выделяет говорящего светом.</summary>
    public void Speak(bool speaking)
    {
        if (_character.Length > 0)
        {
            Light(speaking ? Colors.White : Silent, 0.3);
        }
    }

    /// <summary>Рывок в сторону противника.</summary>
    public void Lunge(float distance)
    {
        var move = CreateTween();
        move.TweenProperty(this, "position", _home + new Vector2(distance, 0), 0.09)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        move.TweenProperty(this, "position", _home, 0.3)
            .SetTrans(Tween.TransitionType.Sine);
    }

    /// <summary>Вспышка и дрожь от удара.</summary>
    public void Shake(Color flash)
    {
        Modulate = flash;
        Light(Colors.White, 0.45);
        var move = CreateTween();
        foreach (var offset in new[] { 22f, -18f, 12f, -7f, 0f })
        {
            move.TweenProperty(this, "position", _home + new Vector2(offset, 0), 0.05);
        }
    }

    private void Light(Color color, double seconds)
    {
        _light?.Kill();
        _light = CreateTween();
        _light.TweenProperty(this, "modulate", color, seconds);
    }
}
