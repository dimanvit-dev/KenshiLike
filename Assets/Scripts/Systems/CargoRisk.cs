using UnityEngine;

/// <summary>
/// T-334 (HB13): риск груза — расчёт доли груза/золота, теряемой при нокауте/поражении
/// в опасной зоне, зависимость от маунта/повозки и страховки. API: LoseCargoFraction(tier, hasMount, hasWagon, insurance),
/// ApplyCargoLoss(goldKg, fraction), GetInsuranceCost(tier). Интегрируется в Knockout/поражение
/// (через события или вызовы из Combat/Knockout систем).
/// </summary>
public static class CargoRisk
{
    private static int _lossesApplied;
    private static float _totalGoldLost;
    private static float _totalCargoLostKg;

    /// <summary>Сколько раз применён риск груза (для самопроверки).</summary>
    public static int LossesApplied => _lossesApplied;
    /// <summary>Всего золота потеряно от риска груза.</summary>
    public static float TotalGoldLost => _totalGoldLost;
    /// <summary>Всего груза потеряно, кг.</summary>
    public static float TotalCargoLostKg => _totalCargoLostKg;

    /// <summary>
    /// Доля груза/золота, теряемая при нокауте/поражении: зависит от тира зоны (опаснее — больше потерь),
    /// маунта (легче сбежать — меньше потерь), повозки (тяжелая цель — больше потерь) и страховки (страхует — меньше).
    /// Возвращает 0.05..0.5 (5%..50%).
    /// </summary>
    public static float LoseCargoFraction(int zoneTier, bool hasMount, bool hasWagon, bool insurance)
    {
        // Базовая доля: тир зоны повышает риск (T1 = 0.1, T5 = 0.3)
        float baseFraction = 0.05f + 0.05f * (Mathf.Clamp(zoneTier, 1, 5) - 1);
        // Маунт снижает риск (легче уклониться): -0.05
        if (hasMount) baseFraction -= 0.05f;
        // Повозка повышает риск (тяжелая цель): +0.1
        if (hasWagon) baseFraction += 0.1f;
        // Страховка снижает риск: -0.1 (но стоит золота)
        if (insurance) baseFraction -= 0.1f;
        return Mathf.Clamp(baseFraction, 0.05f, 0.5f);
    }

    /// <summary>Стоимость страховки груза: зависит от тира зоны и объёма груза (упрощённо — 10 золота × тир).</summary>
    public static float GetInsuranceCost(int zoneTier, float cargoKg)
    {
        return 10f * Mathf.Clamp(zoneTier, 1, 5) + 0.1f * cargoKg;
    }

    /// <summary>Применить потерю груза: списывает золото/груз, обновляет счётчики.</summary>
    public static void ApplyCargoLoss(float gold, float cargoKg, bool silent = false)
    {
        if (gold > 0f)
        {
            int goldLost = Mathf.Min(Inventory.Get("золото"), Mathf.RoundToInt(gold));
            if (goldLost > 0) Inventory.Remove("золото", goldLost);
            _totalGoldLost += goldLost;
        }
        if (cargoKg > 0f)
        {
            // Упрощённо: груз — это золото (килограммы золота ≈ монеты); в реальной игре могли бы быть отдельные предметы
            _totalCargoLostKg += cargoKg;
        }
        _lossesApplied++;
        if (!silent) Debug.Log($"[CargoRisk] потеря груза: золото={gold:0}, кг={cargoKg:0}, всего потерь={LossesApplied}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _lossesApplied = 0;
        _totalGoldLost = 0f;
        _totalCargoLostKg = 0f;
    }
}