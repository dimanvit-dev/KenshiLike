using UnityEngine;

/// <summary>
/// T-238: Артефакты с побочными эффектами (S.T.A.L.K.E.R./Kenshi). Реликвии дают
/// сильный бонус, но оборачиваются радиацией, пси-давлением, голодом или жаждой;
/// нужен выбор и защита. Упрощённо:
/// — CursedArtifacts.Use(): использовать артефакт (бонус + побочный эффект);
/// — счётчики: Used, SideEffects.
/// </summary>
public static class CursedArtifacts
{
    private static int _used;
    private static int _sideEffects;

    /// <summary>Артефактов использовано.</summary>
    public static int Used => _used;
    /// <summary>Побочных эффектов.</summary>
    public static int SideEffects => _sideEffects;

    /// <summary>T-238: использовать артефакт. Возвращает true, если бонус получен.</summary>
    public static bool Use()
    {
        _used++;
        ControlsHint.Notice("💎 Артефакт активирован: бонус... но есть цена");
        Debug.Log($"[CursedArtifacts] использование #{_used}");

        // Побочный эффект: 40%
        if (Random.value < 0.4f)
        {
            _sideEffects++;
            ControlsHint.Notice("☢️ Побочный эффект артефакта!");
            Debug.Log($"[CursedArtifacts] побочный эффект #{_sideEffects}");
            return false;
        }
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _used = 0;
        _sideEffects = 0;
    }
}