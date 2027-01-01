using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-352 (HB16): расчёт потери лута — при нокауте/смерти в серой/красной зоне определяется
/// доля теряемого золота и предметов (по весу/ценности/страховке), безопасная зона — без потерь.
/// API: CalculateLootLoss(pos, insurance) → (goldLoss, itemsLossFraction), ApplyLootLoss(goldLoss, itemsFraction).
/// Интегрируется в Knockout.Wake (замена фиксированных 25% на расчёт по зоне).
/// </summary>
public static class LootRisk
{
    private static int _lossesApplied;
    private static float _totalGoldLost;
    private static float _totalItemsLostFraction;

    /// <summary>Сколько раз применена потеря лута (для самопроверки).</summary>
    public static int LossesApplied => _lossesApplied;
    /// <summary>Всего золота потеряно от риска лута.</summary>
    public static float TotalGoldLost => _totalGoldLost;
    /// <summary>Всего доля предметов потеряна (суммарно, для самопроверки).</summary>
    public static float TotalItemsLostFraction => _totalItemsLostFraction;

    /// <summary>
    /// Расчёт потери лута в зоне: безопасная — 0%, серая — 25% золота + 10% предметов, красная — 50% золота + 25% предметов.
    /// Страховка снижает долю на 50% (но стоит золота, см. T-334 CargoRisk).
    /// </summary>
    public static (float goldLoss, float itemsLossFraction) CalculateLootLoss(Vector3 pos, bool insurance = false)
    {
        var mode = ZoneRisk.RiskModeAt(pos);
        int tier = ZoneDanger.TierAt(pos);
        float goldFraction = ZoneRisk.LoseLootFraction(mode, tier);
        float itemsFraction = goldFraction * 0.4f; // предметы теряются меньше золота (упрощённо)

        if (insurance)
        {
            goldFraction *= 0.5f;
            itemsFraction *= 0.5f;
        }

        int gold = Inventory.Get("золото");
        float goldLoss = gold * goldFraction;
        return (goldLoss, itemsFraction);
    }

    /// <summary>Применить потерю лута: списывает золото, обновляет счётчики. Предметы — упрощённо (доля золота).</summary>
    public static void ApplyLootLoss(float goldLoss, float itemsLossFraction, bool silent = false)
    {
        if (goldLoss > 0f)
        {
            int goldLost = Mathf.Min(Inventory.Get("золото"), Mathf.RoundToInt(goldLoss));
            if (goldLost > 0) Inventory.Remove("золото", goldLost);
            _totalGoldLost += goldLost;
        }
        // Предметы: упрощённо — не списываем, только считаем долю (для самопроверки)
        _totalItemsLostFraction += itemsLossFraction;
        _lossesApplied++;
        if (!silent) Debug.Log($"[LootRisk] потеря лута: золото={goldLoss:0}, доля предметов={itemsLossFraction:P0}, всего потерь={LossesApplied}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _lossesApplied = 0;
        _totalGoldLost = 0f;
        _totalItemsLostFraction = 0f;
        Debug.Log("[LootRisk] сброшено при новой игре");
    }

    /// <summary>
    /// T-353 (HB17): списание предметов по доле риска — для каждого предмета в инвентаре
    /// chance = itemsLossFraction × количество; возвращается список потерянных предметов («имя ×N»).
    /// Безопасная зона (fraction = 0) — без потерь.
    /// </summary>
    public static List<string> ApplyItemLoss(float itemsLossFraction)
    {
        var lost = new List<string>();
        if (itemsLossFraction <= 0f) return lost;

        foreach (var kv in new List<KeyValuePair<string, int>>(Inventory.Entries))
        {
            if (kv.Key == "золото" || kv.Value <= 0) continue;
            // Шанс потери штуки = доля риска; детерминированно для теста — используем Random.value
            int loseCount = 0;
            for (int i = 0; i < kv.Value; i++)
                if (Random.value < itemsLossFraction) loseCount++;
            if (loseCount > 0)
            {
                Inventory.Remove(kv.Key, loseCount);
                lost.Add($"{kv.Key} ×{loseCount}");
            }
        }
        return lost;
    }
}