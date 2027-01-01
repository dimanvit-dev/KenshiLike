using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-341 (HB14): специализация городов — каждому городу 2–3 отрасли (еда, оружие, броня, руда, ткань, скот),
/// множители цен покупки/продажи и спроса. Детерминировано от названия/координат (хэш строки + позиция).
/// API: Industries(cityName, Vector3 pos) → список отраслей; BuyMul/SellMul(city, category) → множитель цены;
/// Demand(city, category) → спрос (0.5..1.5). Интегрируется в Trader/Cities (цены покупки/продажи).
/// </summary>
public static class CityEconomy
{
    public static readonly string[] Categories = { "еда", "оружие", "броня", "руда", "ткань", "скот" };

    private static readonly Dictionary<string, List<string>> _cityIndustries = new Dictionary<string, List<string>>();

    /// <summary>Отрасли города: 2–3 категории, детерминировано от названия и позиции (хэш + координаты).</summary>
    public static List<string> Industries(string cityName, Vector3 pos)
    {
        string key = cityName + "|" + pos.x.ToString("F0") + "|" + pos.z.ToString("F0");
        List<string> industries;
        if (_cityIndustries.TryGetValue(key, out industries)) return industries;

        // Детерминированный хэш: название + координаты → сид
        int seed = cityName.GetHashCode() ^ (Mathf.FloorToInt(pos.x) * 73856093) ^ (Mathf.FloorToInt(pos.z) * 19349663);
        var rng = new System.Random(seed);

        // 2–3 отрасли без повторов
        int count = 2 + (rng.Next(2)); // 2 или 3
        var available = new List<string>(Categories);
        industries = new List<string>();
        for (int i = 0; i < count && available.Count > 0; i++)
        {
            int idx = rng.Next(available.Count);
            industries.Add(available[idx]);
            available.RemoveAt(idx);
        }
        _cityIndustries[key] = industries;
        Debug.Log($"[CityEconomy] {cityName}: отрасли = {string.Join(", ", industries)}");
        return industries;
    }

    /// <summary>Множитель цены покупки в городе для категории: специализация → дешевле (0.7), нет → дороже (1.2).</summary>
    public static float BuyMul(string cityName, Vector3 pos, string category)
    {
        var industries = Industries(cityName, pos);
        return industries.Contains(category) ? 0.7f : 1.2f;
    }

    /// <summary>Множитель цены продажи в городе для категории: специализация → дороже (1.3), нет → дешевле (0.8).</summary>
    public static float SellMul(string cityName, Vector3 pos, string category)
    {
        var industries = Industries(cityName, pos);
        return industries.Contains(category) ? 1.3f : 0.8f;
    }

    /// <summary>Спрос города на категорию: специализация → высокий (1.5), нет → низкий (0.5).</summary>
    public static float Demand(string cityName, Vector3 pos, string category)
    {
        var industries = Industries(cityName, pos);
        return industries.Contains(category) ? 1.5f : 0.5f;
    }

    /// <summary>Сброс при новой игре (кэш отраслей).</summary>
    public static void ResetForNewGame()
    {
        _cityIndustries.Clear();
        Debug.Log("[CityEconomy] сброшено при новой игре");
    }
}