using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace DoomedMasters.Game.Ui;

/// <summary>Какие реплики игрок уже читал в любом прохождении: только их и стоит пролистывать.</summary>
public static class SeenLines
{
    private static readonly HashSet<ulong> Seen = [];
    private static readonly List<ulong> Fresh = [];

    private static string FilePath => Path.Combine(SaveStore.Folder, "seen.txt");

    /// <summary>Читает список с диска. Испорченные строки пропускает: потерять их не страшно.</summary>
    public static void Load()
    {
        try
        {
            foreach (var line in File.Exists(FilePath) ? File.ReadLines(FilePath) : [])
            {
                if (ulong.TryParse(line, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var mark))
                {
                    Seen.Add(mark);
                }
            }
        }
        catch (System.Exception error) when (error is IOException or System.UnauthorizedAccessException)
        {
            // Без списка игра просто считает все реплики новыми
        }
    }

    public static bool Contains(string text) => Seen.Contains(MarkOf(text));

    public static void Add(string text)
    {
        var mark = MarkOf(text);
        if (Seen.Add(mark))
        {
            Fresh.Add(mark);
        }
    }

    /// <summary>Дописывает новое в файл.</summary>
    public static void Save()
    {
        if (Fresh.Count == 0)
        {
            return;
        }

        Directory.CreateDirectory(SaveStore.Folder);
        File.AppendAllLines(FilePath, Fresh.Select(m => m.ToString("x16", CultureInfo.InvariantCulture)));
        Fresh.Clear();
    }

    /// <summary>Короткий отпечаток реплики (FNV-1a): встроенный в C# в каждом запуске другой.</summary>
    private static ulong MarkOf(string text) =>
        text.Aggregate(14695981039346656037UL, (hash, letter) => unchecked((hash ^ letter) * 1099511628211UL));
}
