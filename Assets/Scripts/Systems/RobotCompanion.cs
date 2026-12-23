using UnityEngine;

/// <summary>
/// T-225: Робот-компаньон (Kenshi). Починенный и перепрограммированный робот руин
/// следует за героем, носит груз, чинит снаряжение и воюет, но требует энергозарядов.
/// Упрощённо:
/// — RobotCompanion.Repair(): починить робота (тратит детали/энергозаряды);
/// — счётчики: Repaired, Tasks.
/// </summary>
public static class RobotCompanion
{
    private static int _repaired;
    private static int _tasks;
    private static int _energyUsed;

    /// <summary>Роботов починено.</summary>
    public static int Repaired => _repaired;
    /// <summary>Задач выполнено.</summary>
    public static int Tasks => _tasks;
    /// <summary>Энергии использовано.</summary>
    public static int EnergyUsed => _energyUsed;

    /// <summary>T-225: починить робота. Возвращает true, если починен.</summary>
    public static bool Repair()
    {
        // Требуется металл ×2 и энергозаряд ×1
        if (Inventory.Get("металл") < 2) { ControlsHint.Notice("🤖 Робот: нужен металл ×2"); return false; }
        if (Inventory.Get("энергозаряд") < 1) { ControlsHint.Notice("🤖 Робот: нужен энергозаряд"); return false; }

        Inventory.Remove("металл", 2);
        Inventory.Remove("энергозаряд", 1);
        _repaired++;
        _energyUsed++;
        _tasks++;
        ControlsHint.Notice("🤖 Робот починен и перепрограммирован");
        Debug.Log($"[RobotCompanion] робот #{_repaired}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _repaired = 0;
        _tasks = 0;
        _energyUsed = 0;
    }
}