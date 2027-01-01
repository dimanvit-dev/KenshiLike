using UnityEngine;

/// <summary>
/// T-349 (HB16): пошлины и налоги торговли — пошлина зависит от специализации города,
/// репутации и объёма сделки. API: DutyMultiplier(cityName, faction, basePrice) → множитель (0.9..1.3),
/// DutyAmount(cityName, faction, amount) → абсолютная пошлина в золоте.
/// Интегрируется в Trader.BasePrice/PriceOf (T-349).
/// </summary>
public static class TradeDuty
{
    /// <summary>
    /// Множитель пошлины: безопасная зона (T1–T2) — 0.9 (скидка), серая (T3) — 1.0, красная (T4–T5) — 1.1–1.3 (налог на Dangerous goods).
    /// Репутация фракции снижает пошлину: высокая репутация (+50) → -10%, низкая (-50) → +10%.
    /// </summary>
    public static float DutyMultiplier(string cityName, Faction faction, int basePrice)
    {
        // Базовый множитель от тира зоны (безопасная — меньше пошлина)
        // Упрощённо: используем координаты города как прокси для тира (если город есть в Cities.All)
        float zoneMul = 1.0f;
        foreach (var city in Cities.All)
        {
            if (city.Name == cityName)
            {
                int tier = ZoneDanger.TierAt(city.Center.x, city.Center.z);
                if (tier <= 2) zoneMul = 0.9f;
                else if (tier == 3) zoneMul = 1.0f;
                else zoneMul = 1.1f + 0.1f * (tier - 4); // T4 = 1.1, T5 = 1.2
                break;
            }
        }

        // Репутация фракции снижает/повышает пошлину
        int reputation = Reputation.Get(faction);
        float repMul = 1f - reputation * 0.002f; // +50 репутации → -10%, -50 → +10%
        repMul = Mathf.Clamp(repMul, 0.85f, 1.15f);

        return zoneMul * repMul;
    }

    /// <summary>Абсолютная пошлина в золоте: amount × (DutyMultiplier - 1), если > 0.</summary>
    public static int DutyAmount(string cityName, Faction faction, int amount)
    {
        float mul = DutyMultiplier(cityName, faction, amount);
        float duty = amount * (mul - 1f);
        return duty > 0 ? Mathf.RoundToInt(duty) : 0;
    }

    /// <summary>Сброс при новой игре (если есть состояние — нет, всё вычисляется на лету).</summary>
    public static void ResetForNewGame()
    {
        // TradeDuty — статические вычисления, нет состояния для сброса
    }
}