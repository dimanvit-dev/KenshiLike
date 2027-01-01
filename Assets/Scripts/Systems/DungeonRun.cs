using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-371 (HB20): модель забега подземелья — тир, состав комнат/этапов, таймер, награда,
/// состояния (старт/очистка/провал/выход). API: StartRun(tier), EndRun(outcome), CurrentState(),
/// RunTimer(), Reward(). Интегрируется с DungeonFloors (T-372) и Underground (T-031).
/// </summary>
public static class DungeonRun
{
    public enum RunState { NotStarted, Active, Cleared, Failed, Exited }

    private static RunState _state = RunState.NotStarted;
    private static int _currentTier;
    private static float _runTimer;
    private static float _runDuration;
    private static int _roomsCleared;
    private static int _totalRooms;
    private static int _rewardGold;
    private static int _rewardItems;
    private static int _runsCompleted;
    private static int _runsFailed;

    /// <summary>Текущее состояние забега.&lt;/summary&gt;
    public static RunState CurrentState => _state;
    /// <summary>Текущий тир подземелья (0 если не начат).&lt;/summary&gt;
    public static int CurrentTier => _currentTier;
    /// <summary>Оставшееся время забега (сек).&lt;/summary&gt;
    public static float RunTimer => _runTimer;
    /// <summary>Сколько комнат зачищено.&lt;/summary&gt;
    public static int RoomsCleared => _roomsCleared;
    /// <summary>Всего комнат в забеге.&lt;/summary&gt;
    public static int TotalRooms => _totalRooms;
    /// <summary>Награда за забег (золото).&lt;/summary&gt;
    public static int RewardGold => _rewardGold;
    /// <summary>Награда за забег (предметы).&lt;/summary&gt;
    public static int RewardItems => _rewardItems;
    /// <summary>Сколько забегов завершено (для самопроверки).&lt;/summary&gt;
    public static int RunsCompleted => _runsCompleted;
    /// <summary>Сколько забегов провалено (для самопроверки).&lt;/summary&gt;
    public static int RunsFailed => _runsFailed;

    /// <summary>Начать забег подземелья заданного тира: установить состояние Active, таймер, состав комнат.&lt;/summary&gt;
    public static bool StartRun(int tier, bool silent = false)
    {
        if (_state == RunState.Active)
        {
            if (!silent) ControlsHint.Notice("Забег уже активен");
            return false;
        }

        tier = Mathf.Clamp(tier, 1, 5);
        _state = RunState.Active;
        _currentTier = tier;
        _roomsCleared = 0;

        // Состав: 3–5 комнат в зависимости от тира (T1 — 3, T5 — 5)
        _totalRooms = 2 + tier;
        _runDuration = 120f + tier * 30f; // 150–270 сек
        _runTimer = _runDuration;

        _rewardGold = 0;
        _rewardItems = 0;

        if (!silent) ControlsHint.Notice($"Забег в подземелье T{tier} начат: {_totalRooms} комнат, таймер {_runDuration:0} с");
        Debug.Log($"[DungeonRun] забег начат: тир {tier}, комнат {_totalRooms}, время {_runDuration:0} с");

        // Генерация комнат/этажей (T-372)
        DungeonFloors.GenerateFloors(tier, _totalRooms);
        return true;
    }

    /// <summary>Тик забега: уменьшает таймер; при истечении — провал.&lt;/summary&gt;
    public static void TickRun(float deltaTime)
    {
        if (_state != RunState.Active) return;

        _runTimer -= deltaTime;
        if (_runTimer <= 0f)
        {
            EndRun("провал", silent: false);
        }
    }

    /// <summary>Зачистить комнату: увеличить счётчик; если все комнаты зачищены — забег очищен.&lt;/summary&gt;
    public static void ClearRoom(bool silent = false)
    {
        if (_state != RunState.Active) return;

        _roomsCleared++;
        if (_roomsCleared >= _totalRooms)
        {
            EndRun("очистка", silent);
        }
        else if (!silent)
        {
            ControlsHint.Notice($"Комната зачищена: {_roomsCleared}/{_totalRooms}");
        }
    }

    /// <summary>Завершить забег: начислить награду, установить состояние.&lt;/summary&gt;
    public static void EndRun(string outcome, bool silent = false)
    {
        if (_state != RunState.Active) return;

        switch (outcome)
        {
            case "очистка":
                _state = RunState.Cleared;
                _runsCompleted++;
                // Награда: золото (50 × тир × комнаты) + предметы (1 за каждую 2 комнаты)
                _rewardGold = 50 * _currentTier * _totalRooms;
                _rewardItems = _totalRooms / 2;
                Inventory.Add("золото", _rewardGold, false);
                if (_rewardItems > 0) Inventory.Add("целебное зелье", _rewardItems, false);
                // T-377 (HB21): финальная награда и босс-дроп по тиру/модификаторам
                DungeonRewards.GrantFinalReward(_currentTier, silent: true);
                DungeonRewards.BossDrop(_currentTier, silent: true);
                if (!silent) ControlsHint.Notice($"Забег подземелья T{_currentTier} очищен! Награда: +{_rewardGold} золота, +{_rewardItems} зелий");
                Debug.Log($"[DungeonRun] забег очищен: тир {_currentTier}, награда +{_rewardGold} золота, +{_rewardItems} зелий");
                break;

            case "провал":
                _state = RunState.Failed;
                _runsFailed++;
                // Штраф: потеря 10% золота
                int gold = Inventory.Get("золото");
                int loss = Mathf.RoundToInt(gold * 0.1f);
                if (loss > 0) Inventory.Remove("золото", loss);
                if (!silent) ControlsHint.Notice($"Забег подземелье T{_currentTier} провален! Потеряно {loss} золота");
                Debug.Log($"[DungeonRun] забег провален: тир {_currentTier}, потеряно {loss} золота");
                break;

            case "выход":
                _state = RunState.Exited;
                // Выход без награды, но без штрафа
                if (!silent) ControlsHint.Notice("Выход из подземелья");
                Debug.Log("[DungeonRun] выход из подземелья");
                break;
        }

        _currentTier = 0;
        _runTimer = 0f;
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        _state = RunState.NotStarted;
        _currentTier = 0;
        _runTimer = 0f;
        _roomsCleared = 0;
        _totalRooms = 0;
        _rewardGold = 0;
        _rewardItems = 0;
        _runsCompleted = 0;
        _runsFailed = 0;
        Debug.Log("[DungeonRun] сброшено при новой игре");
    }
}