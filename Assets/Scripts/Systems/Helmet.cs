using UnityEngine;

/// <summary>
/// T-121: Шлемы и защита головы (Mount & Blade). Шлемы имеют прочность; критические удары
/// в голову оглушают или сбивают шлем, его можно подобрать и починить, а без шлема
/// герой уязвим к критическим ударам. Упрощённо:
/// — Helmet.HasHelmet(): герой в шлеме?
/// — Helmet.TakeHit(): шлем получил удар (прочность −1); при 0 — шлем слетел;
/// — Helmet.Repair(): починить шлем (тратит железо ×1);
/// — счётчики: HelmetHits, HelmetsBroken, HelmetsRepaired.
/// </summary>
public static class Helmet
{
    private static int _helmetDurability; // 0 = нет шлема
    private static int _helmetHits;
    private static int _helmetsBroken;
    private static int _helmetsRepaired;

    /// <summary>Герой в шлеме?</summary>
    public static bool HasHelmet => _helmetDurability > 0;
    /// <summary>Прочность шлема.</summary>
    public static int Durability => _helmetDurability;
    /// <summary>Уронов шлему.</summary>
    public static int HelmetHits => _helmetHits;
    /// <summary>Сломано шлемов.</summary>
    public static int HelmetsBroken => _helmetsBroken;
    /// <summary>Починено шлемов.</summary>
    public static int HelmetsRepaired => _helmetsRepaired;

    /// <summary>T-121: надеть шлем (упрощённо: прочность 10).</summary>
    public static void Equip()
    {
        _helmetDurability = 10;
        ControlsHint.Notice("🪖 Шлем надет");
        Debug.Log("[Helmet] шлем надет");
    }

    /// <summary>T-121: шлем получил удар. Возвращает true, если шлем слетел.</summary>
    public static bool TakeHit()
    {
        if (_helmetDurability <= 0) return false;

        _helmetDurability--;
        _helmetHits++;
        Debug.Log($"[Helmet] удар шлему: прочность {_helmetDurability}");

        if (_helmetDurability <= 0)
        {
            _helmetsBroken++;
            ControlsHint.Notice("💥 Шлем сломан!");
            Debug.Log($"[Helmet] шлем сломан #{_helmetsBroken}");
            return true;
        }
        return false;
    }

    /// <summary>T-121: починить шлем (тратит железо ×1). Возвращает true, если успешно.</summary>
    public static bool Repair()
    {
        if (Inventory.Get("железо") < 1) { ControlsHint.Notice("⚙️ Ремонт шлема: нужно железо"); return false; }

        Inventory.Remove("железо", 1);
        _helmetDurability = 10;
        _helmetsRepaired++;
        ControlsHint.Notice($"🪖 Шлем починен (всего {_helmetsRepaired})");
        Debug.Log($"[Helmet] шлем починен #{_helmetsRepaired}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _helmetDurability = 0;
        _helmetHits = 0;
        _helmetsBroken = 0;
        _helmetsRepaired = 0;
    }
}