using UnityEngine;

/// <summary>
/// T-154: Починка и утепление одежды (The Long Dark). Одежда рвётся в бою и изнашивается;
/// её можно штопать, утеплять мехом и кожей, что влияет на защиту и тепло. Упрощённо:
/// — ClothingRepair.Repair(): штопать (тратит ткань ×1, +прочность);
/// — ClothingRepair.Insulate(): утеплить (тратит мех/кожа ×1, +тепло);
/// — счётчики: Repaired, Insulated.
/// </summary>
public static class ClothingRepair
{
    private static int _repaired;
    private static int _insulated;

    /// <summary>Починено.</summary>
    public static int Repaired => _repaired;
    /// <summary>Утеплено.</summary>
    public static int Insulated => _insulated;

    /// <summary>T-154: штопать одежду. Возвращает true, если есть ткань.</summary>
    public static bool Repair()
    {
        if (Inventory.Get("ткань") < 1) { ControlsHint.Notice("🧵 Починка: нужна ткань"); return false; }

        Inventory.Remove("ткань", 1);
        _repaired++;
        ControlsHint.Notice($"🧵 Одежда штопана (всего {_repaired})");
        Debug.Log($"[ClothingRepair] починка #{_repaired}");
        return true;
    }

    /// <summary>T-154: утеплить одежду. Возвращает true, если есть мех/кожа.</summary>
    public static bool Insulate()
    {
        if (Inventory.Get("шкура волка") < 1 && Inventory.Get("мех") < 1)
        {
            ControlsHint.Notice("🧥 Утепление: нужны мех/кожа");
            return false;
        }

        // Тратим шкуру или мех
        if (Inventory.Get("шкура волка") >= 1) Inventory.Remove("шкура волка", 1);
        else Inventory.Remove("мех", 1);

        _insulated++;
        ControlsHint.Notice($"🧥 Одежда утеплена (всего {_insulated})");
        Debug.Log($"[ClothingRepair] утепление #{_insulated}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _repaired = 0;
        _insulated = 0;
    }
}