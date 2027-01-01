using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-372 (HB20): комнаты и этажи подземелья — генерация 3–5 комнат/волн врагов и сундуков,
/// переход на следующий этап после зачистки, финальная комната.
/// API: GenerateFloors(tier, roomCount), CurrentFloor(), EnterFloor(), FloorCleared(), FinalRoom().
/// Интегрируется с DungeonRun (T-371) и Underground (T-031).
/// </summary>
public static class DungeonFloors
{
    public class Floor
    {
        public int index;
        public int tier;
        public int enemyCount;
        public int chestCount;
        public bool cleared;
        public bool isFinal;
    }

    private static readonly List<Floor> _floors = new List<Floor>();
    private static int _currentFloorIndex;
    private static int _generatedCount;
    private static int _clearedCount;

    /// <summary>Текущий этаж (индекс).&lt;/summary&gt;
    public static int CurrentFloor => _currentFloorIndex;
    /// <summary>Сколько этажей сгенерировано (для самопроверки).&lt;/summary&gt;
    public static int GeneratedCount => _generatedCount;
    /// <summary>Сколько этажей зачищено (для самопроверки).&lt;/summary&gt;
    public static int ClearedCount => _clearedCount;

    /// <summary>Сгенерировать этапы подземелья: 3–5 комнат/волн в зависимости от тира, финальная комната.&lt;/summary&gt;
    public static void GenerateFloors(int tier, int roomCount)
    {
        _floors.Clear();
        _currentFloorIndex = 0;
        _generatedCount = 0;
        _clearedCount = 0;

        tier = Mathf.Clamp(tier, 1, 5);
        // Количество этажей: 3 (T1) … 5 (T5); roomCount уже задан DungeonRun (2 + tier)
        int floorCount = Mathf.Clamp(roomCount, 3, 5);

        for (int i = 0; i < floorCount; i++)
        {
            bool isFinal = (i == floorCount - 1);
            var floor = new Floor
            {
                index = i,
                tier = tier,
                enemyCount = isFinal ? tier * 3 : tier * 2, // финальная комната — больше врагов
                chestCount = isFinal ? 2 : 1,                // финальная — больше сундуков
                cleared = false,
                isFinal = isFinal
            };
            _floors.Add(floor);
            _generatedCount++;
        }

        Debug.Log($"[DungeonFloors] сгенерировано этажей: {floorCount} (тир {tier}, врагов в финале {_floors[_floors.Count - 1].enemyCount})");
    }

    /// <summary>Перейти на следующий этаж: если текущий зачищен — увеличить индекс; если финальный — забег очищен.&lt;/summary&gt;
    public static bool EnterFloor(bool silent = false)
    {
        if (_floors.Count == 0)
        {
            if (!silent) ControlsHint.Notice("Этажи не сгенерированы");
            return false;
        }

        // Отметить текущий этаж зачиленным
        if (_currentFloorIndex < _floors.Count)
        {
            var current = _floors[_currentFloorIndex];
            if (!current.cleared)
            {
                current.cleared = true;
                _clearedCount++;
            }
        }

        // Перейти на следующий
        if (_currentFloorIndex < _floors.Count - 1)
        {
            _currentFloorIndex++;
            var next = _floors[_currentFloorIndex];
            if (!silent) ControlsHint.Notice($"Этаж {next.index + 1}/{_floors.Count}: врагов {next.enemyCount}, сундуков {next.chestCount}");
            Debug.Log($"[DungeonFloors] переход на этаж {next.index + 1}: врагов {next.enemyCount}, сундуков {next.chestCount}");
            return true;
        }
        else
        {
            // Финальный этаж пройден — забег очищен
            if (!silent) ControlsHint.Notice("Финальная комната зачищена — забег подземелья очищен!");
            Debug.Log("[DungeonFloors] финальная комната зачищена");
            // Уведомить DungeonRun о завершении забега
            DungeonRun.ClearRoom(silent: true);
            return false;
        }
    }

    /// <summary>Зачистить текущий этаж: пометить cleared, увеличить счётчик.&lt;/summary&gt;
    public static bool FloorCleared(bool silent = false)
    {
        if (_currentFloorIndex >= _floors.Count) return false;

        var floor = _floors[_currentFloorIndex];
        if (floor.cleared)
        {
            if (!silent) ControlsHint.Notice("Этаж уже зачищен");
            return false;
        }

        floor.cleared = true;
        _clearedCount++;
        if (!silent) ControlsHint.Notice($"Этаж {floor.index + 1} зачищен (врагов побеждено: {floor.enemyCount})");
        Debug.Log($"[DungeonFloors] этаж {floor.index + 1} зачищен");
        return true;
    }

    /// <summary>Финальная комната: вернуть её описание (или null, если не сгенерирована).&lt;/summary&gt;
    public static Floor FinalRoom()
    {
        return _floors.Count > 0 ? _floors[_floors.Count - 1] : null;
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        _floors.Clear();
        _currentFloorIndex = 0;
        _generatedCount = 0;
        _clearedCount = 0;
        Debug.Log("[DungeonFloors] сброшено при новой игре");
    }
}