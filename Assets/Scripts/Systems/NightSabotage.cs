using UnityEngine;

/// <summary>
/// T-179: Ночные диверсии в лагерях (Shadow of Mordor / War). Ночью можно пробраться в
/// лагерь, испортить припасы, поджечь палатку или украсть знамя, ослабив лагерь перед штурмом.
/// Упрощённо:
/// — NightSabotage.Sabotage(type): диверсия (шанс успеха 60%);
/// — счётчики: Sabotaged, byType.
/// </summary>
public static class NightSabotage
{
    public enum SabotageType { Supplies, Tent, Banner }

    private static int _supplies;
    private static int _tents;
    private static int _banners;
    private static int _successes;
    private static int _failures;

    /// <summary>Припасов испорчено.</summary>
    public static int Supplies => _supplies;
    /// <summary>Палаток подожжено.</summary>
    public static int Tents => _tents;
    /// <summary>Знамён украдено.</summary>
    public static int Banners => _banners;
    /// <summary>Успехов.</summary>
    public static int Successes => _successes;
    /// <summary>Провалов.</summary>
    public static int Failures => _failures;

    /// <summary>T-179: диверсия. Возвращает true, если успешно.</summary>
    public static bool Sabotage(SabotageType type)
    {
        if (Random.value < 0.6f)
        {
            _successes++;
            switch (type)
            {
                case SabotageType.Supplies: _supplies++; ControlsHint.Notice("🔥 Припасы испорчены!"); break;
                case SabotageType.Tent: _tents++; ControlsHint.Notice("🔥 Палатка подожжена!"); break;
                case SabotageType.Banner: _banners++; ControlsHint.Notice("🚩 Знамя украдено!"); break;
            }
            Debug.Log($"[NightSabotage] диверсия успешна: {type}");
            return true;
        }

        _failures++;
        ControlsHint.Notice("⚠️ Диверсия провалена: тревога!");
        Debug.Log($"[NightSabotage] диверсия провалена: {type}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _supplies = 0;
        _tents = 0;
        _banners = 0;
        _successes = 0;
        _failures = 0;
    }
}