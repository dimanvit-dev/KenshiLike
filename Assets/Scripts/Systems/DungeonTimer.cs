using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-374 (HB21): таймер и рекорды подземелий — лимит времени, бонус за скорость,
/// рекорды по типу/тиру, уведомления.
/// API: StartTimer(tier), TickTimer(dt), EndTimer(outcome), Record(tier, time), BestRecord(tier).
/// Интегрируется с DungeonRun (T-371) и DungeonModifiers (T-373).
/// </summary>
public static class DungeonTimer
{
    public class Record
    {
        public int tier;
        public float time;       // лучшее время (сек)
        public int day;          // день достижения
    }

    private static readonly Dictionary<int, Record> _records = new Dictionary<int, Record>();
    private static float _timer;
    private static float _timeLimit;
    private static bool _running;
    private static int _timeouts;
    private static int _speedBonusesEarned;
    private static int _totalSpeedBonusGold;

    /// <summary>Сколько раз таймер истёк (провал по времени).&lt;/summary&gt;
    public static int Timeouts => _timeouts;
    /// <summary>Сколько бонусов за скорость получено (для самопроверки).&lt;/summary&gt;
    public static int SpeedBonusesEarned => _speedBonusesEarned;
    /// <summary>Всего получено бонусов за скорость (золото).&lt;/summary&gt;
    public static int TotalSpeedBonusGold => _totalSpeedBonusGold;

    /// <summary>Оставшееся время (сек).&lt;/summary&gt;
    public static float TimeRemaining => _timer;
    /// <summary>Идёт ли отсчёт.&lt;/summary&gt;
    public static bool IsRunning => _running;

    /// <summary>Лимит времени по тиру: 120 + тир×30 сек (T1 — 150, T5 — 270).</summary&gt;
    public static float TimeLimitFor(int tier) => 120f + Mathf.Clamp(tier, 1, 5) * 30f;

    /// <summary>Начать отсчёт забега заданного тира.&lt;/summary&gt;
    public static void StartTimer(int tier, bool silent = false)
    {
        tier = Mathf.Clamp(tier, 1, 5);
        _timeLimit = TimeLimitFor(tier);
        _timer = _timeLimit;
        _running = true;
        if (!silent) ControlsHint.Notice($"Таймер подземелья T{tier}: {_timeLimit:0} сек");
        Debug.Log($"[DungeonTimer] таймер начат: T{tier}, лимит {_timeLimit:0} сек");
    }

    /// <summary>Тик таймера: уменьшает оставшееся время; при истечении — провал.&lt;/summary&gt;
    public static void TickTimer(float deltaTime)
    {
        if (!_running) return;

        _timer -= deltaTime;
        if (_timer <= 0f)
        {
            _timer = 0f;
            _running = false;
            _timeouts++;
            ControlsHint.Notice("Время подземелья истекло!");
            Debug.Log("[DungeonTimer] время истекло — провал");
        }
    }

    /// <summary>Завершить забег: если зачищено — начислить бонус за скорость (остаток времени × 2 золота).</summary&gt;
    public static void EndTimer(bool cleared, int tier = 0, bool silent = false)
    {
        if (!_running) return;
        _running = false;

        if (cleared && tier > 0)
        {
            // Бонус за скорость: остаток времени × 2 золота
            int bonus = Mathf.RoundToInt(_timer * 2f);
            if (bonus > 0)
            {
                Inventory.Add("золото", bonus, false);
                _speedBonusesEarned++;
                _totalSpeedBonusGold += bonus;
                if (!silent) ControlsHint.Notice($"Бонус за скорость: +{bonus} золота (остаток {_timer:0} сек)");
                Debug.Log($"[DungeonTimer] бонус за скорость: +{bonus} золота");
            }

            // Рекорд по тиру
            UpdateRecord(tier, _timeLimit - _timer);
        }
    }

    private static void UpdateRecord(int tier, float time)
    {
        if (!_records.ContainsKey(tier) || time < _records[tier].time)
        {
            _records[tier] = new Record { tier = tier, time = time, day = DayNightCycle.DayCount };
            Debug.Log($"[DungeonTimer] новый рекорд T{tier}: {time:0} сек");
        }
    }

    /// <summary>Лучшее время для тира (сек); 0 если рекорда нет.&lt;/summary&gt;
    public static float BestRecord(int tier)
    {
        return _records.ContainsKey(tier) ? _records[tier].time : 0f;
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        _records.Clear();
        _timer = 0f;
        _timeLimit = 0f;
        _running = false;
        _timeouts = 0;
        _speedBonusesEarned = 0;
        _totalSpeedBonusGold = 0;
        Debug.Log("[DungeonTimer] сброшено при новой игре");
    }
}