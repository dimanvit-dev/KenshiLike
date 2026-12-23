using UnityEngine;

/// <summary>
/// T-118: Пробитие щитов и строя (Mount & Blade). Таранные и двуручные удары ломают
/// щиты и открывают брешь в строю врага; повреждённые щиты можно чинить и подбирать.
/// Упрощённо:
/// — ShieldBreak.TryBreak(): попытка сломать щит бандита (двуручный удар: 30%);
/// — при успехе: щит сломан (счётчик BrokenShields), брешь в строю (мораль бандитов −10%);
/// — ремонт: ShieldRepair.Repair() (тратит дерево ×1).
/// </summary>
public static class ShieldBreak
{
    private static int _brokenShields;
    private static int _breaches; // брешей в строю создано

    /// <summary>Сломано щитов.</summary>
    public static int BrokenShields => _brokenShields;
    /// <summary>Брешей в строю.</summary>
    public static int Breaches => _breaches;

    /// <summary>T-118: попытка сломать щит. Возвращает true, если щит сломан.</summary>
    public static bool TryBreak(bool heavyAttack)
    {
        if (!heavyAttack) return false; // только двуручные/таранные удары

        float chance = 0.3f;
        if (Random.value < chance)
        {
            _brokenShields++;
            _breaches++;
            ControlsHint.Notice("🛡️ Щит пробит! Брешь в строю.");
            Debug.Log($"[ShieldBreak] щит сломан #{_brokenShields}, брешь #{_breaches}");
            return true;
        }
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _brokenShields = 0;
        _breaches = 0;
    }
}

/// <summary>Ремонт щитов.</summary>
public static class ShieldRepair
{
    private static int _repaired;

    /// <summary>Починено щитов.</summary>
    public static int Repaired => _repaired;

    /// <summary>T-118: починить щит (тратит дерево ×1). Возвращает true, если успешно.</summary>
    public static bool Repair()
    {
        if (Inventory.Get("дерево") < 1) { ControlsHint.Notice("🪵 Ремонт щита: нужно дерево"); return false; }

        Inventory.Remove("дерево", 1);
        _repaired++;
        ControlsHint.Notice($"🛡️ Щит починен (всего {_repaired})");
        Debug.Log($"[ShieldRepair] щит починен #{_repaired}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _repaired = 0;
    }
}