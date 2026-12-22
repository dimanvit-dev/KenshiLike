using UnityEngine;

/// <summary>
/// T-063: Контрабанда и блокады (Starsector). Города и фракции могут перекрывать торговлю;
/// контрабандный товар даёт высокий доход с риском ареста. Упрощённо:
/// — каждые 2–4 минуты герой «доставает» +1 «контрабанда» (тёмная сделка);
/// — риск ареста при доставке: если репутация Нейтралов &lt; 0 — 25%: конфискация, штраф 15 золота, −1 репутации;
/// — каждые 2–5 минут случайный город блокадирован 90 с: продажа контрабанды в нём ×2 (30 → 60 за штуку);
/// — продажа: у города (≤ 20 м от центра) 1 шт/3 с по 30 золота (в блокаду 60).
/// </summary>
public static class Contraband
{
    public const string ItemName = "контрабанда";

    private static float _nextAcquireTime = -1f;
    private static float _nextBlockadeTime = -1f;
    private static float _blockadeUntil;
    private static string _blockadedCity = "";
    private static float _lastSellTime;

    private static int _smuggled;
    private static int _arrests;
    private static int _sold;

    /// <summary>Сколько контрабанды доставлено.</summary>
    public static int Smuggled => _smuggled;
    /// <summary>Сколько арестов на доставке.</summary>
    public static int Arrests => _arrests;
    /// <summary>Сколько контрабанды продано.</summary>
    public static int Sold => _sold;
    /// <summary>Идёт блокада?</summary>
    public static bool BlockadeActive => Time.time < _blockadeUntil;
    /// <summary>Название блокадированного города.</summary>
    public static string BlockadedCity => _blockadedCity;

    /// <summary>Вызывается каждый кадр из ContrabandDriver.</summary>
    public static void Tick()
    {
        // Доставка контрабанды: каждые 2–4 минуты
        if (_nextAcquireTime < 0f) _nextAcquireTime = Time.time + Random.Range(120f, 240f);
        if (Time.time >= _nextAcquireTime)
        {
            _nextAcquireTime = Time.time + Random.Range(120f, 240f);
            Acquire();
        }

        // Блокада города: каждые 2–5 минут
        if (_nextBlockadeTime < 0f) _nextBlockadeTime = Time.time + Random.Range(120f, 300f);
        if (Time.time >= _nextBlockadeTime)
        {
            _nextBlockadeTime = Time.time + Random.Range(120f, 300f);
            StartBlockade();
        }

        // Продажа у города: 1 шт/3 с
        var player = GameObject.Find("Player");
        if (player == null) return;
        if (Inventory.Get(ItemName) <= 0) return;
        if (Time.time - _lastSellTime < 3f) return;

        SellNearCity(player.transform.position);
    }

    private static void Acquire()
    {
        // Риск ареста: репутация Нейтралов < 0 → 25%
        if (Reputation.Get(Faction.Neutral) < 0 && Random.value < 0.25f)
        {
            _arrests++;
            Inventory.Remove("золото", 15);
            Reputation.Add(Faction.Neutral, -1);
            ControlsHint.Notice("🚔 Партия контрабанды перехвачена: штраф 15 золота, Нейтралы −1");
            WorldEventFeed.Report("Арест контрабанды", 1);
            Debug.Log($"[Contraband] арест #{_arrests}");
            return;
        }

        Inventory.Add(ItemName, 1);
        _smuggled++;
        ControlsHint.Notice("📦 Контрабанда доставлена (+1)");
        Debug.Log($"[Contraband] доставлено #{_smuggled}");
    }

    private static void StartBlockade()
    {
        var cities = Cities.All;
        if (cities.Count == 0) return;

        var city = cities[Random.Range(0, cities.Count)];
        _blockadeUntil = Time.time + 90f;
        _blockadedCity = city.Name;
        ControlsHint.Notice($"🚫 Блокада: {city.Name} — контрабанда ×2 (90 с)");
        WorldEventFeed.Report($"Блокада: {city.Name}", 1);
        Debug.Log($"[Contraband] блокада: {city.Name}");
    }

    /// <summary>Продать 1 шт у ближайшего города (≤ 20 м). Возвращает цену (0 — не у города).</summary>
    public static int SellNearCity(Vector3 pos)
    {
        var cities = Cities.All;
        foreach (var city in cities)
        {
            if (Vector3.Distance(pos, city.Center) > 20f) continue;

            int price = 30;
            if (BlockadeActive && city.Name == _blockadedCity) price = 60; // T-063: блокада ×2

            Inventory.Remove(ItemName, 1);
            Inventory.Add("золото", price);
            _sold++;
            _lastSellTime = Time.time;
            ControlsHint.Notice($"💰 Контрабанда продана в городе {city.Name}: +{price} золота");
            Debug.Log($"[Contraband] продано #{_sold} за {price}");
            return price;
        }
        return 0;
    }

    /// <summary>T-063: форсировать доставку (для теста -contrabandtest).</summary>
    public static void ForceAcquire() => Acquire();

    /// <summary>T-063: форсировать блокаду первого города (для теста).</summary>
    public static void ForceBlockade()
    {
        var cities = Cities.All;
        if (cities.Count == 0) return;
        _blockadeUntil = Time.time + 90f;
        _blockadedCity = cities[0].Name;
        Debug.Log($"[Contraband] блокада форсирована: {_blockadedCity}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _nextAcquireTime = -1f;
        _nextBlockadeTime = -1f;
        _blockadeUntil = 0f;
        _blockadedCity = "";
        _lastSellTime = 0f;
        _smuggled = 0;
        _arrests = 0;
        _sold = 0;
    }
}

/// <summary>Драйвер контрабанды.</summary>
public class ContrabandDriver : MonoBehaviour
{
    private void Update() => Contraband.Tick();
}