using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-343 (HB15): разведка цен — запоминать последние цены посещённых городов по категориям,
/// сравнивать и выдавать лучший город/разницу. API: RecordPrice(cityName, pos, category, price),
/// BestCityFor(category) → (cityName, price, diff), KnownCities(category) → список городов с ценой.
/// Интегрируется в Trader (запись цен при покупке/продаже) и BigMapUI (отображение最佳 города).
/// </summary>
public static class PriceIntel
{
    private static readonly Dictionary<string, Dictionary<string, float>> _prices = new Dictionary<string, Dictionary<string, float>>();
    // ключ: "город|категория" → последняя цена

    /// <summary>Записать цену товара в городе (вызывается Trader при покупке/продаже).</summary>
    public static void RecordPrice(string cityName, Vector3 cityPos, string category, float price)
    {
        string key = cityName + "|" + category;
        if (!_prices.TryGetValue(cityName, out var catPrices))
        {
            catPrices = new Dictionary<string, float>();
            _prices[cityName] = catPrices;
        }
        catPrices[category] = price;
        Debug.Log($"[PriceIntel] {cityName}: {category} = {price:0} зол.");
    }

    /// <summary>Лучший город для категории: минимальная цена. Возвращает (город, цена, разница с текущим).</summary>
    public static (string city, float price, float diff) BestCityFor(string category, string currentCity = null)
    {
        string bestCity = null;
        float bestPrice = float.MaxValue;
        float currentPrice = 0f;

        foreach (var kv in _prices)
        {
            float price;
            if (kv.Value.TryGetValue(category, out price))
            {
                if (price < bestPrice)
                {
                    bestPrice = price;
                    bestCity = kv.Key;
                }
                if (kv.Key == currentCity) currentPrice = price;
            }
        }

        float diff = currentCity != null && currentPrice > 0 ? bestPrice - currentPrice : 0f;
        return (bestCity, bestPrice, diff);
    }

    /// <summary>Известные города для категории: список (город, цена), отсортированный по цене.</summary>
    public static List<(string city, float price)> KnownCities(string category)
    {
        var result = new List<(string, float)>();
        foreach (var kv in _prices)
        {
            float price;
            if (kv.Value.TryGetValue(category, out price))
                result.Add((kv.Key, price));
        }
        result.Sort((a, b) => a.Item2.CompareTo(b.Item2));
        return result;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _prices.Clear();
        Debug.Log("[PriceIntel] сброшено при новой игре");
    }

    // M40 (HB16, T-350): сохранение известных цен
    /// <summary>Снапшот известных цен для save.json.</summary>
    public static List<SaveEntry> Snapshot()
    {
        var result = new List<SaveEntry>();
        foreach (var cityKv in _prices)
            foreach (var catKv in cityKv.Value)
                result.Add(new SaveEntry { key = cityKv.Key + "|" + catKv.Key, value = Mathf.RoundToInt(catKv.Value) });
        return result;
    }

    /// <summary>Восстановить известные цены из save.json.</summary>
    public static void Restore(List<SaveEntry> entries)
    {
        _prices.Clear();
        if (entries == null) return;
        foreach (var e in entries)
        {
            int sep = e.key.IndexOf('|');
            if (sep <= 0) continue;
            string city = e.key.Substring(0, sep);
            string category = e.key.Substring(sep + 1);
            if (!_prices.TryGetValue(city, out var catPrices))
            {
                catPrices = new Dictionary<string, float>();
                _prices[city] = catPrices;
            }
            catPrices[category] = e.value;
        }
    }
}