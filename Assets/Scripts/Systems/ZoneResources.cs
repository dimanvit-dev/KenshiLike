using UnityEngine;

/// <summary>
/// T-319 (HB12): ресурсы по тиру зоны — добыча из рудных жил (Quarry) и сбора трав (Forage)
/// дополнительно даёт материал тира зоны (T1–T4, T5 клампится в T4 по TierResources.MaxTier).
/// Шанс растёт с тиром; есть шанс бонусного куска (+1). Лог [ZoneResources].
/// Интегрирован в Poi/Quarry.TryMineOre и Systems/Forage.TryHarvest.
/// </summary>
public static class ZoneResources
{
    /// <summary>Шанс тирного рудного материала от добычи: T1 = 0.20 .. T5 = 0.40.</summary>
    public static float OreChance(int tier) => 0.15f + 0.05f * Mathf.Clamp(tier, ZoneDanger.MinTier, ZoneDanger.MaxTier);

    /// <summary>Шанс тирного растительного материала (ткань T*) от сбора трав: T1 = 0.19 .. T5 = 0.39.</summary>
    public static float HerbChance(int tier) => 0.15f + 0.06f * Mathf.Clamp(tier, ZoneDanger.MinTier, ZoneDanger.MaxTier);

    /// <summary>Шанс бонусного куска (+1 к дропу): T1 = 0.05 .. T5 = 0.25.</summary>
    public static float BonusChunkChance(int tier) => 0.05f * Mathf.Clamp(tier, ZoneDanger.MinTier, ZoneDanger.MaxTier);

    /// <summary>Тир материала: тир зоны, клампится в T1..T4 (TierResources.MaxTier).</summary>
    public static int MaterialTier(int zoneTier) => Mathf.Clamp(zoneTier, 1, TierResources.MaxTier);

    /// <summary>Чистый бросок: название тирного материала или null (для самопроверки).</summary>
    public static string RollOre(Vector3 pos)
    {
        int tier = MaterialTier(ZoneDanger.TierAt(pos));
        return Random.value < OreChance(tier) ? TierResources.Raw("ore", tier) : null;
    }

    /// <summary>Чистый бросок сбора: название тирного материала или null (для самопроверки).</summary>
    public static string RollHerb(Vector3 pos)
    {
        int tier = MaterialTier(ZoneDanger.TierAt(pos));
        return Random.value < HerbChance(tier) ? TierResources.Raw("cloth", tier) : null;
    }

    /// <summary>Добыча руды в точке: возможно, добавить тирную руду (+бонусный кусок). Возвращает добавленное или 0.</summary>
    public static int OnOreMined(Vector3 pos)
    {
        string item = RollOre(pos);
        if (item == null) return 0;
        int count = 1;
        int tier = MaterialTier(ZoneDanger.TierAt(pos));
        if (Random.value < BonusChunkChance(tier)) count++;
        Inventory.Add(item, count, false);
        Debug.Log($"[ZoneResources] {ZoneDanger.ShortName(tier)}: добыто {item} ×{count}");
        return count;
    }

    /// <summary>Сбор трав в точке: возможно, добавить тирный материал (+бонусный кусок). Возвращает добавленное или 0.</summary>
    public static int OnHerbGathered(Vector3 pos)
    {
        string item = RollHerb(pos);
        if (item == null) return 0;
        int count = 1;
        int tier = MaterialTier(ZoneDanger.TierAt(pos));
        if (Random.value < BonusChunkChance(tier)) count++;
        Inventory.Add(item, count, false);
        Debug.Log($"[ZoneResources] {ZoneDanger.ShortName(tier)}: собрано {item} ×{count}");
        return count;
    }

    /// <summary>Новая игра: состояние нет — сброс для симметрии с другими системами.</summary>
    public static void ResetForNewGame() { }
}