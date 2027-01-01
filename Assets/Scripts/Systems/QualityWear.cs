using UnityEngine;

/// <summary>
/// T-329 (HB13): износ и ремонт с качеством — качество и зачарование предмета влияют
/// на скорость износа и стоимость ремонта/заточки. Публичные множители для Equipment/Crafting:
/// WearSpeedMul(waterQuality, enchant) — меньше = медленнее износ;
/// RepairCostMul(quality, enchant) — меньше = дешевле ремонт;
/// SharpenCostMul(quality, enchant) — меньше = дешевле заточка.
/// Интегрировано в Equipment.WearWeapon/WearArmor (через QualityWear) и Crafting (стоимость ремонта).
/// </summary>
public static class QualityWear
{
    /// <summary>Множитель скорости износа: качество T0..T3 и enchant 0..3 снижают износ (0.55..1.0).</summary>
    public static float WearSpeedMul(int quality, int enchant)
    {
        float q = Mathf.Clamp01(quality / 3f);       // 0..1
        float e = Mathf.Clamp01(enchant / 3f);       // 0..1
        return Mathf.Max(0.55f, 1f - 0.12f * q - 0.08f * e);
    }

    /// <summary>Множитель стоимости ремонта: качество и enchant снижают цену (0.6..1.0).</summary>
    public static float RepairCostMul(int quality, int enchant)
    {
        float q = Mathf.Clamp01(quality / 3f);
        float e = Mathf.Clamp01(enchant / 3f);
        return Mathf.Max(0.6f, 1f - 0.10f * q - 0.10f * e);
    }

    /// <summary>Множитель стоимости заточки: качество и enchant снижают цену (0.65..1.0).</summary>
    public static float SharpenCostMul(int quality, int enchant)
    {
        float q = Mathf.Clamp01(quality / 3f);
        float e = Mathf.Clamp01(enchant / 3f);
        return Mathf.Max(0.65f, 1f - 0.08f * q - 0.09f * e);
    }

    /// <summary>Счётчики применённых множителей (для самопроверки).</summary>
    public static int AppliedCount { get; private set; }

    /// <summary>Применить множитель износа к сытому значению (вызывается Equipment при износе).</summary>
    public static float ApplyWear(float rawWear, int quality, int enchant)
    {
        AppliedCount++;
        return rawWear * WearSpeedMul(quality, enchant);
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame() { AppliedCount = 0; }
}