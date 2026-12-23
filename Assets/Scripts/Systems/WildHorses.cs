using UnityEngine;

/// <summary>
/// T-189: Укрощение диких лошадей (Red Dead Redemption 2). Диких лошадей можно выследить,
/// приручить и объездить; верховая лошадь ускоряет переходы и перевозит груз, но требует
/// корма и ухода. Упрощённо:
/// — WildHorses.Tame(): приручить лошадь (шанс 50%);
/// — счётчики: Tamed, Lost.
/// </summary>
public static class WildHorses
{
    private static int _tamed;
    private static int _lost;
    private static int _feedUsed;

    /// <summary>Лошадей приручено.</summary>
    public static int Tamed => _tamed;
    /// <summary>Потеряно лошадей.</summary>
    public static int Lost => _lost;
    /// <summary>Корма использовано.</summary>
    public static int FeedUsed => _feedUsed;

    /// <summary>T-189: приручить лошадь. Возвращает true, если успешно (50%).</summary>
    public static bool Tame()
    {
        if (Random.value < 0.5f)
        {
            _tamed++;
            ControlsHint.Notice("🐎 Лошадь приручена!");
            Debug.Log($"[WildHorses] приручение #{_tamed}");
            return true;
        }

        _lost++;
        ControlsHint.Notice("💀 Лошадь ушла в глушь");
        Debug.Log($"[WildHorses] потеря #{_lost}");
        return false;
    }

    /// <summary>T-189: кормить лошадь.</summary>
    public static void Feed()
    {
        if (Inventory.Get("сено") < 1) { ControlsHint.Notice("🌾 Лошадь: нужно сено"); return; }

        Inventory.Remove("сено", 1);
        _feedUsed++;
        Debug.Log($"[WildHorses] кормление #{_feedUsed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _tamed = 0;
        _lost = 0;
        _feedUsed = 0;
    }
}