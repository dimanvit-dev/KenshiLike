using UnityEngine;

/// <summary>
/// T-248: Свечи, фонари и масло (Kenshi/Bannerlord). Свечи, масляные лампы и фонари
/// дают свет ночью и в помещениях; нужны масло/жир и фитиль, а без света герой хуже
/// видит и чаще спотыкается. Упрощённо:
/// — Candles.Make(): сделать свечу/фонарь (тратит масло/жир и фитиль);
/// — счётчики: Made.
/// </summary>
public static class Candles
{
    private static int _made;
    private static int _oilUsed;
    private static int _wicksUsed;

    /// <summary>Свечей/фонарей сделано.</summary>
    public static int Made => _made;
    /// <summary>Масла использовано.</summary>
    public static int OilUsed => _oilUsed;
    /// <summary>Фитилей использовано.</summary>
    public static int WicksUsed => _wicksUsed;

    /// <summary>T-248: сделать свечу/фонарь. Возвращает true, если сделано.</summary>
    public static bool Make()
    {
        // Требуется масло ×1 и фитиль ×1
        if (Inventory.Get("масло") < 1) { ControlsHint.Notice("🕯️ Свечи: нужно масло"); return false; }
        if (Inventory.Get("фитиль") < 1) { ControlsHint.Notice("🕯️ Свечи: нужен фитиль"); return false; }

        Inventory.Remove("масло", 1);
        Inventory.Remove("фитиль", 1);
        _made++;
        _oilUsed++;
        _wicksUsed++;
        ControlsHint.Notice("🕯️ Свеча/фонарь сделан");
        Debug.Log($"[Candles] свеча #{_made}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _made = 0;
        _oilUsed = 0;
        _wicksUsed = 0;
    }
}