using UnityEngine;

/// <summary>
/// T-291: Снежная слепота и защита глаз (Kenshi/Bannerlord). Яркий снег и солнце
/// слепят без тёмных очков или ткани; снежная слепота ухудшает обзор и точность,
/// пока глаза не отдохнут в тени. Упрощённо:
/// — SnowBlindness.GetBlind(): получить слепоту;
/// — счётчики: Blinded, Protected.
/// </summary>
public static class SnowBlindness
{
    private static int _blinded;
    private static int _protected;

    /// <summary>Слепота получена.</summary>
    public static int Blinded => _blinded;
    /// <summary>Защита надета.</summary>
    public static int Protected => _protected;

    /// <summary>T-291: получить снежную слепоту.</summary>
    public static void GetBlind()
    {
        _blinded++;
        ControlsHint.Notice("👁️ Снежная слепота: обзор ухудшен");
        Debug.Log($"[SnowBlindness] слепота #{_blinded}");
    }

    /// <summary>T-291: надеть защиту глаз.</summary>
    public static void Protect()
    {
        _protected++;
        Debug.Log($"[SnowBlindness] защита #{_protected}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _blinded = 0;
        _protected = 0;
    }
}