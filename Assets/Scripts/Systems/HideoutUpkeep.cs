using UnityEngine;

/// <summary>
/// T-364 (HB19): содержание и довольство убежища — ежедневное содержание (еда/золото),
/// довольство жителей, бонусы/штрафы и риск бунта при нехватке.
/// API: DailyUpkeep(), Satisfaction(), MoraleBonus(), RebellionRisk().
/// Интегрируется с HideoutWorkers (еда/зарплата) и HideoutTiers (доход тира).
/// </summary>
public static class HideoutUpkeep
{
    private static int _satisfaction = 50; // 0..100: довольство жителей
    private static int _daysWithDeficit;   // дней подряд с дефицитом содержания
    private static int _rebellionEvents;  // количество бунтов
    private static int _totalUpkeepPaid;  // всего уплачено на содержание

    /// <summary>Уровень довольства (0..100).&lt;/summary&gt;
    public static int Satisfaction => _satisfaction;
    /// <summary>Дней подряд с дефицитом содержания.&lt;/summary&gt;
    public static int DaysWithDeficit => _daysWithDeficit;
    /// <summary>Количество бунтов (для самопроверки).&lt;/summary&gt;
    public static int RebellionEvents => _rebellionEvents;
    /// <summary>Всего уплачено на содержание (для самопроверки).&lt;/summary&gt;
    public static int TotalUpkeepPaid => _totalUpkeepPaid;

    /// <summary>
    /// Ежедневное содержание убежища: списывает еду и золото (содержание рабочих + содержание убежища),
    /// корректирует довольство; при дефиците — риск бунта.
    /// </summary>
    public static void DailyUpkeep(bool silent = false)
    {
        int tier = HideoutTiers.CurrentTier;
        var (_, _, income, workerLimit) = HideoutTiers.Bonuses(tier);

        // Потребности: еда (1 порция на рабочего + 1 на жителя) + золото (5 × тир на содержание)
        int workers = HideoutWorkers.TotalWorkers();
        int foodNeeded = workers + 1;
        int goldNeeded = tier * 5;

        int foodAvailable = Inventory.Get("еда");
        int goldAvailable = Inventory.Get("золото");

        bool foodDeficit = foodAvailable < foodNeeded;
        bool goldDeficit = goldAvailable < goldNeeded;

        if (!foodDeficit)
        {
            Inventory.Remove("еда", foodNeeded);
        }
        if (!goldDeficit)
        {
            Inventory.Remove("золото", goldNeeded);
            _totalUpkeepPaid += goldNeeded;
        }

        // Корректировка довольства
        if (!foodDeficit && !goldDeficit)
        {
            _satisfaction = Mathf.Min(100, _satisfaction + 2); // всё в порядке — довольство растёт
            _daysWithDeficit = 0;
        }
        else
        {
            _satisfaction = Mathf.Max(0, _satisfaction - 5); // дефицит — довольство падает
            _daysWithDeficit++;

            // Риск бунта: при довольстве < 20 и дефиците 3+ дней — бунт
            if (_satisfaction < 20 && _daysWithDeficit >= 3)
            {
                TriggerRebellion(silent);
            }
        }

        if (!silent)
        {
            string status = foodDeficit || goldDeficit
                ? $"дефицит (еда {(foodDeficit ? "нет" : "ок")}, золото {(goldDeficit ? "нет" : "ок")})"
                : $"содержание уплачено (-{goldNeeded} золота, -{foodNeeded} еды)";
            Debug.Log($"[HideoutUpkeep] день содержания: {status}, довольство {_satisfaction}");
        }
    }

    private static void TriggerRebellion(bool silent)
    {
        _rebellionEvents++;
        _satisfaction = 30; // после бунта довольство частично восстанавливается
        _daysWithDeficit = 0;

        // Штраф: часть золота разбросана/украдена (упрощённо — теряем 20% золота)
        int gold = Inventory.Get("золото");
        int lost = Mathf.RoundToInt(gold * 0.2f);
        if (lost > 0) Inventory.Remove("золото", lost);

        if (!silent) ControlsHint.Notice($"БУНТ в убежище! Потеряно {lost} золота, довольство {_satisfaction}");
        Debug.Log($"[HideoutUpkeep] бунт #{_rebellionEvents}: потеряно {lost} золота");
    }

    /// <summary>Бонус довольства: множитель дохода/производства (довольство 80+ — +20%, низкое &lt; 20 — -20%).&lt;/summary&gt;
    public static float MoraleBonus()
    {
        if (_satisfaction >= 80) return 1.2f;
        if (_satisfaction < 20) return 0.8f;
        return 1.0f;
    }

    /// <summary>Риск бунта (0..1): чем ниже довольство и больше дней дефицита, тем выше.&lt;/summary&gt;
    public static float RebellionRisk()
    {
        float satisfactionRisk = Mathf.Clamp01((30f - _satisfaction) / 30f); // 0 при 30+, 1 при 0
        float deficitRisk = Mathf.Clamp01(_daysWithDeficit / 5f);           // 0 при 0 дней, 1 при 5+
        return Mathf.Clamp01(satisfactionRisk * 0.6f + deficitRisk * 0.4f);
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        _satisfaction = 50;
        _daysWithDeficit = 0;
        _rebellionEvents = 0;
        _totalUpkeepPaid = 0;
        Debug.Log("[HideoutUpkeep] сброшено при новой игре");
    }

    /// <summary>M40 (HB20, T-370): восстановление довольства из save.json.</summary&gt;
    public static void SetSatisfaction(int value)
    {
        _satisfaction = Mathf.Clamp(value, 0, 100);
        Debug.Log($"[HideoutUpkeep] восстановлено довольство: {_satisfaction}");
    }
}