using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Буквы, которые поднимаются со страниц и уходят вверх, в Слой.</summary>
public partial class RisingLetters : Control
{
    private const string Alphabet = "абвгдежзиклмнопрстуфхцчшщыэюя";
    private const int Amount = 70;

    private float _strength;
    private float _wanted;

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public void Turn(bool isOn) => _wanted = isOn ? 1 : 0;

    public override void _Process(double delta)
    {
        if (_strength == 0 && _wanted == 0)
        {
            return;
        }

        _strength = Mathf.MoveToward(_strength, _wanted, (float)delta * 0.5f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var time = Time.GetTicksMsec() / 1000f;
        for (var i = 0; i < Amount; i++)
        {
            // Доли золотого сечения разбрасывают буквы ровно, без случайных кучек
            var column = Mathf.PosMod(i * 0.618f, 1);
            var way = Mathf.PosMod(i * 0.377f + time * (0.04f + column * 0.05f), 1);
            var place = new Vector2(
                column * Kit.Screen.X + Mathf.Sin(time * 0.7f + i) * 40, Kit.Screen.Y * (1.02f - way * 1.05f));
            var seen = Mathf.Sin(way * Mathf.Pi) * _strength * 0.75f;
            DrawString(Kit.Italic, place, Alphabet[i % Alphabet.Length].ToString(), HorizontalAlignment.Left, -1,
                22 + i % 5 * 9, new Color(Kit.Gold, seen));
        }
    }
}
