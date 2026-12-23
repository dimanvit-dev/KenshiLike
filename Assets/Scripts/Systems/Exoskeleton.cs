using UnityEngine;

/// <summary>
/// T-236: Сборка экзоскелета (Kenshi). Из найденных деталей собирается и улучшается
/// экзоскелет: фильтры, баллоны, сервоприводы и броня повышают защиту и грузоподъёмность.
/// Упрощённо:
/// — Exoskeleton.Assemble(): собрать экзоскелет (тратит металл/детали);
/// — счётчики: Assembled, Upgrades.
/// </summary>
public static class Exoskeleton
{
    private static int _assembled;
    private static int _upgrades;
    private static int _partsUsed;

    /// <summary>Экзоскелетов собрано.</summary>
    public static int Assembled => _assembled;
    /// <summary>Улучшений.</summary>
    public static int Upgrades => _upgrades;
    /// <summary>Деталей использовано.</summary>
    public static int PartsUsed => _partsUsed;

    /// <summary>T-236: собрать экзоскелет. Возвращает true, если собран.</summary>
    public static bool Assemble()
    {
        // Требуется металл ×3
        if (Inventory.Get("металл") < 3) { ControlsHint.Notice("🦾 Экзоскелет: нужно 3 металла"); return false; }

        Inventory.Remove("металл", 3);
        _assembled++;
        _partsUsed += 3;
        ControlsHint.Notice("🦾 Экзоскелет собран");
        Debug.Log($"[Exoskeleton] экзоскелет #{_assembled}");
        return true;
    }

    /// <summary>T-236: улучшить экзоскелет.</summary>
    public static void Upgrade()
    {
        _upgrades++;
        Debug.Log($"[Exoskeleton] улучшение #{_upgrades}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _assembled = 0;
        _upgrades = 0;
        _partsUsed = 0;
    }
}