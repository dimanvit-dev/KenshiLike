using UnityEngine;

/// <summary>
/// T-243: Самодельная тачка (Kenshi/Bannerlord). Из досок и колёс собирается тачка
/// или повозка для тяжёлого лута; на бездорожье она замедляет, а колёса ломаются
/// и требуют ремонта. Упрощённо:
/// — Handcart.Build(): собрать тачку (тратит дерево);
/// — счётчики: Built, Repaired.
/// </summary>
public static class Handcart
{
    private static int _built;
    private static int _repaired;
    private static int _woodUsed;

    /// <summary>Тачек собрано.</summary>
    public static int Built => _built;
    /// <summary>Колёс отремонтировано.</summary>
    public static int Repaired => _repaired;
    /// <summary>Дерева использовано.</summary>
    public static int WoodUsed => _woodUsed;

    /// <summary>T-243: собрать тачку. Возвращает true, если собрана.</summary>
    public static bool Build()
    {
        // Требуется дерево ×4
        if (Inventory.Get("дерево") < 4) { ControlsHint.Notice("🛒 Тачка: нужно 4 дерева"); return false; }

        Inventory.Remove("дерево", 4);
        _built++;
        _woodUsed += 4;
        ControlsHint.Notice("🛒 Тачка собрана");
        Debug.Log($"[Handcart] тачка #{_built}");
        return true;
    }

    /// <summary>T-243: починить колесо.</summary>
    public static void Repair()
    {
        _repaired++;
        Debug.Log($"[Handcart] ремонт #{_repaired}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _built = 0;
        _repaired = 0;
        _woodUsed = 0;
    }
}