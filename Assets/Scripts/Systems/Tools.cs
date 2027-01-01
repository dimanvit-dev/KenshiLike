using UnityEngine;

/// <summary>
/// T-323 (HB12): инструменты по тирам — кирка/топор/нож/молот T1–T4.
/// Каждый инструмент: тир (1–4, 0 = сломан), износ от использования, ремонт за тирное сырьё,
/// улучшение за 2× сырья текущего тира. Множители: добыча (кирка/топор/нож) и крафт (молот),
/// шанс бонусного ресурса. Потребление: Quarry (кирка), Forage (нож), Firewood.Chop (топор),
/// Crafting.Craft (молот — к шансу экономии материалов). Сброс в новой игре.
/// </summary>
public static class Tools
{
    public const int MinTier = 1;
    public const int MaxTier = 4;

    public enum Kind { Pick, Axe, Knife, Hammer }

    private static readonly int[] _tier = new int[] { MinTier, MinTier, MinTier, MinTier };
    private static readonly float[] _wear = new float[] { 1f, 1f, 1f, 1f }; // 1 — целый, 0 — сломан
    private static readonly int[] _repairTier = new int[] { MinTier, MinTier, MinTier, MinTier }; // тир, по которому считается ремонт (не падает в 0)

    private static string KindName(Kind k)
    {
        switch (k)
        {
            case Kind.Axe: return "Топор";
            case Kind.Knife: return "Нож";
            case Kind.Hammer: return "Молот";
            default: return "Кирка";
        }
    }

    /// <summary>Основной ресурс инструмента: сырьё для ремонта/улучшения (TierResources.Raw).</summary>
    public static string PrimaryResource(Kind k)
    {
        switch (k)
        {
            case Kind.Axe: return "wood";
            case Kind.Knife: return "cloth";
            case Kind.Hammer: return "stone";
            default: return "ore";
        }
    }

    /// <summary>Текущий тир инструмента: 1–4, 0 — сломан (работает как базовые руки).</summary>
    public static int Tier(Kind k) => _tier[(int)k];

    /// <summary>Целость инструмента: 1 — новый, 0 — сломан.</summary>
    public static float Durability(Kind k) => _wear[(int)k];

    /// <summary>Задать тир (клампится в 0..MaxTier); износ при повышении тира сбрасывается до 1.</summary>
    public static void SetTier(Kind k, int tier)
    {
        int idx = (int)k;
        tier = Mathf.Clamp(tier, 0, MaxTier);
        if (tier > 0) _repairTier[idx] = tier;
        if (tier > _tier[idx]) _wear[idx] = 1f; // новый/улучшенный инструмент — целый
        _tier[idx] = tier;
        if (tier == 0) _wear[idx] = 0f;
    }

    /// <summary>Множитель добычи/сбора: T1 = 1.00 .. T4 = 1.45, сломан = 1.00 (базовые руки).</summary>
    public static float GatherMul(Kind k)
    {
        int t = _tier[(int)k];
        if (t <= 0) return 1f;
        return 1f + 0.15f * (t - 1);
    }

    /// <summary>Множитель крафта (молот): T1 = 1.00 .. T4 = 1.30, сломан = 1.00.</summary>
    public static float CraftMul(Kind k)
    {
        int t = _tier[(int)k];
        if (t <= 0) return 1f;
        return 1f + 0.10f * (t - 1);
    }

    /// <summary>Шанс бонусного ресурса: 0.02 × тир (T4 = 0.08), сломан = 0.</summary>
    public static float BonusChance(Kind k) => 0.02f * _tier[(int)k];

    /// <summary>Бросок бонусного ресурса (для потребителей: Quarry/Forage/Firewood).</summary>
    public static bool RollBonus(Kind k) => BonusChance(k) > 0f && Random.value < BonusChance(k);

    /// <summary>Износ от использования: 0.03 за действие ≈ 33 действия до поломки. При 0 инструмент ломается (тир 0).</summary>
    public static void Use(Kind k, float wearPerUse = 0.03f)
    {
        int idx = (int)k;
        if (_tier[idx] <= 0) return; // сломан — не изнашивается
        _wear[idx] = Mathf.Max(0f, _wear[idx] - Mathf.Max(0f, wearPerUse));
        if (_wear[idx] <= 0f)
        {
            _tier[idx] = 0;
            ControlsHint.Notice($"{KindName(k)} сломался — ремонт у наковальни ({RepairCost(k)} × {TierResourceName(PrimaryResource(k), _repairTier[idx])})");
            Debug.Log($"[Tools] {KindName(k)} сломан");
        }
    }

    /// <summary>Стоимость ремонта: 1 + тир основного сырья (T1 = 2, T4 = 5); для сломанного — по запомненному тир.</summary>
    public static int RepairCost(Kind k)
    {
        int idx = (int)k;
        int t = _tier[idx] > 0 ? _tier[idx] : _repairTier[idx];
        t = Mathf.Max(MinTier, t);
        return 1 + t;
    }

    /// <summary>Название сырья для лога/подсказки: «руда T2».</summary>
    public static string TierResourceName(string kind, int tier) => TierResources.Raw(kind, tier);

    /// <summary>Ремонт: восстановить тир (сломанный — до последнего рабочего), списать RepairCost×сырья, целость 1. false — не хватает сырья.</summary>
    public static bool Repair(Kind k, bool silent = false)
    {
        int idx = (int)k;
        if (_tier[idx] <= 0) _tier[idx] = Mathf.Max(MinTier, _repairTier[idx]); // сломанное восстанавливается до последнего рабочего тира
        string res = TierResources.Raw(PrimaryResource(k), _tier[idx]);
        int cost = RepairCost(k);
        if (Inventory.Get(res) < cost)
        {
            if (!silent) ControlsHint.Notice($"Для ремонта {KindName(k).ToLowerInvariant()} нужно {cost} × {res}");
            return false;
        }
        Inventory.Remove(res, cost);
        _wear[idx] = 1f;
        if (!silent) ControlsHint.Notice($"{KindName(k)} отремонтирован (−{cost} × {res})");
        Debug.Log($"[Tools] {KindName(k)} починен, тир {_tier[idx]}");
        return true;
    }

    /// <summary>Улучшение: 2× сырья текущего тира → тир+1 (макс T4). false — не хватает сырья или макс.</summary>
    public static bool Upgrade(Kind k, bool silent = false)
    {
        int idx = (int)k;
        int t = Mathf.Max(MinTier, _tier[idx]);
        if (t >= MaxTier)
        {
            if (!silent) ControlsHint.Notice($"{KindName(k)} уже T{MaxTier}");
            return false;
        }
        string res = TierResources.Raw(PrimaryResource(k), t);
        int cost = 2;
        if (Inventory.Get(res) < cost)
        {
            if (!silent) ControlsHint.Notice($"Для улучшения {KindName(k).ToLowerInvariant()} нужно 2 × {res}");
            return false;
        }
        Inventory.Remove(res, cost);
        _tier[idx] = t + 1;
        _wear[idx] = 1f;
        if (!silent) ControlsHint.Notice($"{KindName(k)} улучшен до T{_tier[idx]} (−2 × {res})");
        Debug.Log($"[Tools] {KindName(k)} улучшен до T{_tier[idx]}");
        return true;
    }

    /// <summary>Новая игра: все инструменты T1, целые.</summary>
    public static void ResetForNewGame()
    {
        for (int i = 0; i < 4; i++)
        {
            _tier[i] = MinTier;
            _wear[i] = 1f;
            _repairTier[i] = MinTier;
        }
    }
}