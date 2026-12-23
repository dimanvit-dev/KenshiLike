using UnityEngine;

/// <summary>
/// T-288: Маски и смена одежды (Kenshi/Bannerlord). Маска или другая одежда скрывают
/// героя от стражи и меняют отношение жителей в соседних городах; маскировка спадает
/// при опознании. Упрощённо:
/// — Masks.Wear(): надеть маску;
/// — счётчики: Worn, Unmasked.
/// </summary>
public static class Masks
{
    private static int _worn;
    private static int _unmasked;

    /// <summary>Масок надето.</summary>
    public static int Worn => _worn;
    /// <summary>Опознаний.</summary>
    public static int Unmasked => _unmasked;

    /// <summary>T-288: надеть маску.</summary>
    public static void Wear()
    {
        _worn++;
        ControlsHint.Notice("🎭 Маска надета — стража не узнаёт");
        Debug.Log($"[Masks] маска #{_worn}");
    }

    /// <summary>T-288: опознание.</summary>
    public static void NoteUnmasked()
    {
        _unmasked++;
        ControlsHint.Notice("😑 Маску сняли — герой опознан!");
        Debug.Log($"[Masks] опознание #{_unmasked}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _worn = 0;
        _unmasked = 0;
    }
}