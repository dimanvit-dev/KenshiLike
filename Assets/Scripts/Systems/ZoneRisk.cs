using UnityEngine;

/// <summary>
/// T-351 (HB16): режимы зон — безопасная/серая/красная зона по тиру/биому/удалённости.
/// Правила потери лута и розыска. API: RiskModeAt(x,z) → безопасная/серая/красная, LoseLootFraction(mode, tier), WantedLevelAt(x,z).
/// Интегрируется в Knockout/LootRisk (T-352) и Stats (розыск).
/// </summary>
public static class ZoneRisk
{
    public enum RiskMode { Safe, Gray, Red }

    /// <summary>Режим зоны в точке: безопасная (T1–T2), серая (T3), красная (T4–T5).</summary>
    public static RiskMode RiskModeAt(float x, float z)
    {
        int tier = ZoneDanger.TierAt(x, z);
        if (tier <= 2) return RiskMode.Safe;
        if (tier == 3) return RiskMode.Gray;
        return RiskMode.Red; // T4–T5
    }

    /// <summary>Режим зоны в позиции Vector3.</summary>
    public static RiskMode RiskModeAt(Vector3 pos) => RiskModeAt(pos.x, pos.z);

    /// <summary>Доля теряемого золота/лута при нокауте/смерти: безопасная 0%, серая 25%, красная 50% (базово, модифицируется тиром).</summary>
    public static float LoseLootFraction(RiskMode mode, int tier)
    {
        float baseFraction;
        switch (mode)
        {
            case RiskMode.Safe: baseFraction = 0f; break;
            case RiskMode.Gray: baseFraction = 0.25f; break;
            default: baseFraction = 0.50f; break; // Red
        }
        // Тир повышает долю: T3 = ×1.0, T4 = ×1.2, T5 = ×1.5
        float tierMul = 1f + 0.1f * (Mathf.Clamp(tier, 3, 5) - 3);
        return Mathf.Clamp01(baseFraction * tierMul);
    }

    /// <summary>Уровень розыска в точке: чем опаснее зона и выше тир, тем выше розыск (0–100).</summary>
    public static int WantedLevelAt(float x, float z)
    {
        int tier = ZoneDanger.TierAt(x, z);
        // T1–T2: 0, T3: 20, T4: 50, T5: 80
        switch (tier)
        {
            case 1: case 2: return 0;
            case 3: return 20;
            case 4: return 50;
            default: return 80; // T5
        }
    }

    /// <summary>Название режима для UI/логов.</summary>
    public static string ModeName(RiskMode mode)
    {
        switch (mode)
        {
            case RiskMode.Safe: return "безопасная";
            case RiskMode.Gray: return "серая";
            default: return "красная";
        }
    }

    /// <summary>Сброс при новой игре (если есть состояние).</summary>
    public static void ResetForNewGame()
    {
        // ZoneRisk — статические вычисления, нет состояния для сброса
    }
}