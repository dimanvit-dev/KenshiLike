using UnityEngine;

/// <summary>
/// T-222: Религия и культы (Kenshi/Bannerlord). В поселениях появляются жрецы и культы:
/// подношения, обряды и паломники влияют на мораль, репутацию и пожертвования.
/// Упрощённо:
/// — ReligionCults.Offer(): сделать подношение (тратит золото);
/// — счётчики: Offered, Donations.
/// </summary>
public static class ReligionCults
{
    private static int _offered;
    private static int _donations;
    private static int _goldGiven;

    /// <summary>Подношений сделано.</summary>
    public static int Offered => _offered;
    /// <summary>Пожертвований получено.</summary>
    public static int Donations => _donations;
    /// <summary>Золота отдано.</summary>
    public static int GoldGiven => _goldGiven;

    /// <summary>T-222: сделать подношение. Возвращает true, если сделано.</summary>
    public static bool Offer()
    {
        // Требуется золото ×10
        if (Inventory.Get("золото") < 10) { ControlsHint.Notice("⛪ Культ: нужно 10 золота"); return false; }

        Inventory.Remove("золото", 10);
        _offered++;
        _goldGiven += 10;
        ControlsHint.Notice("⛪ Подношение сделано");
        Debug.Log($"[ReligionCults] подношение #{_offered}");

        // Пожертвование: 30%
        if (Random.value < 0.3f)
        {
            _donations++;
            int gold = Random.Range(5, 25);
            Inventory.Add("золото", gold, false);
            ControlsHint.Notice($"⛪ Паломник оставил пожертвование: +{gold}");
            Debug.Log($"[ReligionCults] пожертвование #{_donations}: +{gold}");
        }
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _offered = 0;
        _donations = 0;
        _goldGiven = 0;
    }
}