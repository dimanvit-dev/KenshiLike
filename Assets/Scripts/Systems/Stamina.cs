using UnityEngine;

/// <summary>
/// T-156: Выносливость и усталость (The Long Dark). Бег, прыжки и уклонения расходуют
/// выносливость; при нуле герой задыхается и медленнее восстанавливается. Упрощённо:
/// — Stamina.Spend(amount): тратить выносливость (бег/прыжок/уклонение);
/// — при нуле: задыхание (скорость −50%);
/// — восстановление: +10/с в покое;
/// — счётчики: Spents, Exhaustions.
/// </summary>
public static class Stamina
{
    private const float MaxStamina = 100f;
    private static float _current = MaxStamina;
    private static int _spents;
    private static int _exhaustions;

    /// <summary>Текущая выносливость (0-100).</summary>
    public static float Current => _current;
    /// <summary>Сливов выносливости.</summary>
    public static int Spents => _spents;
    /// <summary>Задыханий.</summary>
    public static int Exhaustions => _exhaustions;

    /// <summary>T-156: потратить выносливость. Возвращает true, если хватило.</summary>
    public static bool Spend(float amount)
    {
        if (_current < amount)
        {
            _exhaustions++;
            Debug.Log($"[Stamina] zadyhanie → exhaustion #{_exhaustions}");
            return false;
        }

        _current -= amount;
        _spents++;
        return true;
    }

    /// <summary>T-156: восстановление (+10/с в покое).</summary>
    public static void Recover(float deltaTime)
    {
        _current = Mathf.Min(MaxStamina, _current + 10f * deltaTime);
    }

    /// <summary>T-156: множитель скорости (1.0 или 0.5 при задыхании).</summary>
    public static float SpeedMultiplier => _current <= 0f ? 0.5f : 1.0f;

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _current = MaxStamina;
        _spents = 0;
        _exhaustions = 0;
    }
}