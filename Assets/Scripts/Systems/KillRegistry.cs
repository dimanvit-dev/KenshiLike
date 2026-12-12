using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveKillRecord { public string type; public int index; public int level; public float x, z; }

/// <summary>
/// D-04/M4-4 + аудит B-1: сохранение состояния мира — реестр убитых врагов.
/// Ключ записи привязан к типу и округлённой позиции спавна врага (а не к
/// порядковому индексу): сдвиг порядка спавна между сборками больше не «съедает»
/// чужих живых врагов при загрузке. Старые save.json (индексы) поддерживаются
/// через fallback-ветку.
/// </summary>
public static class KillRegistry
{
    private static readonly List<SaveKillRecord> _records = new List<SaveKillRecord>();
    private static readonly Dictionary<string, int> _nextIndex = new Dictionary<string, int>();

    /// <summary>Порядковый индекс спавна (legacy-поле для старых сейвов).</summary>
    public static int NextIndex(string type)
    {
        int cur;
        _nextIndex.TryGetValue(type, out cur);
        _nextIndex[type] = cur + 1;
        return cur;
    }

    /// <summary>Враг убит: запись привязана к типу + округлённой позиции спавна.</summary>
    public static void Record(string type, Vector3 pos, int level)
    {
        _records.Add(new SaveKillRecord
        {
            type = type,
            index = NextIndex(type),
            level = level,
            x = Mathf.Round(pos.x),
            z = Mathf.Round(pos.z)
        });
    }

    public static IReadOnlyList<SaveKillRecord> Records => _records;

    /// <summary>Загрузка реестра из сохранения + тихое удаление живых врагов с записанными ключами.</summary>
    public static void Load(List<SaveKillRecord> records)
    {
        _records.Clear();
        if (records != null) _records.AddRange(records);
        Apply();
    }

    /// <summary>Удалить живых врагов, чьи ключи есть в реестре (позиция или legacy-индекс).</summary>
    public static void Apply()
    {
        if (_records.Count == 0) return;

        var posKeys = new HashSet<string>();
        var legacyBandit = new HashSet<int>();
        var legacyWolf = new HashSet<int>();
        foreach (var r in _records)
        {
            if (r.x != 0f || r.z != 0f)
                posKeys.Add(r.type + "|" + (int)r.x + "|" + (int)r.z);
            else if (r.type == "bandit") legacyBandit.Add(r.index);
            else if (r.type == "wolf") legacyWolf.Add(r.index);
        }

        int removed = 0;
        foreach (var b in UnityEngine.Object.FindObjectsByType<Bandit>(FindObjectsSortMode.None))
        {
            if (b.IsDead) continue;
            if (posKeys.Contains(PosKey("bandit", b.SpawnPos)) || legacyBandit.Contains(b.SpawnIndex))
            { b.SilentRemove(); removed++; }
        }
        foreach (var w in UnityEngine.Object.FindObjectsByType<Wolf>(FindObjectsSortMode.None))
        {
            if (w.IsDead) continue;
            if (posKeys.Contains(PosKey("wolf", w.SpawnPos)) || legacyWolf.Contains(w.SpawnIndex))
            { w.SilentRemove(); removed++; }
        }

        if (removed > 0)
            Debug.Log($"[KillRegistry] после загрузки удалено ранее мёртвых врагов: {removed}");
    }

    private static string PosKey(string type, Vector3 pos) =>
        type + "|" + (int)Mathf.Round(pos.x) + "|" + (int)Mathf.Round(pos.z);
}