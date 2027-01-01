using System.Collections.Generic;
using UnityEngine;

/// <summary>T-303 (HB01): мастерство ремёсел — кузнец, портной, плотник, алхимик, повар.</summary>
public static class CraftMastery
{
    public const int MaxLevel = 20;
    public static readonly string[] BranchIds = { "blacksmith", "tailor", "carpenter", "alchemist", "cook" };
    private static readonly Dictionary<string, float> _xp = new Dictionary<string, float>();

    public static string BranchName(string branch)
    {
        switch (branch)
        {
            case "tailor": return "Портной";
            case "carpenter": return "Плотник";
            case "alchemist": return "Алхимик";
            case "cook": return "Повар";
            default: return "Кузнец";
        }
    }

    /// <summary>Ветка рецепта: оружие/тяжёлая броня — кузнец, лёгкая/ткань — портной, еда/алхимия/дерево.</summary>
    public static string BranchForRecipe(Crafting.Recipe r)
    {
        if (r == null) return "blacksmith";
        if (r.Kind == Crafting.ResultKind.Weapon) return "blacksmith";
        if (r.Kind == Crafting.ResultKind.Armor)
        {
            string id = r.ResultId ?? "";
            if (id == "chain" || id == "scale" || id == "lacquer" || id == "plate") return "blacksmith";
            return "tailor";
        }
        string rid = (r.ResultId ?? "") + " " + (r.Id ?? "");
        if (rid.Contains("похлёб") || rid.Contains("хлеб") || rid.Contains("мясо") || rid.Contains("еда") ||
            rid.Contains("похлеб") || rid.Contains("рагу") || rid.Contains("каша")) return "cook";
        if (rid.Contains("бинт") || rid.Contains("маз") || rid.Contains("яд") || rid.Contains("настой") ||
            rid.Contains("зель") || rid.Contains("трав") || rid.Contains("алхим")) return "alchemist";
        if (rid.Contains("древк") || rid.Contains("дос") || rid.Contains("лук") || rid.Contains("стрел") ||
            rid.Contains("посох") || rid.Contains("древ") || rid.Contains("доск")) return "carpenter";
        return "tailor";
    }

    public static float XpForLevel(int level) => 50f + 45f * level;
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

    public static void AddXpForRecipe(Crafting.Recipe r, float amount) => AddXp(BranchForRecipe(r), amount);

    /// <summary>Шанс сэкономить единицу материала при крафте (0..0.25).</summary>
    public static float MaterialSaveChance(string branch)
    {
        return Mathf.Min(0.25f, 0.006f * Level(branch) + 0.01f * DestinyBoard.UnlockedCount(branch));
    }

    /// <summary>Множитель стоимости ремонта/заточки (0.70..1.0).</summary>
    public static float CostMultiplier(string branch)
    {
        return Mathf.Max(0.70f, 1f - 0.007f * Level(branch) - 0.01f * DestinyBoard.UnlockedCount(branch));
    }

    /// <summary>Бонус к качеству будущих предметов (0..0.5), используется системой качества.</summary>
    public static float QualityBonus(string branch)
    {
        return Mathf.Min(0.5f, 0.01f * Level(branch) + 0.02f * DestinyBoard.UnlockedCount(branch));
    }

    public static List<SaveEntry> Snapshot()
    {
        var list = new List<SaveEntry>();
        foreach (var kv in _xp)
            list.Add(new SaveEntry { key = "cm:" + kv.Key, value = Mathf.RoundToInt(kv.Value) });
        return list;
    }

    public static void Restore(List<SaveEntry> saved)
    {
        _xp.Clear();
        if (saved == null) return;
        float max = TotalXpForLevel(MaxLevel);
        foreach (var e in saved)
        {
            if (e == null || string.IsNullOrEmpty(e.key) || !e.key.StartsWith("cm:")) continue;
            _xp[e.key.Substring(3)] = Mathf.Clamp(e.value, 0, (int)max);
        }
    }

    public static void ResetAll() => _xp.Clear();
}
