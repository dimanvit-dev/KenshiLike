using UnityEngine;

/// <summary>
/// T-359 (HB18): бонус за риск — в серых/красных зонах повышен шанс редкого лута/золота,
/// счётчик рисковых находок и streak (серия подряд безсмертельных походов в опасные зоны).
/// API: RiskLootMultiplier(pos), RegisterRareFind(pos), Streak(), BestStreak().
/// Интегрируется в RuinLoot/LootChest (шанс редкого лута) и AdventureStats (статистика по P).
/// </summary>
public static class RiskReward
{
    private static int _rareFinds;
    private static int _currentStreak;
    private static int _bestStreak;
    private static float _lastDangerVisit; // Time.time последнего посещения опасной зоны (для streak)

    /// <summary>Сколько редких находок совершено (для самопроверки).</summary>
    public static int RareFinds => _rareFinds;
    /// <summary>Текущая streak (серия подряд).</summary>
    public static int Streak => _currentStreak;
    /// <summary>Лучшая streak (для статистики P).</summary>
    public static int BestStreak => _bestStreak;

    /// <summary>
    /// Множитель редкого лута/золота от режима зоны: безопасная — 1.0, серая — 1.3, красная — 1.6.
    /// Streak даёт бонус: +0.1 за каждый уровень streak (до +0.5).
    /// </summary>
    public static float RiskLootMultiplier(Vector3 pos)
    {
        var mode = ZoneRisk.RiskModeAt(pos);
        float baseMul;
        switch (mode)
        {
            case ZoneRisk.RiskMode.Safe: baseMul = 1.0f; break;
            case ZoneRisk.RiskMode.Gray: baseMul = 1.3f; break;
            default: baseMul = 1.6f; break; // Red
        }
        float streakBonus = Mathf.Min(0.5f, _currentStreak * 0.1f);
        return baseMul + streakBonus;
    }

    /// <summary>Зарегистрировать редкую находку в опасной зоне: rareFinds++, streak++ (если посещал опасную зону recently).</summary>
    public static void RegisterRareFind(Vector3 pos, bool silent = false)
    {
        var mode = ZoneRisk.RiskModeAt(pos);
        if (mode == ZoneRisk.RiskMode.Safe) return; // безопасная зона — не засчитывается

        _rareFinds++;
        _currentStreak++;
        if (_currentStreak > _bestStreak) _bestStreak = _currentStreak;
        _lastDangerVisit = Time.time;

        if (!silent)
            ControlsHint.Notice($"Рисковая находка #{_rareFinds} в {ZoneRisk.ModeName(mode)} зоне (streak {_currentStreak})");
        Debug.Log($"[RiskReward] редкая находка в {ZoneRisk.ModeName(mode)} зоне: всего {_rareFinds}, streak {_currentStreak}");
    }

    /// <summary>Сбросить streak (при смерти/нокауте в опасной зоне — серия прервана).</summary>
    public static void BreakStreak()
    {
        if (_currentStreak > 0)
        {
            Debug.Log($"[RiskReward] streak прервана: было {_currentStreak}, лучшая {_bestStreak}");
            _currentStreak = 0;
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _rareFinds = 0;
        _currentStreak = 0;
        _bestStreak = 0;
        _lastDangerVisit = 0f;
        Debug.Log("[RiskReward] сброшено при новой игре");
    }
}