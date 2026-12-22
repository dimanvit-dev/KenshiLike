using UnityEngine;

/// <summary>
/// T-089: Вьючные и верховые животные (Red Dead Redemption 2). Лошадь или мул ускоряет
/// переходы и перевозит груз; животное можно потерять, украсть или вылечить. Упрощённо:
/// — у героя может быть вьючное животное (мул/лошадь): HavePackAnimal (0/1);
/// — вьючное животное: грузоподъёмность +20 (ёмкость инвентаря), скорость перехода ×1.2
///   (множитель читается PlayerController — упрощённо: публичный аксессор);
/// — животное можно потерять (сбежит при опасности — упрощённо: случайный шанс при Тревоге),
///   украсть (подкуп у фермера — T-080: Informants), вылечить (бинты 1 → животное здорово);
/// — счётчики приручений/потерь — для статистики.
/// </summary>
public static class PackAnimals
{
    private static int _have;          // 0 — нет животного, 1 — есть
    private static int _tamed;         // сколько приручено за сессию
    private static int _lost;          // сколько потеряно
    private static int _healed;        // сколько вылечено

    /// <summary>Есть ли вьючное животное.</summary>
    public static bool Have => _have > 0;
    /// <summary>Сколько приручено за сессию.</summary>
    public static int Tamed => _tamed;
    /// <summary>Сколько потеряно за сессию.</summary>
    public static int Lost => _lost;
    /// <summary>Сколько вылечено за сессию.</summary>
    public static int Healed => _healed;

    /// <summary>Грузоподъёмность от животного: +20 если есть, иначе 0.</summary>
    public static int CargoBonus => _have > 0 ? 20 : 0;

    /// <summary>Множитель скорости перехода: ×1.2 если есть животное, иначе ×1.</summary>
    public static float MoveMultiplier => _have > 0 ? 1.2f : 1f;

    /// <summary>T-089: животное приручено/куплено.</summary>
    public static void NoteTamed()
    {
        _have = 1;
        _tamed++;
        Debug.Log($"[PackAnimals] животное приручено #{_tamed}, груз +{CargoBonus}, скорость ×{MoveMultiplier}");
    }

    /// <summary>T-089: животное потеряно (сбежало).</summary>
    public static void NoteLost()
    {
        if (_have > 0)
        {
            _have = 0;
            _lost++;
            Debug.Log($"[PackAnimals] животное потеряно #{_lost}");
        }
    }

    /// <summary>T-089: животное вылечено (бинты 1). Возвращает true, если вылечено.</summary>
    public static bool NoteHealed()
    {
        if (_have > 0)
        {
            _healed++;
            Debug.Log($"[PackAnimals] животное вылечено #{_healed}");
            return true;
        }
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _have = 0;
        _tamed = 0;
        _lost = 0;
        _healed = 0;
    }
}