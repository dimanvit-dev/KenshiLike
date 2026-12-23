using UnityEngine;

/// <summary>
/// T-293: Утепление и ремонт убежища (Kenshi/Bannerlord). В убежище чинят стены
/// и крышу, заделывают щели, ставят кровать и запас дров; утеплённый дом медленнее
/// остывает и лучше восстанавливает силы. Упрощённо:
/// — ShelterRepair.Repair(): отремонтировать (тратит дерево);
/// — счётчики: Repaired.
/// </summary>
public static class ShelterRepair
{
    private static int _repaired;
    private static int _woodUsed;

    /// <summary>Ремонтов проведено.</summary>
    public static int Repaired => _repaired;
    /// <summary>Дерева использовано.</summary>
    public static int WoodUsed => _woodUsed;

    /// <summary>T-293: отремонтировать убежище. Возвращает true, если отремонтировано.</summary>
    public static bool Repair()
    {
        // Требуется дерево ×2
        if (Inventory.Get("дерево") < 2) { ControlsHint.Notice("🏠 Убежище: нужно 2 дерева"); return false; }

        Inventory.Remove("дерево", 2);
        _repaired++;
        _woodUsed += 2;
        ControlsHint.Notice("🏠 Убежище утеплено: силы восстанавливаются быстрее");
        Debug.Log($"[ShelterRepair] ремонт #{_repaired}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _repaired = 0;
        _woodUsed = 0;
    }
}