using UnityEngine;

/// <summary>
/// T-257: Сумки и рюкзаки (Kenshi/Bannerlord). Из кожи и ткани шьются сумки и рюкзаки
/// разных размеров; они увеличивают переносимый вес, а дорогие модели удобнее и прочнее.
/// Упрощённо:
/// — Bags.Sew(): сшить сумку (тратит ткань/кожу);
/// — счётчики: Sewn.
/// </summary>
public static class Bags
{
    private static int _sewn;
    private static int _clothUsed;

    /// <summary>Сумок сшито.</summary>
    public static int Sewn => _sewn;
    /// <summary>Ткани использовано.</summary>
    public static int ClothUsed => _clothUsed;

    /// <summary>T-257: сшить сумку. Возвращает true, если сшито.</summary>
    public static bool Sew()
    {
        // Требуется ткань ×2
        if (Inventory.Get("ткань") < 2) { ControlsHint.Notice("🎒 Сумки: нужна ткань ×2"); return false; }

        Inventory.Remove("ткань", 2);
        _sewn++;
        _clothUsed += 2;
        ControlsHint.Notice("🎒 Сумка сшита: переносимый вес +");
        Debug.Log($"[Bags] сумка #{_sewn}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _sewn = 0;
        _clothUsed = 0;
    }
}