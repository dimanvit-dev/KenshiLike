using UnityEngine;

/// <summary>
/// T-166: Офицеры и приказчики каравана (Gothic / Elex). Можно нанять офицеров с навыками
/// торговли, охраны или ремонта; они ведут караван, снижают потери и дают бонусы отряду.
/// Упрощённо:
/// — CaravanOfficers.Hire(type): нанять офицера (тратит золото);
/// — бонус: снижение потерь (счётчик);
/// — счётчики: Hired, byType.
/// </summary>
public static class CaravanOfficers
{
    public enum OfficerType { Trader, Guard, Repairer }

    private static int _traders;
    private static int _guards;
    private static int _repairers;
    private static int _lossesReduced;

    /// <summary>Торговцев нанято.</summary>
    public static int Traders => _traders;
    /// <summary>Охранников нанято.</summary>
    public static int Guards => _guards;
    /// <summary>Ремонтников нанято.</summary>
    public static int Repairers => _repairers;
    /// <summary>Потерь снижено.</summary>
    public static int LossesReduced => _lossesReduced;

    /// <summary>T-166: нанять офицера. Возвращает true, если нанято (тратит золото).</summary>
    public static bool Hire(OfficerType type)
    {
        if (Inventory.Get("золото") < 100) { ControlsHint.Notice("💰 Офицеры: нужно 100 золота"); return false; }

        Inventory.Remove("золото", 100);
        _lossesReduced++;

        switch (type)
        {
            case OfficerType.Trader: _traders++; ControlsHint.Notice("📈 Торговец нанят: бонус торговли"); break;
            case OfficerType.Guard: _guards++; ControlsHint.Notice("🛡️ Охранник нанят: защита каравана"); break;
            case OfficerType.Repairer: _repairers++; ControlsHint.Notice("🔧 Ремонтник нанят: починка"); break;
        }

        Debug.Log($"[CaravanOfficers] офицер нанят: {type}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _traders = 0;
        _guards = 0;
        _repairers = 0;
        _lossesReduced = 0;
    }
}