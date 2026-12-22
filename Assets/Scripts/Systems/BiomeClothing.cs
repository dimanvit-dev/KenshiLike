using UnityEngine;

/// <summary>
/// T-092: Погода и одежда по биомам (Red Dead Redemption 2). Дождь, снег и зной меняют
/// комфорт и заметность; подходящая одежда снижает штрафы. Упрощённо:
/// — комфорт = базовая защита героя (Stats.Armor) против погоды (T-051 Weather);
/// — штраф: зной/дождь/холод → комфорт = 1 − (защита × 0.1), мин 0.5;
/// — заметность: подходящая одежда (защита ≥ 0.3) → ×0.9 (stealth-штраф меньше);
/// — счётчики комфортной одежды — для статистики.
/// </summary>
public static class BiomeClothing
{
    private static int _comfortTicks; // сколько тиков комфортной одежды

    /// <summary>Сколько раз герой был в комфортной одежде (для статистики).</summary>
    public static int ComfortTicks => _comfortTicks;

    /// <summary>Комфорт от одежды против погоды: 0.5–1.0 (1 — идеально).</summary>
    public static float Comfort()
    {
        // Зной/дождь/холод: комфорт = 1 − защита × 0.1, мин 0.5
        float armor = Equipment.Armor != null ? Equipment.Armor.Reduction : 0f;
        float comfort = Mathf.Clamp(1f - armor * 0.1f, 0.5f, 1f);
        return comfort;
    }

    /// <summary>Множитель заметности от одежды: ×0.9 если защита ≥ 0.3, иначе ×1.</summary>
    public static float StealthMultiplier()
    {
        float armor = Equipment.Armor != null ? Equipment.Armor.Reduction : 0f;
        return armor >= 0.3f ? 0.9f : 1f;
    }

    /// <summary>T-092: тик комфорта (вызывается из WeatherDriver или отдельного драйвера).</summary>
    public static void Tick()
    {
        float comfort = Comfort();
        if (comfort >= 0.8f) _comfortTicks++;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _comfortTicks = 0;
    }
}