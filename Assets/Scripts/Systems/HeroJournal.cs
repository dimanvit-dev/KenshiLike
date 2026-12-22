using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-091: Дневник героя (Red Dead Redemption 2). Заметки о встреченных NPC, открытых местах,
/// рецептах и легендах доступны с карты или из меню. Упрощённо:
/// — записи дневника: тип (NPC/место/рецепт/легенда), текст, время;
/// — авто-записи: при встрече с именованным NPC (T-015), открытии места (POI/T-073),
///   изучении рецепта (Crafting), чтении легенды (RegionHistory);
/// — экран: список записей с фильтром по типу (упрощённо: Collect() → список).
/// </summary>
public static class HeroJournal
{
    public class Entry
    {
        public string Type;   // "NPC", "место", "рецепт", "легенда"
        public string Text;
        public float TimeAdded;

        public Entry(string type, string text) { Type = type; Text = text; TimeAdded = Time.time; }
    }

    private static readonly List<Entry> _entries = new List<Entry>();

    /// <summary>Все записи дневника (для экрана/тестов).</summary>
    public static IReadOnlyList<Entry> All => _entries;

    /// <summary>T-091: добавить запись.</summary>
    public static void Note(string type, string text)
    {
        _entries.Add(new Entry(type, text));
        Debug.Log($"[HeroJournal] запись: [{type}] {text}");
    }

    /// <summary>Сколько записей по типу (для фильтра экрана).</summary>
    public static int CountOf(string type)
    {
        int count = 0;
        foreach (var e in _entries) if (e.Type == type) count++;
        return count;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _entries.Clear();
    }
}