using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-057: Туман войны и карты (Outward). Неизвестные области открываются по мере посещения
/// и покупки карт; на карте появляются лишь известные ориентиры. Упрощённо: сетка ячеек
/// 100×100 м; ячейка открывается при посещении (герой в ней); покупка карты (у торговца) —
/// открывает область 5×5 ячеек вокруг героя. VisitedCount — число открытых ячеек.
/// </summary>
public static class FogOfWar
{
    private const float CellSize = 100f;
    private static readonly HashSet<long> _visited = new HashSet<long>();

    /// <summary>Число открытых ячеек (для тестов и UI).</summary>
    public static int VisitedCount => _visited.Count;

    private static long CellKey(Vector2 cell) => ((long)cell.x << 32) ^ ((long)cell.y & 0xFFFFFFFFL);

    /// <summary>Вызывается каждый кадр из FogOfWarDriver: отметить ячейку героя.</summary>
    public static void Tick()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 pos = player.transform.position;
        var cell = new Vector2(Mathf.FloorToInt(pos.x / CellSize), Mathf.FloorToInt(pos.z / CellSize));
        long key = CellKey(cell);

        if (!_visited.Contains(key))
        {
            _visited.Add(key);
            Debug.Log($"[FogOfWar] ячейка открыта: ({cell.x}, {cell.y}), всего {_visited.Count}");
        }
    }

    /// <summary>Покупка карты: открыть область 5×5 ячеек вокруг позиции (вызывается у торговца).</summary>
    public static void RevealArea(Vector3 center)
    {
        var centerCell = new Vector2(Mathf.FloorToInt(center.x / CellSize), Mathf.FloorToInt(center.z / CellSize));
        for (int dx = -2; dx <= 2; dx++)
            for (int dz = -2; dz <= 2; dz++)
            {
                var cell = new Vector2(centerCell.x + dx, centerCell.y + dz);
                _visited.Add(CellKey(cell));
            }

        ControlsHint.Notice("🗺️ Карта куплена: область открыта (5×5 ячеек)");
        WorldEventFeed.Report("Покупка карты: туман войны рассеян", 0, center);
        Debug.Log($"[FogOfWar] карта куплена: открыто ячеек {_visited.Count}");
    }

    /// <summary>T-057: форсировать открытие ячейки (для теста -fogofwartest).</summary>
    public static void ForceVisit(Vector3 pos)
    {
        var cell = new Vector2(Mathf.FloorToInt(pos.x / CellSize), Mathf.FloorToInt(pos.z / CellSize));
        _visited.Add(CellKey(cell));
        Debug.Log($"[FogOfWar] ячейка форсирована: ({cell.x}, {cell.y}), всего {_visited.Count}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame() => _visited.Clear();
}

/// <summary>Драйвер тумана войны.</summary>
public class FogOfWarDriver : MonoBehaviour
{
    private void Update() => FogOfWar.Tick();
}