using System;
using DoomedMasters.Game.Ui;
using Godot;

namespace DoomedMasters.Game.World;

/// <summary>
/// Объясняет, в каком файле ошибка. Надписи стоят прямо здесь: испорчен может быть и texts.json.
/// </summary>
public partial class ProblemScreen(string message, string button, Action next) : Control
{
    public override void _Ready()
    {
        this.At(0, 0, Kit.Screen.X, Kit.Screen.Y);
        Kit.Plate(0.96f, Kit.Gold).At(260, 220, 1400, 640).In(this);
        Kit.Text("В файлах игры ошибка", 50, Kit.Gold, Kit.Bold, HorizontalAlignment.Center)
            .At(300, 250, 1320, 70).In(this);
        var text = Kit.Text(message, 28).At(320, 350, 1280, 370).In(this);
        text.ClipText = true;
        Kit.Button(button, next, 30).At(710, 750, 500, 76).In(this);
    }
}
