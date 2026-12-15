using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Активные и завершённые поручения: что взято, с какого счётчика считается прогресс,
/// что уже сдано. Награды выдаются при сдаче у NPC. Сохраняется в save.json.
/// </summary>
public static class QuestLog
{
    public class ActiveQuest
    {
        public string Id;
        public int Baseline;   // значение счётчика на момент взятия
    }

    private static readonly List<ActiveQuest> _active = new List<ActiveQuest>();
    private static readonly HashSet<string> _completed = new HashSet<string>();

    public static IReadOnlyList<ActiveQuest> Active => _active;
    public static bool IsCompleted(string id) => _completed.Contains(id);

    public static bool IsActive(string id)
    {
        foreach (var q in _active) if (q.Id == id) return true;
        return false;
    }

    /// <summary>Взять квест у NPC: фиксируем текущее значение счётчика.</summary>
    public static bool Accept(QuestDef def)
    {
        if (def == null || IsActive(def.id) || IsCompleted(def.id)) return false;
        _active.Add(new ActiveQuest { Id = def.id, Baseline = BaselineFor(def) });
        ControlsHint.Notice($"Поручение взято: {def.title}");
        return true;
    }

    private static int BaselineFor(QuestDef def)
    {
        switch (def.task)
        {
            case "bandit": return GameProgress.BanditsKilled;
            case "wolf": return Wolf.KillCount;
            case "robot": return GameProgress.RobotsKilled;
            case "poi": return def.poiKind == "watchtower" ? GameProgress.WatchtowerCleared : (def.poiKind == "oasis" ? GameProgress.OasisUsed : 0);
            case "chief": return GameProgress.ChieftainsKilled;
            case "prisoner": return GameProgress.PrisonersFreed;
            default: return 0;
        }
    }

    /// <summary>Текущий прогресс квеста (количество выполненных единиц).</summary>
    public static int Progress(QuestDef def)
    {
        if (def == null) return 0;
        int baseLine = 0;
        foreach (var q in _active) if (q.Id == def.id) baseLine = q.Baseline;

        switch (def.task)
        {
            case "bandit": return Mathf.Max(0, GameProgress.BanditsKilled - baseLine);
            case "wolf": return Mathf.Max(0, Wolf.KillCount - baseLine);
            case "robot": return Mathf.Max(0, GameProgress.RobotsKilled - baseLine);
            case "boss": return GameProgress.BossKilled ? 1 : 0;
            case "item": return Inventory.Get(def.itemId);
            case "deliver":
                {
                    foreach (var city in Cities.All)
                        if (city.Name == def.cityName) return 1; // доставка считается по факту подхода
                    return 0;
                }
            case "poi":
                {
                    int current = def.poiKind == "watchtower" ? GameProgress.WatchtowerCleared : (def.poiKind == "oasis" ? GameProgress.OasisUsed : 0);
                    return Mathf.Max(0, current - baseLine);
                }
            case "chief": return Mathf.Max(0, GameProgress.ChieftainsKilled - baseLine);
            case "prisoner": return Mathf.Max(0, GameProgress.PrisonersFreed - baseLine);
            default: return 0;
        }
    }

    public static bool IsComplete(QuestDef def) => def != null && Progress(def) >= Mathf.Max(1, def.target);

    /// <summary>Сдать квест: выдать награду, убрать из активных, запомнить как выполненный.</summary>
    public static bool TurnIn(QuestDef def)
    {
        if (def == null || !IsActive(def.id) || !IsComplete(def)) return false;

        if (def.rewardGold > 0) Inventory.Add("золото", def.rewardGold);
        if (!string.IsNullOrEmpty(def.rewardItem)) Inventory.Add(def.rewardItem);

        if (def.task == "item" && !string.IsNullOrEmpty(def.itemId))
            Inventory.Remove(def.itemId, Mathf.Max(1, def.target));

        _active.RemoveAll(q => q.Id == def.id);
        _completed.Add(def.id);

        string reward = def.rewardGold > 0 ? $"+{def.rewardGold} золота" : "";
        if (!string.IsNullOrEmpty(def.rewardItem)) reward += (reward.Length > 0 ? ", " : "") + def.rewardItem;
        ControlsHint.Notice($"Поручение сдано: {def.title} ({reward})");
        return true;
    }

    // ----- сохранение -----

    public static List<SaveEntry> ToSave()
    {
        var list = new List<SaveEntry>();
        foreach (var q in _active) list.Add(new SaveEntry { key = "A:" + q.Id, value = q.Baseline });
        foreach (var id in _completed) list.Add(new SaveEntry { key = "C:" + id, value = 1 });
        return list;
    }

    public static void Load(List<SaveEntry> entries)
    {
        _active.Clear();
        _completed.Clear();
        if (entries == null) return;

        foreach (var e in entries)
        {
            if (e == null || string.IsNullOrEmpty(e.key) || e.key.Length < 3) continue;
            string id = e.key.Substring(2);
            if (e.key.StartsWith("A:")) _active.Add(new ActiveQuest { Id = id, Baseline = e.value });
            else if (e.key.StartsWith("C:")) _completed.Add(id);
        }
    }
}
