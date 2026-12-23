using UnityEngine;

/// <summary>
/// T-267: Кодекс чести и дуэли (Bannerlord). Грубость и оскорбление могут привести
/// к дуэли: можно извиниться, драться до первой крови или убить, что сильно меняет
/// репутацию. Упрощённо:
/// — HonorCode.Apologize(): извиниться;
/// — HonorCode.FirstBlood():/drаться до первой крови;
/// — HonorCode.Kill(): убить на дуэли;
/// — счётчики: Apologized, FirstBlood, Killed.
/// </summary>
public static class HonorCode
{
    private static int _apologized;
    private static int _firstBlood;
    private static int _killed;

    /// <summary>Извинений.</summary>
    public static int Apologized => _apologized;
    /// <summary>Дуэлей до первой крови.</summary>
    public static int FirstBlood => _firstBlood;
    /// <summary>Убийств на дуэли.</summary>
    public static int Killed => _killed;

    /// <summary>T-267: извиниться.</summary>
    public static void Apologize()
    {
        _apologized++;
        ControlsHint.Notice("🙇 Извинение принято");
        Debug.Log($"[HonorCode] извинение #{_apologized}");
    }

    /// <summary>T-267:/drаться до первой крови.</summary>
    public static void FirstBloodDuel()
    {
        _firstBlood++;
        ControlsHint.Notice("🩸 Дуэль до первой крови");
        Debug.Log($"[HonorCode] первая кровь #{_firstBlood}");
    }

    /// <summary>T-267: убить на дуэли.</summary>
    public static void Kill()
    {
        _killed++;
        ControlsHint.Notice("💀 Убийство на дуэли — репутация изменилась");
        Debug.Log($"[HonorCode] убийство #{_killed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _apologized = 0;
        _firstBlood = 0;
        _killed = 0;
    }
}