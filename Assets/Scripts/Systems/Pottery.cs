using UnityEngine;

/// <summary>
/// T-232: Гончарное дело (Kenshi/Bannerlord). Из глины лепят посуду, кувшины и кирпичи;
/// товары продаются, используются для хранения и строительства, а печь требует топлива.
/// Упрощённо:
/// — Pottery.Fire(): обжечь изделие (тратит глину и топливо);
/// — счётчики: Fired.
/// </summary>
public static class Pottery
{
    private static int _fired;
    private static int _clayUsed;
    private static int _fuelUsed;

    /// <summary>Изделий обжато.</summary>
    public static int Fired => _fired;
    /// <summary>Глины использовано.</summary>
    public static int ClayUsed => _clayUsed;
    /// <summary>Топлива использовано.</summary>
    public static int FuelUsed => _fuelUsed;

    /// <summary>T-232: обжечь гончарное изделие. Возвращает true, если обжато.</summary>
    public static bool Fire()
    {
        // Требуется глина ×1 и топливо ×1
        if (Inventory.Get("глина") < 1) { ControlsHint.Notice("🏺 Гончарня: нужна глина"); return false; }
        if (Inventory.Get("топливо") < 1) { ControlsHint.Notice("🏺 Гончарня: нужно топливо"); return false; }

        Inventory.Remove("глина", 1);
        Inventory.Remove("топливо", 1);
        _fired++;
        _clayUsed++;
        _fuelUsed++;
        ControlsHint.Notice("🏺 Гончарное изделие обжато");
        Debug.Log($"[Pottery] изделие #{_fired}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _fired = 0;
        _clayUsed = 0;
        _fuelUsed = 0;
    }
}