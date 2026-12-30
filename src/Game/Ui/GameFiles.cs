using System.IO;
using System.Linq;
using Godot;
using FileAccess = Godot.FileAccess;

namespace DoomedMasters.Game.Ui;

/// <summary>Читает файлы игры прямо с диска, чтобы правки были видны сразу.</summary>
public static class GameFiles
{
    public const string MainStory = "story/main.ink";

    public static string ReadData(string path)
    {
        using var file = FileAccess.Open($"res://data/{path}", FileAccess.ModeFlags.Read);
        return file is null
            ? throw new FileNotFoundException($"Нет файла data/{path}")
            : file.GetAsText();
    }

    /// <summary>Число, которое меняется вместе с файлами сцен. В собранной игре файлы не меняются.</summary>
    public static ulong StoryStamp()
    {
        const string folder = "res://data/story";
        return DirAccess.GetFilesAt(folder).Aggregate(17UL,
            (stamp, name) => unchecked((stamp * 31) + FileAccess.GetModifiedTime($"{folder}/{name}")));
    }

    public static Texture2D Art(string name) => Load<Texture2D>($"res://assets/art/{name}.webp");

    public static AudioStreamWav Sound(string name) =>
        Load<AudioStreamWav>($"res://assets/sound/{name}.wav");

    public static Font FontFile(string name) => Load<Font>($"res://assets/fonts/{name}.ttf");

    private static T Load<T>(string path)
        where T : class => ResourceLoader.Load(path) as T
            ?? throw new FileNotFoundException($"Нет ресурса {path}");
}
