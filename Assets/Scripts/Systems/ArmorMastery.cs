using System.Collections.Generic;
using UnityEngine;

/// <summary>T-302 (HB01): мастерство брони — лёгкая / средняя / тяжёлая ветки.</summary>
public static class ArmorMastery
{
    public const int MaxLevel = 20;
    public static readonly string[] BranchIds = { "light", "medium", "heavy" };
    private static readonly Dictionary<string, float> _xp = new Dictionary<string, float>();

    public static string BranchOf(string armorId)
    {
        switch (armorId)
        {
            case "padded":
            case "chain":
            case "scale": return "medium";
            case "lacquer":
            case "plate": return "heavy";
            default: return "light"; // rags, leather, cloak
        }
    }

    public static string BranchName(string branch)
    {
        switch (branch)
        {
            case "medium": return "Средняя броня";
            case "heavy": return "Тяжёлая броня";
            default: return "Лёгкая броня";
        }
    }

    public static float XpForLevel(int level) => 70f + 55f * level;
    public static float TotalXpForLevel(int level)
    {
        float t = 0f;
        for (int i = 0; i < level; i++) t += XpForLevel(i);
        return t;
    }

    public static float Xp(string branch)
    {
        float v;
        return _xp.TryGetValue(branch, out v) ? v : 0f;
    }

    public static int Level(string branch)
    {
        float xp = Xp(branch);
        int lvl = 0;
        while (lvl < MaxLevel && xp >= TotalXpForLevel(lvl + 1)) lvl++;
        return lvl;
    }

    public static float Progress(string branch)
    {
        int lvl = Level(branch);
        if (lvl >= MaxLevel) return 1f;
        return Mathf.Clamp01((Xp(branch) - TotalXpForLevel(lvl)) / XpForLevel(lvl));
    }

    public static string RankName(int level)
    {
        if (level >= 20) return "Грандмастер";
        if (level >= 15) return "Мастер";
        if (level >= 10) return "Адепт";
        if (level >= 5) return "Ученик";
        return "Новичок";
    }

    public static void AddXp(string branch, float amount)
    {
        if (amount <= 0f || string.IsNullOrEmpty(branch)) return;
        int old = Level(branch);
        float max = TotalXpForLevel(MaxLevel);
        _xp[branch] = Mathf.Min(max, Xp(branch) + amount);
        int lvl = Level(branch);
        if (lvl > old) MasteryNotices.RankUp(branch, BranchName(branch), old, lvl, RankName(lvl));
    }

    public static void AddXpForArmor(string armorId, float amount) => AddXp(BranchOf(armorId), amount);

    /// <summary>Множитель к паспортной защите брони (учитывает уровень и открытые узлы).</summary>
    public static float ProtectionMultiplier(string armorId)
    {
        string b = BranchOf(armorId);
        return 1f + 0.01f * Level(b) + 0.015f * DestinyBoard.UnlockedCount(b);
    }

    /// <summary>Множитель износа брони (меньше — медленнее изнашивается).</summary>
    public static float WearResist(string armorId)
    {
        string b = BranchOf(armorId);
        return Mathf.Max(0.55f, 1f - 0.012f * Level(b) - 0.015f * DestinyBoard.UnlockedCount(b));
    }

    public static List<SaveEntry> Snapshot()
    {
        var list = new List<SaveEntry>();
        foreach (var kv in _xp)
            list.Add(new SaveEntry { key = "am:" + kv.Key, value = Mathf.RoundToInt(kv.Value) });
        return list;
    }

    public static void Restore(List<SaveEntry> saved)
    {
        _xp.Clear();
        if (saved == null) return;
        float max = TotalXpForLevel(MaxLevel);
        foreach (var e in saved)
        {
            if (e == null || string.IsNullOrEmpty(e.key) || !e.key.StartsWith("am:")) continue;
            _xp[e.key.Substring(3)] = Mathf.Clamp(e.value, 0, (int)max);
        }
    }

    public static void ResetAll() => _xp.Clear();
}
