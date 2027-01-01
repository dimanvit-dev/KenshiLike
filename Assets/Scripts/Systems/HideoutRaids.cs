using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-369 (HB19→HB20): рейды на убежище — периодические нападения по тиру убежища,
/// защита наёмниками/стенами, потери ресурсов/ремонт, уведомления.
/// API: TickRaid(dt), RaidCount(), LastRaidResult(), DefenseStrength().
/// Интегрируется с HideoutTiers (тир → частота/сила рейда), HideoutWorkers (защита), HideoutUpkeep (бунт как внутренний рейд).
/// </summary>
public static class HideoutRaids
{
    public class RaidResult
    {
        public int day;
        public int attackers;
        public bool defended;
        public int goldLost;
        public int resourcesLost;
    }

    private static readonly List<RaidResult> _raidHistory = new List<RaidResult>();
    private static float _nextRaidTime;
    private static int _raidsLaunched;
    private static int _raidsDefended;
    private static int _totalGoldLost;
    private static int _totalResourcesLost;

    /// <summary>Количество рейдов (запущено).&lt;/summary&gt;
    public static int RaidCount => _raidsLaunched;
    /// <summary>Сколько рейдов отбито (для самопроверки).&lt;/summary&gt;
    public static int RaidsDefended => _raidsDefended;
    /// <summary>Всего потеряно золота в рейдах (для самопроверки).&lt;/summary&gt;
    public static int TotalGoldLost => _totalGoldLost;
    /// <summary>Всего потеряно ресурсов в рейдах (для самопроверки).&lt;/summary&gt;
    public static int TotalResourcesLost => _totalResourcesLost;

    /// <summary>Сила защиты убежища: рабочие-ремонтники + бонус тира + довольство.&lt;/summary&gt;
    public static int DefenseStrength()
    {
        int tier = HideoutTiers.CurrentTier;
        var (_, _, _, workerLimit) = HideoutTiers.Bonuses(tier);
        int workers = HideoutWorkers.TotalWorkers();
        int repairmen = HideoutWorkers.WorkerCount(HideoutWorkers.WorkerKind.Repairman);

        // Базовая защита от тира + каждый рабочий даёт 2, ремонтник 5
        int baseDefense = tier * 5;
        int workerDefense = workers * 2 + repairmen * 5;
        int moraleMod = HideoutUpkeep.Satisfaction >= 60 ? 10 : (HideoutUpkeep.Satisfaction < 30 ? -10 : 0);

        return Mathf.Max(0, baseDefense + workerDefense + moraleMod);
    }

    /// <summary>Сила следующего рейда (враги): зависит от тира убежища и дня.&lt;/summary&gt;
    private static int NextRaidStrength(int day)
    {
        int tier = HideoutTiers.CurrentTier;
        // Чем выше тир и позже день — тем сильнее рейд (базово 5 + тир×3 + день/10)
        return 5 + tier * 3 + day / 10;
    }

    /// <summary>Тик рейдов: раз в игровые сутки (86400 с упрощённо — каждые 300 реальных секунд для теста) проверяется шанс рейда.&lt;/summary&gt;
    public static void TickRaid(float deltaTime, float dayProgress = 0f)
    {
        _nextRaidTime -= deltaTime;
        if (_nextRaidTime > 0f) return;

        // Интервал рейда: 300 с базово, минус 30 с за каждый тир (минимум 60 с)
        int tier = HideoutTiers.CurrentTier;
        float interval = Mathf.Max(60f, 300f - tier * 30f);
        _nextRaidTime = interval;

        // Шанс рейда: 30% + 5% за тир
        float chance = 0.3f + tier * 0.05f;
        if (Random.value > chance) return;

        LaunchRaid();
    }

    private static void LaunchRaid()
    {
        _raidsLaunched++;
        int day = DayNightCycle.DayCount;
        int attackers = NextRaidStrength(day);
        int defense = DefenseStrength();

        bool defended = defense >= attackers;
        var result = new RaidResult { day = day, attackers = attackers, defended = defended };

        if (defended)
        {
            _raidsDefended++;
            // Награда за оборону: золото (5 × attackers)
            int reward = attackers * 5;
            Inventory.Add("золото", reward, false);
            result.goldLost = 0;
            ControlsHint.Notice($"Рей #{_raidsLaunched} отбит! Награда +{reward} золота (защита {defense} vs {attackers})");
            Debug.Log($"[HideoutRaids] рейд #{_raidsLaunched} отбит: защита {defense} >= враги {attackers}, награда +{reward}");
        }
        else
        {
            // Потери: 20% золота + случайный ресурс
            int gold = Inventory.Get("золото");
            int goldLoss = Mathf.RoundToInt(gold * 0.2f);
            if (goldLoss > 0) Inventory.Remove("золото", goldLoss);
            result.goldLost = goldLoss;
            _totalGoldLost += goldLoss;

            // Потеря ресурса: дерево или камень (случайно)
            string resource = Random.value < 0.5f ? "дерево" : "камень";
            int resLoss = Mathf.Min(Inventory.Get(resource), attackers);
            if (resLoss > 0) Inventory.Remove(resource, resLoss);
            result.resourcesLost = resLoss;
            _totalResourcesLost += resLoss;

            ControlsHint.Notice($"Рейд #{_raidsLaunched} провален! Потери: -{goldLoss} золота, -{resLoss} {resource} (защита {defense} < враги {attackers})");
            Debug.Log($"[HideoutRaids] рейд #{_raidsLaunched} провален: защита {defense} < враги {attackers}, потери -{goldLoss} золота, -{resLoss} {resource}");
        }

        _raidHistory.Add(result);
        WorldEventFeed.Report(defended ? "Рейд на убежище отбит" : "Рейд разграбил убежище", 0, Vector3.zero);
    }

    /// <summary>Последний результат рейда (для самопроверки/отладки).&lt;/summary&gt;
    public static RaidResult LastRaidResult()
    {
        return _raidHistory.Count > 0 ? _raidHistory[_raidHistory.Count - 1] : null;
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        _raidHistory.Clear();
        _nextRaidTime = 300f;
        _raidsLaunched = 0;
        _raidsDefended = 0;
        _totalGoldLost = 0;
        _totalResourcesLost = 0;
        Debug.Log("[HideoutRaids] сброшено при новой игре");
    }
}