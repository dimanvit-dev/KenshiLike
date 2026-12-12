using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveKillRecord { public string type; public int index; public int level; }

/// <summary>
/// D-04/M4-4: сохранение состояния мира — реестр убитых врагов.
/// Spawn-позиции детерминированы (WorldGenerator.Awake делает Random.InitState(seed),
/// весь boot-порядок детерминирован), поэтому каждый бандит/волк имеет стабильный
/// индекс спавна между запусками. При загрузке сохранения враги с записанными
/// индексами тихо удаляются (без лута и уровня).
/// </summary>
public static class KillRegistry
{
    private static readonly List<SaveKillRecord> _records = new List<SaveKillRecord>();
    private static readonly Dictionary<string, int> _nextIndex = new Dictionary<string, int>();

    /// <summary>Индекс спавна следующего врага данного типа (0, 1, 2, ...).</summary>
    public static int NextIndex(string type)
    {
        int cur;
        _nextIndex.TryGetValue(type, out cur);
        _nextIndex[type] = cur + 1;
        return cur;
    }

    /// <summary>Враг убит: записать в реестр (сохранится через F5).</summary>
    public static void Record(string type, int index, int level)
    {
        _records.Add(new SaveKillRecord { type = type, index = index, level = level });
    }

    public static IReadOnlyList<SaveKillRecord> Records => _records;

    /// <summary>Загрузка реестра из сохранения + тихое удаление живых врагов с записанными индексами.</summary>
    public static void Load(List<SaveKillRecord> records)
    {
        _records.Clear();
        if (records != null) _records.AddRange(records);
        Apply();
    }

    /// <summary>Удалить живых врагов, чьи индексы есть в реестре (список снимка — безопасно).</summary>
    public static void Apply()
    {
        if (_records.Count == 0) return;

        var banditIdx = new HashSet<int>();
        var wolfIdx = new HashSet<int>();
        foreach (var r in _records)
        {
            if (r.type == "bandit") banditIdx.Add(r.index);
            else if (r.type == "wolf") wolfIdx.Add(r.index);
        }

        int removed = 0;
        // Полная квалификация: KillRegistry — статический класс вне иерархии UnityEngine.Object,
        // неквалифицированные унаследованные статические методы здесь недоступны (CS0103).
        foreach (var b in UnityEngine.Object.FindObjectsByType<Bandit>(FindObjectsSortMode.None))
            if (!b.IsDead && banditIdx.Contains(b.SpawnIndex)) { b.SilentRemove(); removed++; }
        foreach (var w in UnityEngine.Object.FindObjectsByType<Wolf>(FindObjectsSortMode.None))
            if (!w.IsDead && wolfIdx.Contains(w.SpawnIndex)) { w.SilentRemove(); removed++; }

        if (removed > 0)
            Debug.Log($"[KillRegistry] после загрузки удалено мёртвых ранее врагов: {removed}");
    }
}
