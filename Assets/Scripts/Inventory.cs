using System;
using System.Collections.Generic;

/// <summary>
/// Инвентарь игрока: простой счётчик предметов (ключ -> количество).
/// пополняется при смерти волков (шкура) и бандитов (оружие, золото).
/// UI показывает панель по Tab (ControlsHint).
/// </summary>
public static class Inventory
{
    private static readonly Dictionary<string, int> _items = new Dictionary<string, int>();

    public static void Add(string item, int count = 1)
    {
        if (string.IsNullOrEmpty(item) || count <= 0) return;
        int cur;
        _items.TryGetValue(item, out cur);
        _items[item] = cur + count;
        ControlsHint.Notice($"+{count} {item}");
    }

    public static int Get(string item)
    {
        int v;
        _items.TryGetValue(item, out v);
        return v;
    }

    /// <summary>Пары ключ-значение для UI и сохранения.</summary>
    public static IEnumerable<KeyValuePair<string, int>> Entries => _items;

    public static void Load(List<SaveEntry> entries)
    {
        _items.Clear();
        if (entries == null) return;
        foreach (var e in entries)
            if (!string.IsNullOrEmpty(e.key) && e.value > 0) _items[e.key] = e.value;
    }
}