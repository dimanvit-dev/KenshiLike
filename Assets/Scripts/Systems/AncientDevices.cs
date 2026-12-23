using UnityEngine;

/// <summary>
/// T-252: Древние устройства (Kenshi). В руинах находятся древние механизмы с необычными
/// эффектами — свет, подъёмники, ловушки; их активируют деталями и энергией. Упрощённо:
/// — AncientDevices.Activate(): активировать устройство (тратит детали/энергию);
/// — счётчики: Activated.
/// </summary>
public static class AncientDevices
{
    private static int _activated;
    private static int _partsUsed;
    private static int _energyUsed;

    /// <summary>Устройств активировано.</summary>
    public static int Activated => _activated;
    /// <summary>Деталей использовано.</summary>
    public static int PartsUsed => _partsUsed;
    /// <summary>Энергии использовано.</summary>
    public static int EnergyUsed => _energyUsed;

    /// <summary>T-252: активировать древнее устройство. Возвращает true, если активировано.</summary>
    public static bool Activate()
    {
        // Требуется металл ×1 и энергозаряд ×1
        if (Inventory.Get("металл") < 1) { ControlsHint.Notice("⚙️ Древнее устройство: нужен металл"); return false; }
        if (Inventory.Get("энергозаряд") < 1) { ControlsHint.Notice("⚙️ Древнее устройство: нужен энергозаряд"); return false; }

        Inventory.Remove("металл", 1);
        Inventory.Remove("энергозаряд", 1);
        _activated++;
        _partsUsed++;
        _energyUsed++;
        ControlsHint.Notice("⚙️ Древнее устройство активировано");
        Debug.Log($"[AncientDevices] устройство #{_activated}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _activated = 0;
        _partsUsed = 0;
        _energyUsed = 0;
    }
}