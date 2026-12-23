using UnityEngine;

/// <summary>
/// T-160: Руины с загадками и механизмами (Outward). В руинах встречаются рычаги, плиты
/// и символьные замки; правильная последовательность открывает тайник, ошибка запускает
/// ловушку или будит стражей. Упрощённо:
/// — RuinsPuzzles.Solve(): решить загадку (шанс 50%: тайник открыт; иначе — ловушка/стражи);
/// — счётчики: PuzzlesSolved, TrapsTriggered, GuardiansAwake.
/// </summary>
public static class RuinsPuzzles
{
    private static int _puzzlesSolved;
    private static int _trapsTriggered;
    private static int _guardiansAwake;

    /// <summary>Загадок решено.</summary>
    public static int PuzzlesSolved => _puzzlesSolved;
    /// <summary>Ловушек активировано.</summary>
    public static int TrapsTriggered => _trapsTriggered;
    /// <summary>Стражей разбужено.</summary>
    public static int GuardiansAwake => _guardiansAwake;

    /// <summary>T-160: решить загадку. Возвращает true, если тайник открыт.</summary>
    public static bool Solve()
    {
        if (Random.value < 0.5f)
        {
            _puzzlesSolved++;
            ControlsHint.Notice("🗝️ Загадка решена: тайник открыт!");
            Debug.Log($"[RuinsPuzzles] загадка решена #{_puzzlesSolved}");
            return true;
        }

        if (Random.value < 0.5f)
        {
            _trapsTriggered++;
            ControlsHint.Notice("⚠️ Ловушка активирована!");
            Debug.Log($"[RuinsPuzzles] ловушка #{_trapsTriggered}");
        }
        else
        {
            _guardiansAwake++;
            ControlsHint.Notice("👹 Стражи разбужены!");
            Debug.Log($"[RuinsPuzzles] стражи #{_guardiansAwake}");
        }
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _puzzlesSolved = 0;
        _trapsTriggered = 0;
        _guardiansAwake = 0;
    }
}