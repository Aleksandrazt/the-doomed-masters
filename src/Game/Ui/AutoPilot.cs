using System;
using System.Collections.Generic;
using System.Linq;
using DoomedMasters.Game.Story;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>
/// Проверочный прогон: сам щёлкает мышью и сохраняет снимок перед каждым нажатием кнопки.
/// Запуск: Godot --path src/Game -- --autopilot папка число_секунд зерно
/// Шаги по порядку: --steps "Новая игра|Escape|Сохранить", то есть начало надписи, имя писателя или клавиша.
/// Шаг «жди 5» ничего не нажимает пять секунд: так снимают трейлер.
/// После последнего шага игра закроется, а шаг «играй» вернёт обычный прогон.
/// </summary>
public partial class AutoPilot(string folder, double seconds, int seed) : Node
{
    private const string Flag = "--autopilot";
    private const string StepsFlag = "--steps";
    private const string WaitStep = "жди ";
    private const double ActEvery = 0.3;
    private const int ReloadOnAction = 12;

    // Меню, выход и повтор пройденного только водили бы прогон по кругу
    private static readonly string[] Avoided =
    [
        "Меню", "Перейти", "Загрузить", "Настройки", "Выйти", "Уйти",
        "Бой в памяти", "Отмена", "Вступление", "Преступление и наказание", "Братья Карамазовы",
    ];

    private readonly Random _random = new(seed);
    private readonly Queue<string> _steps = new(ReadSteps());
    private double _untilAction = 2;
    private double _left = seconds;
    private int _actions;

    public static AutoPilot? FromCommandLine()
    {
        var args = OS.GetCmdlineUserArgs();
        var index = Array.IndexOf(args, Flag);
        return index < 0 ? null : new AutoPilot(
            args[index + 1], double.Parse(args[index + 2]), int.Parse(args[index + 3]));
    }

    private static string[] ReadSteps()
    {
        var args = OS.GetCmdlineUserArgs();
        var index = Array.IndexOf(args, StepsFlag);
        return index < 0 ? [] : args[index + 1].Split('|');
    }

    /// <summary>Проверка идёт молча: она не должна шуметь на весь компьютер.</summary>
    public override void _Ready() => SoundBank.Muted = true;

    public override void _Process(double delta)
    {
        _left -= delta;
        if (_left < 0)
        {
            GetTree().Quit();
        }

        if ((_untilAction -= delta) < 0)
        {
            _untilAction = ActEvery;
            Act();
        }
    }

    private void Act()
    {
        var buttons = Visible<Button>(GetParent()).Where(b => !b.Disabled).ToArray();
        var isNovel = Visible<NovelScreen>(GetParent()).Any();
        if (_steps.TryDequeue(out var step) && step != "играй")
        {
            Follow(step, buttons);
            if (_steps.Count == 0)
            {
                GetTree().CreateTimer(_untilAction).Timeout += () => GetTree().Quit();
                _untilAction = double.MaxValue;
            }

            return;
        }

        if (isNovel && ++_actions == ReloadOnAction)
        {
            GD.Print("[autopilot] F5");
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.F5, Pressed = true });
        }
        else if (isNovel && buttons.Length == 0)
        {
            Click(Kit.Screen / 2);
        }
        else if (Pick(buttons) is { } button)
        {
            var name = button.Text.Replace("\n", " ");
            GD.Print($"[autopilot] {name}");
            Save();
            Click(button.GetGlobalRect().GetCenter());
        }
    }

    private void Follow(string step, Button[] buttons)
    {
        Save();
        if (step.StartsWith(WaitStep))
        {
            _untilAction = int.Parse(step[WaitStep.Length..]);
            return;
        }

        if (Enum.TryParse<Key>(step, out var key))
        {
            // Кнопка срабатывает, когда клавишу отпускают
            Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = false });
        }
        else if (buttons.LastOrDefault(b => b.Text.StartsWith(step)) is { } button)
        {
            Click(button.GetGlobalRect().GetCenter());
        }
        else if (Visible<Label>(GetParent()).LastOrDefault(l => l.Text.StartsWith(step)) is { } label)
        {
            // Карточка писателя не кнопка, но её узнают по имени
            Click(label.GetGlobalRect().GetCenter());
        }
        else
        {
            GD.PrintErr($"[autopilot] ERROR нет кнопки «{step}»");
        }

        _untilAction = 1;
    }

    private void Click(Vector2 point)
    {
        var position = GetViewport().GetScreenTransform() * point;
        foreach (var pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left,
                Pressed = pressed,
                Position = position,
                GlobalPosition = position,
            });
        }
    }

    private void Save() => GetViewport().GetTexture().GetImage()
        .SaveJpg($"{folder}/{Time.GetTicksMsec():000000}.jpg", 0.85f);

    /// <summary>Выбирает кнопку: приёмы важнее, выход и меню не трогает.</summary>
    private Button? Pick(Button[] buttons)
    {
        var useful = buttons.Where(b => !Avoided.Any(b.Text.StartsWith)).ToArray();
        // Во дворе сначала входим туда, где уже постучали
        if (useful.LastOrDefault(b => b.Text is "Войти" or "Вернуться") is { } enter)
        {
            return enter;
        }

        var axeIsComing = Visible<Label>(GetParent()).Any(l => l.Text.StartsWith("Готовит: «")
            || l.Text.StartsWith("Обещает: Защита") || l.Text.StartsWith("На самом деле: «"));
        var guard = useful.FirstOrDefault(b => b.Text.EndsWith("Защита"));
        if (axeIsComing && guard is not null)
        {
            return guard;
        }

        // С тем, кого не победить, чаще говорим, но иногда и бьём: так видны обе дороги
        if (useful.FirstOrDefault(b => b.Text.EndsWith("Заговорить")) is { } talk && _random.Next(3) > 0)
        {
            return talk;
        }

        return useful.LastOrDefault(b => b.Text.Contains("Цена"))
            ?? (useful.Length > 0 ? useful[_random.Next(useful.Length)] : null);
    }

    private static IEnumerable<T> Visible<T>(Node root)
        where T : Control => root.GetChildren().SelectMany(
            child => child is T { Visible: true } match && match.IsVisibleInTree()
                ? Visible<T>(child).Prepend(match)
                : Visible<T>(child));
}
