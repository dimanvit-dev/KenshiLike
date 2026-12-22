using UnityEngine;

/// <summary>
/// T-172: Святилища-испытания и благословения (Gothic / Elex). Древние святилища предлагают
/// испытание (бой, загадка, подношение); успех даёт временное благословение и подсказку,
/// провал — проклятие. Упрощённо:
/// — Shrines.Test(): испытание (шанс 50%: благословение/проклятие);
/// — счётчики: Tested, Blessed, Cursed.
/// </summary>
public static class Shrines
{
    private static int _tested;
    private static int _blessed;
    private static int _cursed;

    /// <summary>Испытаний пройдено.</summary>
    public static int Tested => _tested;
    /// <summary>Благословений получено.</summary>
    public static int Blessed => _blessed;
    /// <summary>Проклятий наложено.</summary>
    public static int Cursed => _cursed;

    /// <summary>T-172: испытание в святилище. Возвращает true, если благословение.</summary>
    public static bool Test()
    {
        _tested++;

        if (Random.value < 0.5f)
        {
            _blessed++;
            ControlsHint.Notice("✨ Благословение святилища!");
            Debug.Log($"[Shrines] благословение #{_blessed}");
            return true;
        }

        _cursed++;
        ControlsHint.Notice("💀 Проклятие святилища!");
        Debug.Log($"[Shrines] проклятие #{_cursed}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _tested = 0;
        _blessed = 0;
        _cursed = 0;
    }
}