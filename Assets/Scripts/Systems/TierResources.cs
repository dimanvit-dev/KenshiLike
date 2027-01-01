using UnityEngine;

/// <summary>T-321 (HB03): тирные сырые и переработанные ресурсы T1–T4.</summary>
public static class TierResources
{
    public const int MaxTier = 4;
    public static readonly string[] Kinds = { "ore", "wood", "leather", "cloth", "stone" };

    public static string KindName(string kind)
    {
        switch (kind)
        {
            case "wood": return "Древесина";
            case "leather": return "Кожа";
            case "cloth": return "Ткань";
            case "stone": return "Камень";
            default: return "Руда";
        }
    }

    public static string Raw(string kind, int tier)
    {
        tier = Mathf.Clamp(tier, 1, MaxTier);
        switch (kind)
        {
            case "wood": return "древесина T" + tier;
            case "leather": return "кожа T" + tier;
            case "cloth": return "ткань T" + tier;
            case "stone": return "камень T" + tier;
            default: return "руда T" + tier;
        }
    }

    public static string RefinedName(string kind, int tier)
    {
        tier = Mathf.Clamp(tier, 1, MaxTier);
        switch (kind)
        {
            case "wood": return "доска T" + tier;
            case "leather": return "кожаная полоса T" + tier;
            case "cloth": return "рулон ткани T" + tier;
            case "stone": return "каменный блок T" + tier;
            default: return "слиток T" + tier;
        }
    }

    public static float Weight(string kind) => kind == "wood" || kind == "stone" ? 1.2f : 0.8f;
    public static int Price(string kind, int tier) => 8 + Mathf.Clamp(tier, 1, MaxTier) * 9;
    public static void ResetForNewGame() { }
}
