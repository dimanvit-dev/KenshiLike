using UnityEngine;

/// <summary>
/// T-286: Татуировки, шрамы и внешность (Kenshi/Bannerlord). Герой может менять причёску,
/// одежду, татуировки и шрамы; внешность влияет на узнаваемость, реплики NPC и отношение
/// жителей. Упрощённо:
/// — Appearance.Change(): сменить внешность;
/// — счётчики: Changed.
/// </summary>
public static class Appearance
{
    private static int _changed;

    /// <summary>Смен внешности.</summary>
    public static int Changed => _changed;

    /// <summary>T-286: сменить внешность.</summary>
    public static void Change()
    {
        _changed++;
        ControlsHint.Notice("💇 Внешность изменена");
        Debug.Log($"[Appearance] смена #{_changed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _changed = 0;
    }
}