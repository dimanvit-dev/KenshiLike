using UnityEngine;

/// <summary>
/// T-200: Вяление и копчение мяса (The Long Dark). У костра можно вялить и коптить мясо с
/// солью и травами; такая еда хранится дольше и сытнее, но требует времени и топлива.
/// Упрощённо:
/// — MeatCuring.Cure(): вялить/коптить (тратит мясо + соль/топливо);
/// — счётчики: Cured.
/// </summary>
public static class MeatCuring
{
    private static int _cured;
    private static int _fuelUsed;

    /// <summary>Звялено/копчено.</summary>
    public static int Cured => _cured;
    /// <summary>Топлива использовано.</summary>
    public static int FuelUsed => _fuelUsed;

    /// <summary>T-200: вялить/коптить мясо. Возвращает true, если есть ресурсы.</summary>
    public static bool Cure()
    {
        if (Inventory.Get("мясо") < 1) { ControlsHint.Notice("🥩 Вяление: нет мяса"); return false; }
        if (Inventory.Get("топливо") < 1) { ControlsHint.Notice("🔥 Вяление: нужно топливо"); return false; }

        Inventory.Remove("мясо", 1);
        Inventory.Remove("топливо", 1);
        _cured++;
        _fuelUsed++;
        Inventory.Add("вяленое мясо", 1, false);
        ControlsHint.Notice($"🥩 Мясо Вялено (всего {_cured})");
        Debug.Log($"[MeatCuring] вяление #{_cured}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _cured = 0;
        _fuelUsed = 0;
    }
}