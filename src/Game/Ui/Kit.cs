using System;
using Godot;

namespace DoomedMasters.Game.Ui;

/// <summary>Общий вид: цвета, шрифты и заготовки элементов.</summary>
public static class Kit
{
    public static readonly Vector2 Screen = new(1920, 1080);
    public static readonly Color Ink = new("0e0c14");
    public static readonly Color Paper = new("e6dcc8");
    public static readonly Color Faded = new("a79fae");
    public static readonly Color Gold = new("d0a656");
    public static readonly Color Amethyst = new("8c6cc0");
    public static readonly Color Blood = new("b5483f");

    public static Font Regular { get; } = GameFiles.FontFile("OldStandard-Regular");
    public static Font Italic { get; } = GameFiles.FontFile("OldStandard-Italic");
    public static Font Bold { get; } = GameFiles.FontFile("OldStandard-Bold");

    /// <summary>Ставит элемент в прямоугольник экрана 1920×1080.</summary>
    public static T At<T>(this T control, float x, float y, float width, float height)
        where T : Control
    {
        control.Position = new Vector2(x, y);
        control.Size = new Vector2(width, height);
        return control;
    }

    /// <summary>Добавляет элемент к родителю и возвращает его.</summary>
    public static T In<T>(this T node, Node parent)
        where T : Node
    {
        parent.AddChild(node);
        return node;
    }

    public static Label Text(
        string text,
        int size,
        Color? color = null,
        Font? font = null,
        HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var label = new Label
        {
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = align,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontOverride("font", font ?? Regular);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Paper);
        label.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.7f));
        label.AddThemeConstantOverride("shadow_offset_y", 2);
        return label;
    }

    public static StyleBoxFlat Box(Color fill, Color border, int width = 2, int margin = 18)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(width);
        box.SetContentMarginAll(margin);
        // Скошенные углы вместо скруглённых: тот же язык граней, что у портретов
        box.SetCornerRadiusAll(14);
        box.CornerDetail = 1;
        return box;
    }

    public static Panel Plate(float opacity = 0.84f, Color? border = null)
    {
        var panel = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride(
            "panel", Box(new Color(Ink, opacity), border ?? new Color(Gold, 0.45f)));
        return panel;
    }

    public static Button Button(string text, Action pressed, int size = 28)
    {
        var button = new Button
        {
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            FocusMode = Control.FocusModeEnum.None,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        button.AddThemeFontOverride("font", Regular);
        button.AddThemeFontSizeOverride("font_size", size);
        button.AddThemeColorOverride("font_color", Paper);
        button.AddThemeColorOverride("font_hover_color", new Color("fff3d6"));
        button.AddThemeColorOverride("font_disabled_color", new Color(Faded, 0.8f));
        button.AddThemeStyleboxOverride(
            "normal", Box(new Color("1b1626", 0.92f), new Color(Amethyst, 0.6f), 2, 12));
        button.AddThemeStyleboxOverride("hover", Box(new Color("33264a", 0.96f), Gold, 3, 12));
        button.AddThemeStyleboxOverride("pressed", Box(new Color("4a3524"), Gold, 3, 12));
        button.AddThemeStyleboxOverride(
            "disabled", Box(new Color("14111a", 0.8f), new Color(Faded, 0.2f), 2, 12));
        var focus = Box(Colors.Transparent, Gold, 4, 12);
        focus.DrawCenter = false;
        button.AddThemeStyleboxOverride("focus", focus);
        button.Pressed += () =>
        {
            SoundBank.Play("choice");
            pressed();
        };
        return button;
    }

    /// <summary>Отзывается одинаково, когда на элемент навели мышь и когда до него дошли стрелками.</summary>
    public static T Hover<T>(this T control, Action enter, Action? leave = null)
        where T : Control
    {
        control.MouseEntered += enter;
        control.FocusEntered += enter;
        if (leave is not null)
        {
            control.MouseExited += leave;
            control.FocusExited += leave;
        }

        return control;
    }

    /// <summary>Убирает все дочерние элементы.</summary>
    public static void Clear(Node parent)
    {
        foreach (var child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }
}
