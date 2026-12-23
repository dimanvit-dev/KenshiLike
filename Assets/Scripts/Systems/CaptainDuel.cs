using UnityEngine;

/// <summary>
/// T-281: Дуэль капитанов за власть (Bannerlord). После гибели главаря капитаны устраивают
/// дуэль за его место; можно подстроить исход, наблюдать или вмешаться ради выгоды.
/// Упрощённо:
/// — CaptainDuel.Rig(): подстроить исход (шанс 60%);
/// — счётчики: Rigged, Won.
/// </summary>
public static class CaptainDuel
{
    private static int _rigged;
    private static int _won;

    /// <summary>Исходов подстроено.</summary>
    public static int Rigged => _rigged;
    /// <summary>Побед в дуэли.</summary>
    public static int Won => _won;

    /// <summary>T-281: подстроить исход дуэли. Возвращает true, если исход подстроен (60%).</summary>
    public static bool Rig()
    {
        if (Random.value < 0.6f)
        {
            _rigged++;
            _won++;
            ControlsHint.Notice("🎭 Исход дуэли подстроен — власть за союзником");
            Debug.Log($"[CaptainDuel] подстройка #{_rigged}");
            return true;
        }
        Debug.Log("[CaptainDuel] подстройка провалена");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _rigged = 0;
        _won = 0;
    }
}