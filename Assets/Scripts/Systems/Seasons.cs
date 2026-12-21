using UnityEngine;

/// <summary>
/// T-060: Сезоны и время суток (Outward). 1 сезон = 3 игровых суток (DayNightCycle.DayCount):
/// Весна → Лето → Осень → Зима. Effects:
/// — Зима: температура −1/с (Temperature.Tick), ночная опасность ×1.5 (NightMutants),
///   кусты травы растут вдвое реже (Forage);
/// — Лето: +0.5 тепла/с, ночная опасность ×0.8;
/// — Весна: кусты травы на 20% чаще.
/// </summary>
public static class Seasons
{
    public enum Season { Spring, Summer, Autumn, Winter }

    private const int DaysPerSeason = 3;

    /// <summary>Текущий сезон (по игровым суткам).</summary>
    public static Season Current
    {
        get
        {
            int idx = ((DayNightCycle.DayCount - 1) / DaysPerSeason) % 4;
            return (Season)idx;
        }
    }

    /// <summary>Бонус температуры в секунду: Зима −1, Лето +0.5.</summary>
    public static float TempBonus => Current == Season.Winter ? -1f : (Current == Season.Summer ? 0.5f : 0f);

    /// <summary>Множитель ночной опасности: Зима ×1.5, Лето ×0.8.</summary>
    public static float NightDangerMul => Current == Season.Winter ? 1.5f : (Current == Season.Summer ? 0.8f : 1f);

    /// <summary>Множитель интервала кустов травы: Зима ×2 (ничего не растёт), Весна ×0.8.</summary>
    public static float ForageMul => Current == Season.Winter ? 2f : (Current == Season.Spring ? 0.8f : 1f);

    /// <summary>Русское название сезона.</summary>
    public static string RussianName
    {
        get
        {
            switch (Current)
            {
                case Season.Summer: return "Лето";
                case Season.Autumn: return "Осень";
                case Season.Winter: return "Зима";
                default: return "Весна";
            }
        }
    }
}