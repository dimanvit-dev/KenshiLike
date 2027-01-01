using UnityEngine;

/// <summary>
/// T-361 (HB18): тиры убежища — T1–T5 с требованиями ресурсов/славы и бонусами
/// (слоты модулей, защита, доход, лимит рабочих). API: CurrentTier(), UpgradeTier(),
/// Requirements(tier) → (wood, stone, iron, fame), Bonuses(tier) → (moduleSlots, defense, income, workerLimit).
/// Интегрируется с ImprovisedShelter (T-098) и HideoutModules (T-362).
/// </summary>
public static class HideoutTiers
{
    public const int MinTier = 1;
    public const int MaxTier = 5;

    private static int _currentTier = MinTier;
    private static int _upgradesPerformed;

    /// <summary>Текущий тир убежища (1–5).</summary>
    public static int CurrentTier => _currentTier;
    /// <summary>Сколько апгрейдов сделано (для самопроверки).</summary>
    public static int UpgradesPerformed => _upgradesPerformed;

    /// <summary>Требования для апгрейда до тира: (дерево, камень, железо, слава). Тир 1 — базовое убежище (без требований).</summary>
    public static (int wood, int stone, int iron, int fame) Requirements(int tier)
    {
        tier = Mathf.Clamp(tier, MinTier, MaxTier);
        switch (tier)
        {
            case 1: return (0, 0, 0, 0);       // базовое — нет требований
            case 2: return (10, 5, 0, 10);     // малое убежище
            case 3: return (25, 15, 5, 30);    // укрепленное убежище
            case 4: return (50, 30, 15, 60);   // крепость
            default: return (100, 60, 30, 100);// твердыня
        }
    }

    /// <summary>Бонусы тира: (слоты модулей, защита, доход/день, лимит рабочих).</summary>
    public static (int moduleSlots, int defense, int income, int workerLimit) Bonuses(int tier)
    {
        tier = Mathf.Clamp(tier, MinTier, MaxTier);
        switch (tier)
        {
            case 1: return (2, 5, 5, 2);
            case 2: return (4, 15, 15, 4);
            case 3: return (6, 30, 30, 6);
            case 4: return (9, 50, 50, 9);
            default: return (12, 80, 80, 12);
        }
    }

    /// <summary>Проверить и выполнить апгрейд убежища до следующего тира: списать ресурсы/славу, повысить тир.</summary>
    public static bool UpgradeTier(bool silent = false)
    {
        if (_currentTier >= MaxTier)
        {
            if (!silent) ControlsHint.Notice($"Убежище уже максимального тира T{MaxTier}");
            return false;
        }

        int nextTier = _currentTier + 1;
        var (woodReq, stoneReq, ironReq, fameReq) = Requirements(nextTier);

        // Проверка ресурсов
        if (Inventory.Get("дерево") < woodReq || Inventory.Get("камень") < stoneReq || Inventory.Get("железо") < ironReq)
        {
            if (!silent) ControlsHint.Notice($"Не хватает ресурсов для T{nextTier}: дерево {woodReq}, камень {stoneReq}, железо {ironReq}");
            return false;
        }
        // Проверка славы (упрощённо — используем репутацию Нейтралов как прокси славы)
        int fame = Reputation.Get(Faction.Neutral);
        if (fame < fameReq)
        {
            if (!silent) ControlsHint.Notice($"Не хватает славы для T{nextTier}: нужно {fameReq}, есть {fame}");
            return false;
        }

        // Списание ресурсов
        if (woodReq > 0) Inventory.Remove("дерево", woodReq);
        if (stoneReq > 0) Inventory.Remove("камень", stoneReq);
        if (ironReq > 0) Inventory.Remove("железо", ironReq);
        // Слава — не списывается (репутация фракций не тратится; упрощение)

        _currentTier = nextTier;
        _upgradesPerformed++;
        var (slots, defense, income, workers) = Bonuses(_currentTier);
        if (!silent) ControlsHint.Notice($"Убежище улучшено до T{_currentTier}: слоты {slots}, защита {defense}, доход {income}/день, рабочие {workers}");
        Debug.Log($"[HideoutTiers] апгрейд до T{_currentTier}: слоты={slots}, защита={defense}, доход={income}, рабочие={workers}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _currentTier = MinTier;
        _upgradesPerformed = 0;
        Debug.Log("[HideoutTiers] сброшено при новой игре");
    }

    /// <summary>M40 (HB20, T-370): снимок текущего тира (для save.json).</summary>
    public static int SnapshotTier() => _currentTier;

    /// <summary>M40 (HB20, T-370): восстановление тира из save.json.</summary>
    public static void SetTier(int tier)
    {
        _currentTier = Mathf.Clamp(tier, MinTier, MaxTier);
        Debug.Log($"[HideoutTiers] восстановлен тир T{_currentTier}");
    }
}