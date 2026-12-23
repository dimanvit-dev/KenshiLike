using UnityEngine;

/// <summary>
/// T-297: Заметание следов (Kenshi/Bannerlord). Следы на снегу выдают героя;
/// их можно заметать ветками, путать направление, уходить по камням и прятаться
/// в укрытиях от погони и волков. Упрощённо:
/// — TrackCovering.Cover(): замести следы;
/// — счётчики: Covered.
/// </summary>
public static class TrackCovering
{
    private static int _covered;

    /// <summary>Следов замето.</summary>
    public static int Covered => _covered;

    /// <summary>T-297: замести следы.</summary>
    public static void Cover()
    {
        _covered++;
        Debug.Log($"[TrackCovering] замело #{_covered}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _covered = 0;
    }
}