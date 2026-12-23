using UnityEngine;

/// <summary>
/// T-265: Роботы-рабочие в мастерских (Kenshi). Починенные роботы руин трудятся в
/// мастерских и на складах, увеличивая выпуск; сбой или бунт роботов может обрушить
/// производство. Упрощённо:
/// — WorkshopRobots.Repair(): починить робота (тратит металл/энергозаряд);
/// — счётчики: Repaired, Output, Malfunctions.
/// </summary>
public static class WorkshopRobots
{
    private static int _repaired;
    private static int _output;
    private static int _malfunctions;

    /// <summary>Роботов починено.</summary>
    public static int Repaired => _repaired;
    /// <summary>Выпуска увеличено.</summary>
    public static int Output => _output;
    /// <summary>Сбоев.</summary>
    public static int Malfunctions => _malfunctions;

    /// <summary>T-265: починить робота. Возвращает true, если починен.</summary>
    public static bool Repair()
    {
        // Требуется металл ×2 и энергозаряд ×1
        if (Inventory.Get("металл") < 2) { ControlsHint.Notice("🤖 Робот: нужен металл ×2"); return false; }
        if (Inventory.Get("энергозаряд") < 1) { ControlsHint.Notice("🤖 Робот: нужен энергозаряд"); return false; }

        Inventory.Remove("металл", 2);
        Inventory.Remove("энергозаряд", 1);
        _repaired++;
        _output++;
        ControlsHint.Notice("🤖 Робот трудится в мастерской");
        Debug.Log($"[WorkshopRobots] робот #{_repaired}");

        // Сбой: 10%
        if (Random.value < 0.1f)
        {
            _malfunctions++;
            ControlsHint.Notice("⚠️ Сбой робота!");
            Debug.Log($"[WorkshopRobots] сбой #{_malfunctions}");
        }
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _repaired = 0;
        _output = 0;
        _malfunctions = 0;
    }
}