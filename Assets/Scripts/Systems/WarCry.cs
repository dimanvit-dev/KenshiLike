using UnityEngine;

/// <summary>
/// T-119: Боевые кличи и устрашение (Mount & Blade). Активный клич героя снижает мораль
/// врагов и поднимает дух союзников; перезарядка и сила зависят от уровня и харизмы.
/// Упрощённо:
/// — WarCry.Shout(): клич (перезарядка 30 с); сила = уровень × харизма;
/// — эффект: мораль врагов −20%, союзников +20% (упрощённо: счётчики);
/// — счётчики: Cries, EnemyMoraleDrop, AllyMoraleBoost.
/// </summary>
public static class WarCry
{
    private static float _lastCryTime = -999f;
    private static int _cries;
    private static int _enemyMoraleDrop;
    private static int _allyMoraleBoost;

    private const float Cooldown = 30f;

    /// <summary>Кличей сделано.</summary>
    public static int Cries => _cries;
    /// <summary>Снижения морали врагов.</summary>
    public static int EnemyMoraleDrop => _enemyMoraleDrop;
    /// <summary>Подъёмов морали союзников.</summary>
    public static int AllyMoraleBoost => _allyMoraleBoost;

    /// <summary>T-119: боевой клич. Возвращает true, если клич удался (прошла перезарядка).</summary>
    public static bool Shout()
    {
        if (Time.time - _lastCryTime < Cooldown)
        {
            ControlsHint.Notice("📢 Клич ещё не готов!");
            return false;
        }

        _lastCryTime = Time.time;
        _cries++;

        // Сила клича: уровень × харизма (упрощённо: уровень)
        int power = GameProgress.PlayerLevel;
        _enemyMoraleDrop += power;
        _allyMoraleBoost += power;

        ControlsHint.Notice($"📢 Боевой клич! Мораль врагов −{power}%, союзников +{power}%");
        Debug.Log($"[WarCry] клич #{_cries}: сила {power}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _lastCryTime = -999f;
        _cries = 0;
        _enemyMoraleDrop = 0;
        _allyMoraleBoost = 0;
    }
}