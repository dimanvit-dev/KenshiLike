using UnityEngine;

/// <summary>
/// T-173: Изготовление луков, арбалетов и стрел (Gothic / Elex). Из дерева, жил и железа
/// можно делать луки, арбалеты и стрелы с разными характеристиками; стрелы расходуются и
/// собираются после боя. Упрощённо:
/// — BowCrafting.Craft(type): сделать оружие/стрелы (тратит дерево/железо);
/// — счётчики: Crafted, byType.
/// </summary>
public static class BowCrafting
{
    public enum BowType { Bow, Crossbow, Arrows }

    private static int _bows;
    private static int _crossbows;
    private static int _arrows;

    /// <summary>Луков сделано.</summary>
    public static int Bows => _bows;
    /// <summary>Арбалетов сделано.</summary>
    public static int Crossbows => _crossbows;
    /// <summary>Стрел сделано.</summary>
    public static int Arrows => _arrows;

    /// <summary>T-173: сделать оружие. Возвращает true, если успешно (тратит ресурсы).</summary>
    public static bool Craft(BowType type)
    {
        // Требуется дерево ×1 и железо ×1
        if (Inventory.Get("дерево") < 1) { ControlsHint.Notice("🏹 Крафт: нужно дерево"); return false; }
        if (Inventory.Get("железо") < 1) { ControlsHint.Notice("🏹 Крафт: нужно железо"); return false; }

        Inventory.Remove("дерево", 1);
        Inventory.Remove("железо", 1);

        switch (type)
        {
            case BowType.Bow: _bows++; ControlsHint.Notice("🏹 Лук сделан"); break;
            case BowType.Crossbow: _crossbows++; ControlsHint.Notice("🏹 Арбалет сделан"); break;
            case BowType.Arrows: _arrows++; ControlsHint.Notice("🏹 Стрелы сделаны"); break;
        }

        Debug.Log($"[BowCrafting] оружие: {type}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _bows = 0;
        _crossbows = 0;
        _arrows = 0;
    }
}