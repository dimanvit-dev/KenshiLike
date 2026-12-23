using UnityEngine;

/// <summary>
/// T-209: Кавалерийский удар (Mount & Blade). Разгон на лошади и таран копьём или
/// плечом сбивают врагов с ног; нужен разгон, есть риск падения и потери коня.
/// Упрощённо:
/// — CavalryCharge.Charge(): кавалерийский удар (шанс успеха 70%; риск падения 15%);
/// — счётчики: Charges, Hits, Falls.
/// </summary>
public static class CavalryCharge
{
    private static int _charges;
    private static int _hits;
    private static int _falls;

    /// <summary>Ударов совершено.</summary>
    public static int Charges => _charges;
    /// <summary>Врагов сбито.</summary>
    public static int Hits => _hits;
    /// <summary>Падений с лошади.</summary>
    public static int Falls => _falls;

    /// <summary>T-209: кавалерийский удар. Возвращает true, если враг сбит (70%).</summary>
    public static bool Charge()
    {
        _charges++;
        Debug.Log($"[CavalryCharge] удар #{_charges}");

        // Риск падения: 15%
        if (Random.value < 0.15f)
        {
            _falls++;
            ControlsHint.Notice("💀 Падение с лошади!");
            Debug.Log($"[CavalryCharge] падение #{_falls}");
            return false;
        }

        // Успех: 70% от оставшихся 85%
        if (Random.value < 0.7f)
        {
            _hits++;
            ControlsHint.Notice("🐎 Кавалерийский удар: враг сбит!");
            Debug.Log($"[CavalryCharge] сбит #{_hits}");
            return true;
        }

        ControlsHint.Notice("🐎 Кавалерийский удар: промах");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _charges = 0;
        _hits = 0;
        _falls = 0;
    }
}