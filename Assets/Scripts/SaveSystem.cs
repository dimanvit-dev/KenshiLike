using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveEntry { public string key; public int value; }

[Serializable]
public class SaveData
{
    public int playerLevel;
    public int banditsKilled;
    public int wolfKills;
    public List<SaveEntry> items = new List<SaveEntry>();
    public float[] playerPos = new float[3];
    public List<SaveKillRecord> kills = new List<SaveKillRecord>(); // D-04: состояние мира (Agent B)
    public List<SaveEntry> reputation = new List<SaveEntry>();       // фракционная репутация (Agent B)
    public List<SaveEntry> chainStages = new List<SaveEntry>();      // этапы цепочек поручений (Agent B)
    public List<SaveEntry> ruins = new List<SaveEntry>();              // разграбленные чанки руин (Agent B)
}

/// <summary>
/// Сохранение прогресса: уровень игрока, счётчики убийств, инвентарь,
/// позиция персонажа. Файл save.json в persistentDataPath. F5 — сохранить, F9 — загрузить.
/// </summary>
public static class SaveSystem
{
    public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

    public static void Save()
    {
        var data = new SaveData
        {
            playerLevel = GameProgress.PlayerLevel,
            banditsKilled = GameProgress.BanditsKilled,
            wolfKills = Wolf.KillCount,
            items = new List<SaveEntry>()
        };
        foreach (var kv in Inventory.Entries)
            data.items.Add(new SaveEntry { key = kv.Key, value = kv.Value });
        data.kills = new List<SaveKillRecord>(KillRegistry.Records); // D-04 (Agent B)
        data.reputation = Reputation.ToSave(); // Agent B
        if (QuestSystem.Instance != null)
            data.chainStages = QuestSystem.Instance.GetChainStages(); // Agent B
        data.ruins = RuinLoot.ToSave(); // Agent B: разграбленные руины не воскрешаются

        var p = GameObject.Find("Player");
        if (p != null)
            data.playerPos = new[] { p.transform.position.x, p.transform.position.y, p.transform.position.z };

        try { File.WriteAllText(FilePath, JsonUtility.ToJson(data)); }
        catch (Exception e) { Debug.Log("Save failed: " + e.Message); }
    }

    public static bool Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return false;
            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            if (data == null) return false;

            GameProgress.PlayerLevel = data.playerLevel;
            GameProgress.BanditsKilled = data.banditsKilled;
            Wolf.KillCount = data.wolfKills;
            Inventory.Load(data.items);
            KillRegistry.Load(data.kills); // D-04: тихо удалить ранее убитых врагов (Agent B)
            Reputation.Load(data.reputation); // Agent B
            if (QuestSystem.Instance != null)
                QuestSystem.Instance.LoadChainStages(data.chainStages); // Agent B
            RuinLoot.Load(data.ruins); // Agent B

            var p = GameObject.Find("Player");
            if (p != null && data.playerPos != null && data.playerPos.Length == 3)
                p.transform.position = new Vector3(data.playerPos[0], data.playerPos[1], data.playerPos[2]);

            return true;
        }
        catch (Exception e)
        {
            Debug.Log("Load failed: " + e.Message);
            return false;
        }
    }
}