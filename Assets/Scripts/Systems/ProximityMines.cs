using UnityEngine;

/// <summary>
/// T-239: Боевые мины и растяжки (Kenshi/Bannerlord). Сигнальные, осколочные и дымовые
/// растяжки ставятся на тропах и у лагеря; враги и звери подрываются, а мины можно
/// обезвредить. Упрощённо:
/// — ProximityMines.Plant(): поставить мину;
/// — счётчики: Planted, Detonated, Defused.
/// </summary>
public static class ProximityMines
{
    private static int _planted;
    private static int _detonated;
    private static int _defused;

    /// <summary>Мин поставлено.</summary>
    public static int Planted => _planted;
    /// <summary>Мин сработало.</summary>
    public static int Detonated => _detonated;
    /// <summary>Мин обезврежено.</summary>
    public static int Defused => _defused;

    /// <summary>T-239: поставить мину.</summary>
    public static void Plant()
    {
        _planted++;
        ControlsHint.Notice("💣 Мина поставлена");
        Debug.Log($"[ProximityMines] мина #{_planted}");
    }

    /// <summary>T-239: мина сработала.</summary>
    public static void NoteDetonated()
    {
        _detonated++;
        ControlsHint.Notice("💥 Мина сработала!");
        Debug.Log($"[ProximityMines] подрыв #{_detonated}");
    }

    /// <summary>T-239: мина обезврежена.</summary>
    public static void NoteDefused()
    {
        _defused++;
        Debug.Log($"[ProximityMines] обезврежена #{_defused}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _planted = 0;
        _detonated = 0;
        _defused = 0;
    }
}