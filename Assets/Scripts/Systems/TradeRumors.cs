using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-344 (HB15): слухи о торговых маршрутах — торговец/караванщик сообщает, где товар дорог/дёшев,
/// ставит метку на карте на 60–120 с. API: SpreadRumor(fromCity, category, targetCity, duration),
/// GetRumors(category) → список слухов, активные слухи исчезают по времени.
/// Интегрируется в Trader (шанс слуха при открытии меню) и MapMarks (метка на карте).
/// </summary>
public static class TradeRumors
{
    public struct Rumor
    {
        public string fromCity;
        public string category;
        public string targetCity;
        public float expiresAt; // Time.time + duration
        public bool expensive;   // дорого в targetCity?
    }

    private static readonly List<Rumor> _rumors = new List<Rumor>();
    private static int _spreadCount;

    /// <summary>Сколько слухов распространено (для самопроверки).</summary>
    public static int SpreadCount => _spreadCount;

    /// <summary>Распространить слух: город сообщает, что в targetCity товар категории expensive/дёшево.</summary>
    public static void SpreadRumor(string fromCity, string category, string targetCity, float duration = 90f, bool expensive = true)
    {
        var rumor = new Rumor
        {
            fromCity = fromCity,
            category = category,
            targetCity = targetCity,
            expiresAt = Time.time + duration,
            expensive = expensive
        };
        _rumors.Add(rumor);
        _spreadCount++;

        // Метка на карте: PlaceMark в позиции игрока (упрощённо — метка у героя с подписью)
        MapMarks.PlaceMark($"Слух: {category} в {targetCity} ({(expensive ? "дорого" : "дёшево")})");
        ControlsHint.Notice($"Слух: в городе {targetCity} {category} {(expensive ? "дорого" : "дёшево")} (метка на карте, {duration:0} с)");
        Debug.Log($"[TradeRumors] слух: {fromCity} → {targetCity}: {category} {(expensive ? "дорого" : "дёшево")}, истекает через {duration:0} с");
    }

    /// <summary>Активные слухи для категории (не истекли).</summary>
    public static List<Rumor> GetRumors(string category = null)
    {
        var result = new List<Rumor>();
        foreach (var r in _rumors)
        {
            if (Time.time < r.expiresAt && (category == null || r.category == category))
                result.Add(r);
        }
        return result;
    }

    /// <summary>Очистить истекшие слухи (вызывается периодически).</summary>
    public static void CleanExpired()
    {
        _rumors.RemoveAll(r => Time.time >= r.expiresAt);
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _rumors.Clear();
        _spreadCount = 0;
        Debug.Log("[TradeRumors] сброшено при новой игре");
    }
}