using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-377 (HB21): награды за зачистку подземелья — финальный сундук и босс-гарант:
/// качество/зачарование лута по тиру и модификаторам, интеграция LootChest/RuinLoot.
/// API: GrantFinalReward(tier), BossDrop(tier), RewardQuality(tier, modifierBonus).
/// Интегрируется с DungeonRun (T-371), DungeonModifiers (T-373), LootChest, RuinLoot, ZoneLootScale.
/// </summary>
public static class DungeonRewards
{
    private static int _rewardsGranted;
    private static int _totalGoldRewarded;
    private static int _totalItemsRewarded;
    private static int _bossesDefeated;

    /// <summary>Сколько наград выдано (для самопроверки).&lt;/summary&gt;
    public static int RewardsGranted => _rewardsGranted;
    /// <summary>Всего золота выдано в наградах (для самопроверки).&lt;/summary&gt;
    public static int TotalGoldRewarded => _totalGoldRewarded;
    /// <summary>Всего предметов выдано в наградах (для самопроверки).&lt;/summary&gt;
    public static int TotalItemsRewarded => _totalItemsRewarded;
    /// <summary>Сколько боссов побеждено (для самопроверки).&lt;/summary&gt;
    public static int BossesDefeated => _bossesDefeated;

    /// <summary>Качество лута по тиру и модификаторам: базовое 1 + тир×0.2 + бонус модификатора (RichTreasure ×2).</summary&gt;
    public static float RewardQuality(int tier, bool richTreasureBonus = false)
    {
        tier = Mathf.Clamp(tier, 1, 5);
        float baseQuality = 1f + tier * 0.2f; // T1 — 1.2, T5 — 2.0
        float modBonus = richTreasureBonus ? 2.0f : 1.0f;
        return baseQuality * modBonus;
    }

    /// <summary>Выдать финальную награду за зачистку подземелья: золото + предметы по тиру и качеству.&lt;/summary&gt;
    public static void GrantFinalReward(int tier, bool silent = false)
    {
        tier = Mathf.Clamp(tier, 1, 5);
        _rewardsGranted++;

        float quality = RewardQuality(tier, DungeonModifiers.HasModifier(DungeonModifiers.ModifierKind.RichTreasure));

        // Золото: 100 × тир × качество
        int gold = Mathf.RoundToInt(100f * tier * quality);
        Inventory.Add("золото", gold, false);
        _totalGoldRewarded += gold;

        // Предметы: целебное зелье (1 за каждый тир × качество), железо (тир × качество)
        int potions = Mathf.Max(1, Mathf.RoundToInt(tier * quality));
        Inventory.Add("целебное зелье", potions, false);
        _totalItemsRewarded += potions;

        int iron = Mathf.Max(1, Mathf.RoundToInt(tier * quality * 0.5f));
        Inventory.Add("железо", iron, false);
        _totalItemsRewarded += iron;

        if (!silent)
        {
            ControlsHint.Notice($"Финальная награда T{tier}: +{gold} золота, +{potions} зелий, +{iron} железа (качество {quality:0.00})");
            WorldEventFeed.Report($"Подземелье T{tier} зачищено: получена награда", 0, Vector3.zero);
        }
        Debug.Log($"[DungeonRewards] финальная награда T{tier}: +{gold} золота, +{potions} зелий, +{iron} железа (качество {quality:0.00})");
    }

    /// <summary>Дроп босса: гарантированный редкий предмет + золото (босс-гарант).&lt;/summary&gt;
    public static void BossDrop(int tier, bool silent = false)
    {
        tier = Mathf.Clamp(tier, 1, 5);
        _bossesDefeated++;

        // Босс-гарант: катана (или топор для низких тиров) + много золота
        string weapon = tier >= 3 ? "катана" : "топор";
        Inventory.Add(weapon, 1, false);
        _totalItemsRewarded++;

        int gold = 200 * tier;
        Inventory.Add("золото", gold, false);
        _totalGoldRewarded += gold;

        if (!silent)
        {
            ControlsHint.Notice($"Босс побеждён! Дроп: {weapon} ×1, +{gold} золота");
            WorldEventFeed.Report($"Босс подземелья T{tier} побеждён", 0, Vector3.zero);
        }
        Debug.Log($"[DungeonRewards] дроп босса T{tier}: {weapon} ×1, +{gold} золота");
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        _rewardsGranted = 0;
        _totalGoldRewarded = 0;
        _totalItemsRewarded = 0;
        _bossesDefeated = 0;
        Debug.Log("[DungeonRewards] сброшено при новой игре");
    }
}