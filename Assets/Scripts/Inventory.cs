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

    public static void Add(string item, int count = 1, bool notify = true)
    {
        if (string.IsNullOrEmpty(item) || count <= 0) return;
        int cur;
        _items.TryGetValue(item, out cur);
        _items[item] = cur + count;
        if (notify) ControlsHint.Notice($"+{count} {item}");

        // T-094: скоропортящаяся еда — запоминаем время для порчи
        FoodSpoilage.NoteAcquired(item, count);

        // Квесты на сбор предметов продвигаются отсюда
        var qs = QuestSystem.Instance;
        if (qs != null) qs.NotifyItemCollected(item);
    }

    /// <summary>Списывает count единиц предмета; false — если нечего списывать.</summary>
    public static bool Remove(string item, int count = 1)
    {
        if (string.IsNullOrEmpty(item) || count <= 0) return false;
        int cur;
        if (!_items.TryGetValue(item, out cur) || cur < count) return false;
        _items[item] = cur - count;
        if (_items[item] <= 0) _items.Remove(item);
        return true;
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