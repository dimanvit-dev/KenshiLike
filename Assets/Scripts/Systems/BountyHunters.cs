using UnityEngine;

/// <summary>
/// T-180: Соревнование охотников за головами (Shadow of Mordor / War). Другие охотники
/// за головами берут цели наперегонки; можно перехватить добычу, объединиться за долю или
/// убрать конкурента. Упрощённо:
/// — BountyHunters.Intercept(): перехватить цель (шанс 50%);
/// — счётчики: Intercepted, Shared, Eliminated.
/// </summary>
public static class RivalHunters
{
    private static int _intercepted;
    private static int _shared;
    private static int _eliminated;

    /// <summary>Перехвачено целей.</summary>
    public static int Intercepted => _intercepted;
    /// <summary>Объединений.</summary>
    public static int Shared => _shared;
    /// <summary>Убрано конкурентов.</summary>
    public static int Eliminated => _eliminated;

    /// <summary>T-180: перехватить цель. Возвращает true, если перехвачено (50%).</summary>
    public static bool Intercept()
    {
        if (Random.value < 0.5f)
        {
            _intercepted++;
            ControlsHint.Notice("🎯 Цель перехвачена!");
            Debug.Log($"[BountyHunters] перехват #{_intercepted}");
            return true;
        }

        Debug.Log("[BountyHunters] перехват провален");
        return false;
    }

    /// <summary>T-180: объединиться за долю.</summary>
    public static void NoteShared()
    {
        _shared++;
        Debug.Log($"[BountyHunters] объединение #{_shared}");
    }

    /// <summary>T-180: убрать конкурента.</summary>
    public static void NoteEliminated()
    {
        _eliminated++;
        ControlsHint.Notice("💀 Конкурент устранён");
        Debug.Log($"[BountyHunters] устранение #{_eliminated}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _intercepted = 0;
        _shared = 0;
        _eliminated = 0;
    }
}