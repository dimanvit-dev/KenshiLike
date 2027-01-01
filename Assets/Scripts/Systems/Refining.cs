using UnityEngine;

/// <summary>T-322 (HB03): переработка «2 сырья → 1 материал» по тирам с бонусом мастерства.</summary>
public static class Refining
{
    public static int MaxRefinable(string kind, int tier) => Inventory.Get(TierResources.Raw(kind, tier)) / 2;

    public static bool CanRefine(string kind, int tier, int count, out string reason)
    {
        if (tier < 1 || tier > TierResources.MaxTier) { reason = "неверный тир"; return false; }
        if (count <= 0) { reason = "выберите количество"; return false; }
        string raw = TierResources.Raw(kind, tier);
        int need = count * 2;
        int have = Inventory.Get(raw);
        if (have < need) { reason = $"нужно {raw} ×{need} (есть {have})"; return false; }
        reason = "";
        return true;
    }

    public static string BranchOf(string kind)
    {
        switch (kind)
        {
            case "wood": return "carpenter";
            case "leather": case "cloth": return "tailor";
            case "stone": return "carpenter";
            default: return "blacksmith";
        }
    }

    public static bool Refine(string kind, int tier, int count)
    {
        string reason;
        if (!CanRefine(kind, tier, count, out reason)) { ControlsHint.Notice("Переработка: " + reason); return false; }
        string raw = TierResources.Raw(kind, tier);
        string refined = TierResources.RefinedName(kind, tier);
        Inventory.Remove(raw, count * 2);
        string branch = BranchOf(kind);
        int bonus = Random.value < CraftMastery.MaterialSaveChance(branch) ? 1 : 0;
        Inventory.Add(refined, count + bonus, false);
        CraftMastery.AddXp(branch, 6f * count);
        ControlsHint.Notice($"Переработано: {refined} ×{count + bonus}" + (bonus > 0 ? " (+1 бонус)" : ""));
        Debug.Log($"[Refining] {raw} ×{count * 2} -> {refined} ×{count + bonus} (мастерство {branch})");
        return true;
    }
}
