using UnityEngine;

/// <summary>
/// T-182: Маскировка под бандита и устранение часовых (Red Dead Redemption 2). Одежда
/// бандита позволяет ненадолго сливаться с толпой; часовых можно бесшумно устранять со спины,
/// а тело спрятать, пока не подняли тревогу. Упрощённо:
/// — Masquerade.Disguise(): надеть одежду бандита (временный эффект);
/// — Masquerade.EliminateGuard(): устранить часового (шанс успеха 70%);
/// — счётчики: Disguised, Eliminated.
/// </summary>
public static class Masquerade
{
    private static int _disguised;
    private static int _eliminated;
    private static int _alerted;

    /// <summary>Маскировок использовано.</summary>
    public static int Disguised => _disguised;
    /// <summary>Часовых устранено.</summary>
    public static int Eliminated => _eliminated;
    /// <summary>Тревог поднято.</summary>
    public static int Alerted => _alerted;

    /// <summary>T-182: надеть одежду бандита. Возвращает true, если маскировка доступна.</summary>
    public static bool Disguise()
    {
        _disguised++;
        ControlsHint.Notice("🎭 Маскировка надета: сливаешься с толпой");
        Debug.Log($"[Masquerade] маскировка #{_disguised}");
        return true;
    }

    /// <summary>T-182: устранить часового. Возвращает true, если устранено (70%).</summary>
    public static bool EliminateGuard()
    {
        if (Random.value < 0.7f)
        {
            _eliminated++;
            ControlsHint.Notice("🔪 Часовой устранён бесшумно");
            Debug.Log($"[Masquerade] устранение #{_eliminated}");
            return true;
        }

        _alerted++;
        ControlsHint.Notice("⚠️ Тревога поднята!");
        Debug.Log($"[Masquerade] тревога #{_alerted}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _disguised = 0;
        _eliminated = 0;
        _alerted = 0;
    }
}