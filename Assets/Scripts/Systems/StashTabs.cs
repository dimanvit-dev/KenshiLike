using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-365 (HB19): складские вкладки убежища — категории хранения (ресурсы/снаряжение/еда/трофеи),
/// лимиты слотов и веса, расширение за ресурсы.
/// API: Store(itemName, count), Take(itemName, count), CategoryOf(itemName),
/// Capacity(category), Expand(category), TotalWeight(), TabContents(category).
/// </summary>
public static class StashTabs
{
    public enum StashCategory { Resources, Equipment, Food, Trophies }

    public class Tab
    {
        public StashCategory category;
        public int capacity;       // лимит слотов
        public int maxWeight;      // лимит веса (кг, упрощённо — количество предметов)
        public Dictionary<string, int> items = new Dictionary<string, int>();
    }

    private static readonly Dictionary<StashCategory, Tab> _tabs = new Dictionary<StashCategory, Tab>();
    private static int _storedCount;
    private static int _takenCount;
    private static int _expansionsBought;

    /// <summary>Сколько предметов сохранено на склад (для самопроверки).&lt;/summary&gt;
    public static int StoredCount => _storedCount;
    /// <summary>Сколько предметов взято со склада (для самопроверки).&lt;/summary&gt;
    public static int TakenCount => _takenCount;
    /// <summary>Сколько расширений куплено (для самопроверки).&lt;/summary&gt;
    public static int ExpansionsBought => _expansionsBought;

    static StashTabs()
    {
        ResetForNewGame();
    }

    /// <summary>Категория предмета по имени (эвристика как в Trader.CategoryOf).</summary>
    public static StashCategory CategoryOf(string itemName)
    {
        if (string.IsNullOrEmpty(itemName)) return StashCategory.Resources;
        string n = itemName.ToLowerInvariant();
        if (n.Contains("меч") || n.Contains("копьё") || n.Contains("топор") || n.Contains("броня") ||
            n.Contains("кольчуга") || n.Contains("лат") || n.Contains("оруж"))
            return StashCategory.Equipment;
        if (n.Contains("бинт") || n.Contains("мясо") || n.Contains("хлеб") || n.Contains("еда") || n.Contains("зелье"))
            return StashCategory.Food;
        if (n.Contains("трофей") || n.Contains("голова") || n.Contains("череп") || n.Contains("ухо"))
            return StashCategory.Trophies;
        return StashCategory.Resources; // дерево, камень, железо, руда, ткань, верёвка...
    }

    private static Tab GetTab(StashCategory category)
    {
        if (!_tabs.ContainsKey(category))
            _tabs[category] = new Tab { category = category, capacity = 10, maxWeight = 100 };
        return _tabs[category];
    }

    /// <summary>Лимит слотов категории.&lt;/summary&gt;
    public static int Capacity(StashCategory category) => GetTab(category).capacity;

    /// <summary>Общий вес (количество предметов) на складе.&lt;/summary&gt;
    public static int TotalWeight()
    {
        int total = 0;
        foreach (var tab in _tabs.Values)
            foreach (var kv in tab.items)
                total += kv.Value;
        return total;
    }

    /// <summary>Содержимое вкладки: список «предмет ×N».&lt;/summary&gt;
    public static List<string> TabContents(StashCategory category)
    {
        var list = new List<string>();
        var tab = GetTab(category);
        foreach (var kv in tab.items)
            if (kv.Value > 0) list.Add($"{kv.Key} ×{kv.Value}");
        return list;
    }

    /// <summary>Сохранить предметы на склад: проверить лимиты, убрать из инвентаря, добавить на вкладку.&lt;/summary&gt;
    public static bool Store(string itemName, int count, bool silent = false)
    {
        if (count <= 0 || string.IsNullOrEmpty(itemName)) return false;
        if (Inventory.Get(itemName) < count)
        {
            if (!silent) ControlsHint.Notice($"Нет предмета {itemName} в инвентаре");
            return false;
        }

        var category = CategoryOf(itemName);
        var tab = GetTab(category);

        // Проверка лимита слотов (упрощённо: количество различных предметов + общее количество ≤ capacity × 10)
        int currentWeight = 0;
        foreach (var kv in tab.items) currentWeight += kv.Value;
        if (currentWeight + count > tab.capacity * 10)
        {
            if (!silent) ControlsHint.Notice($"Вкладка «{CategoryName(category)}» переполнена (лимит {tab.capacity * 10})");
            return false;
        }

        Inventory.Remove(itemName, count);
        if (!tab.items.ContainsKey(itemName)) tab.items[itemName] = 0;
        tab.items[itemName] += count;
        _storedCount += count;
        if (!silent) ControlsHint.Notice($"{itemName} ×{count} сохранено на склад ({CategoryName(category)})");
        Debug.Log($"[StashTabs] сохранено: {itemName} ×{count} → {CategoryName(category)}");
        return true;
    }

    /// <summary>Взять предметы со склада: проверить наличие, добавить в инвентарь, убрать с вкладки.&lt;/summary&gt;
    public static bool Take(string itemName, int count, bool silent = false)
    {
        if (count <= 0 || string.IsNullOrEmpty(itemName)) return false;

        var category = CategoryOf(itemName);
        var tab = GetTab(category);
        if (!tab.items.ContainsKey(itemName) || tab.items[itemName] < count)
        {
            if (!silent) ControlsHint.Notice($"На складе нет {itemName} ×{count}");
            return false;
        }

        tab.items[itemName] -= count;
        Inventory.Add(itemName, count, false);
        _takenCount += count;
        if (!silent) ControlsHint.Notice($"{itemName} ×{count} взято со склада");
        Debug.Log($"[StashTabs] взято: {itemName} ×{count} из {CategoryName(category)}");
        return true;
    }

    /// <summary>Расширить вкладку за ресурсы: +5 слотов за 20 дерева + 10 камня (упрощённо).&lt;/summary&gt;
    public static bool Expand(StashCategory category, bool silent = false)
    {
        int woodCost = 20;
        int stoneCost = 10;
        if (Inventory.Get("дерево") < woodCost || Inventory.Get("камень") < stoneCost)
        {
            if (!silent) ControlsHint.Notice($"Для расширения нужно {woodCost} дерева и {stoneCost} камня");
            return false;
        }

        Inventory.Remove("дерево", woodCost);
        Inventory.Remove("камень", stoneCost);
        var tab = GetTab(category);
        tab.capacity += 5;
        tab.maxWeight += 50;
        _expansionsBought++;
        if (!silent) ControlsHint.Notice($"Вкладка «{CategoryName(category)}» расширена: лимит {tab.capacity * 10}");
        Debug.Log($"[StashTabs] вкладка расширена: {CategoryName(category)} → лимит {tab.capacity * 10}");
        return true;
    }

    private static string CategoryName(StashCategory category)
    {
        switch (category)
        {
            case StashCategory.Resources: return "Ресурсы";
            case StashCategory.Equipment: return "Снаряжение";
            case StashCategory.Food: return "Еда";
            case StashCategory.Trophies: return "Трофеи";
            default: return "???";
        }
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        _tabs.Clear();
        _storedCount = 0;
        _takenCount = 0;
        _expansionsBought = 0;
        Debug.Log("[StashTabs] сброшено при новой игре");
    }

    /// <summary>M40 (HB20, T-370): снимок склада (для save.json): key=категория|предмет, value=количество.</summary&gt;
    public static List<SaveEntry> Snapshot()
    {
        var list = new List<SaveEntry>();
        foreach (var kv in _tabs)
            foreach (var item in kv.Value.items)
                if (item.Value > 0)
                    list.Add(new SaveEntry { key = kv.Key + "|" + item.Key, value = item.Value });
        return list;
    }

    /// <summary>M40 (HB20, T-370): восстановление склада из save.json.</summary&gt;
    public static void Restore(List<SaveEntry> data)
    {
        foreach (var kv in _tabs) kv.Value.items.Clear();
        if (data == null) return;
        foreach (var entry in data)
        {
            if (entry == null || string.IsNullOrEmpty(entry.key)) continue;
            string[] parts = entry.key.Split('|');
            if (parts.Length != 2) continue;
            if (!System.Enum.TryParse(parts[0], out StashCategory category)) continue;
            var tab = GetTab(category);
            tab.items[parts[1]] = entry.value;
        }
        Debug.Log($"[StashTabs] восстановлен склад: записей {data.Count}");
    }
}