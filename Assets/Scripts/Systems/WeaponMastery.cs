using System.Collections.Generic;
using UnityEngine;

/// <summary>T-301 (HB01): мастерство оружия — герой растёт в той ветке, которой сражается.</summary>
public static class WeaponMastery
{
    public const int MaxLevel = 20;
    public static readonly string[] BranchIds = { "sword", "spear", "hammer", "sickle" };
    private static readonly Dictionary<string, float> _xp = new Dictionary<string, float>();

    public static string BranchOf(string weaponId)
    {
        switch (weaponId)
        {
            case "spear":
            case "naginata": return "spear";
            case "hammer":
            case "staff": return "hammer";
            case "sickle": return "sickle";
            default: return "sword";
        }
    }

    public static string BranchName(string branch)
    {
        switch (branch)
        {
            case "spear": return "Копьё";
            case "hammer": return "Дробящее";
            case "sickle": return "Серп";
            default: return "Меч";
        }
    }

    public static float XpForLevel(int level) => 60f + 50f * level;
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

    /// <summary>Прогресс внутри текущего уровня 0..1.</summary>
    public static float Progress(string branch)
    {
        int lvl = Level(branch);
        if (lvl >= MaxLevel) return 1f;
        float cur = Xp(branch) - TotalXpForLevel(lvl);
        return Mathf.Clamp01(cur / XpForLevel(lvl));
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
        float v = Mathf.Min(max, Xp(branch) + amount);
        _xp[branch] = v;
        int lvl = Level(branch);
        if (lvl > old) MasteryNotices.RankUp(branch, BranchName(branch), old, lvl, RankName(lvl));
    }

    public static void AddXpForWeapon(string weaponId, float amount) => AddXp(BranchOf(weaponId), amount);

    public static float DamageMultiplier(string weaponId)
    {
        string b = BranchOf(weaponId);
        return 1f + 0.01f * Level(b) + 0.02f * DestinyBoard.UnlockedCount(b);
    }

    public static float CritBonus(string weaponId)
    {
        string b = BranchOf(weaponId);
        return Mathf.Min(0.10f, 0.002f * Level(b) + 0.005f * DestinyBoard.UnlockedCount(b));
    }

    public static float RangeMultiplier(string weaponId)
    {
        string b = BranchOf(weaponId);
        return 1f + (b == "spear" ? 0.012f : 0.005f) * Level(b) + 0.01f * DestinyBoard.UnlockedCount(b);
    }

    public static float StaggerSeconds(string weaponId)
    {
        string b = BranchOf(weaponId);
        if (b != "hammer") return 0f;
        return Mathf.Min(0.45f, 0.12f + 0.012f * Level(b));
    }

    public static float SharpeningBonus(string weaponId) => 1f + 0.005f * Level(BranchOf(weaponId));

    public static List<SaveEntry> Snapshot()
    {
        var list = new List<SaveEntry>();
        foreach (var kv in _xp)
            list.Add(new SaveEntry { key = "wm:" + kv.Key, value = Mathf.RoundToInt(kv.Value) });
        return list;
    }

    public static void Restore(List<SaveEntry> saved)
    {
        _xp.Clear();
        if (saved == null) return;
        float max = TotalXpForLevel(MaxLevel);
        foreach (var e in saved)
        {
            if (e == null || string.IsNullOrEmpty(e.key) || !e.key.StartsWith("wm:")) continue;
            _xp[e.key.Substring(3)] = Mathf.Clamp(e.value, 0, (int)max);
        }
    }

    public static void ResetAll() => _xp.Clear();
}
