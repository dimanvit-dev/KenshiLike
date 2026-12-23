using UnityEngine;

/// <summary>
/// T-165: Биржа цен и прогнозы (Starsector). Экран показывает цены и тренды по регионам,
/// дефицит и прогноз после налётов и бурь; помогает планировать торговые маршруты.
/// Упрощённо:
/// — PriceExchange.Record(item, price): запись цены (тренд + дефицит);
/// — PriceExchange.Forecast(): прогноз (растёт/падает);
/// — счётчики: Records, Forecasts.
/// </summary>
public static class PriceExchange
{
    private static int _records;
    private static int _forecasts;
    private static System.Collections.Generic.Dictionary<string, float> _prices = new System.Collections.Generic.Dictionary<string, float>();

    /// <summary>Записей сделано.</summary>
    public static int Records => _records;
    /// <summary>Прогнозов построено.</summary>
    public static int Forecasts => _forecasts;

    /// <summary>T-165: записать цену товара. Возвращает true, если записано.</summary>
    public static bool Record(string item, float price)
    {
        _records++;
        if (_prices.ContainsKey(item)) _prices[item] = price;
        else _prices[item] = price;
        Debug.Log($"[PriceExchange] цена: {item} = {price:0} (всего {_records})");
        return true;
    }

    /// <summary>T-165: прогноз по товару. Возвращает тренд (растёт/падает/стабильно).</summary>
    public static string Forecast(string item)
    {
        _forecasts++;
        if (!_prices.ContainsKey(item)) return "нет данных";

        float price = _prices[item];
        if (price > 50f) return "растёт";
        if (price < 20f) return "падает";
        return "стабильно";
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _records = 0;
        _forecasts = 0;
        _prices.Clear();
    }
}