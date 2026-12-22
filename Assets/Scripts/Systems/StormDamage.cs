using UnityEngine;

/// <summary>
/// T-137: Разрушение построек стихией (The Long Dark). Бури и обвалы повреждают дома,
/// мосты и укрепления; их можно чинить за ресурсы, получая благодарность. Упрощённо:
/// — StormDamage.Damage(structure): постройка повреждена (счётчик Damaged);
/// — StormDamage.Repair(structure): починка (тратит ресурсы: дерево/камень);
/// — счётчики: Damaged, Repaired.
/// </summary>
public static class StormDamage
{
    private static int _damaged;
    private static int _repaired;

    /// <summary>Повреждений.</summary>
    public static int Damaged => _damaged;
    /// <summary>Починено.</summary>
    public static int Repaired => _repaired;

    /// <summary>T-137: стихия повредила постройку. Возвращает true, если повреждено.</summary>
    public static bool Damage(string structure)
    {
        _damaged++;
        ControlsHint.Notice($"🌪️ «{structure}» повреждено стихией!");
        Debug.Log($"[StormDamage] повреждение #{_damaged}: {structure}");
        return true;
    }

    /// <summary>T-137: починить постройку. Возвращает true, если починено (тратит ресурсы).</summary>
    public static bool Repair(string structure)
    {
        // Требуется дерево ×1 или камень ×1
        if (Inventory.Get("дерево") >= 1)
        {
            Inventory.Remove("дерево", 1);
        }
        else if (Inventory.Get("камень") >= 1)
        {
            Inventory.Remove("камень", 1);
        }
        else
        {
            ControlsHint.Notice("🔨 Ремонт: нужны ресурсы (дерево/камень)");
            return false;
        }

        _repaired++;
        ControlsHint.Notice($"🔨 «{structure}» починено");
        Debug.Log($"[StormDamage] ремонт #{_repaired}: {structure}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _damaged = 0;
        _repaired = 0;
    }
}