using UnityEngine;

/// <summary>
/// T-313 (HB12): лут по тиру зоны — множитель ценности золота и бонус шанса редкого лута
/// от тира зоны (ZoneDanger.TierAt). T1 = базовые значения, T5 = ×2 золото и +0.32 к шансу редкого.
/// Интегрирован в RuinLoot (тайники руин) и LootChest (сундуки лагерей).
/// </summary>
public static class ZoneLootScale
{
    /// <summary>Множитель золота: как у ZoneDanger.LootMultiplier — 1.0 (T1) .. 2.0 (T5).</summary>
    public static float GoldMul(int tier) => ZoneDanger.LootMultiplier(tier);

    /// <summary>Бонус шанса редкого лута: 0 (T1) .. 0.32 (T5), прибавляется к базовым шансам.</summary>
    public static float RareBonus(int tier) => 0.08f * (Mathf.Clamp(tier, ZoneDanger.MinTier, ZoneDanger.MaxTier) - 1);

    /// <summary>Базовое золото × множитель тира (не меньше 1).</summary>
    public static int ScaleGold(int baseGold, int tier)
    {
        return Mathf.Max(1, Mathf.RoundToInt(baseGold * GoldMul(tier)));
    }

    /// <summary>Короткая строка для лога: «T3 ×1.50, редкий +0.16».</summary>
    public static string Describe(int tier)
    {
        return $"T{Mathf.Clamp(tier, ZoneDanger.MinTier, ZoneDanger.MaxTier)} ×{GoldMul(tier):0.00}, редкий +{RareBonus(tier):0.00}";
    }
}