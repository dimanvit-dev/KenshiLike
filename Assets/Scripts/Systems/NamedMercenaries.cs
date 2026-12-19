using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-015: Именные наёмники с чертами характера (Battle Brothers / Kenshi).
/// В городах иногда появляются уникальные наёмники — с прозванием, чертой (храбрец/жадина/снайпер)
/// и своей ценой найма. Игрок нанимает их по клавише G (как обычных наёмников), но цена индивидуальна.
///
/// Черты:
///  - Храбрец (Brave): HP×1.2, не убегает и не паникует — сражается до смерти. Цена средняя.
///  - Жадина (Greedy): найм дороже, но с шансом 40% добыть доп. золото при убийстве врага. Цена высокая.
///  - Снайпер (Sniper): ×1.3 урона (меткий выстрел). Цена высокая (ценный боец).
///
/// Цена зависит от черты и уровня наёмника. Наёмники — нейтральные Bandit (Faction.Neutral),
/// не враждебны игроку, доступны для найма по G при наличии золота и менее 2 спутников.
/// </summary>
public static class NamedMercenaries
{
    // Пул прозвищ (имя + прозвание) для именных наёмников
    private static readonly string[] Names =
    {
        "Гаррн Пологий", "Мора Тихая", "Бранд Железный", "Сельма Быстрая", "Корн дичок",
        "Ульрика Старая", "Финн Косой", "Хельга Ржавая", "Торвальн Тихий", "Дагна Чёрная",
        "Эйнар Кривой", "Ингрид Лысая", "Хрок Один", "Бьорн Молодой", "Вилья Пятая",
        "Свен Дальний", "Кара Усталая", "Рейн Хромой", "Юта Тихая", "Лорн Босой"
    };

    private static readonly Bandit.NamedTrait[] Traits =
    {
        Bandit.NamedTrait.Brave, Bandit.NamedTrait.Greedy, Bandit.NamedTrait.Sniper
    };

    private static readonly List<Bandit> _spawned = new List<Bandit>();
    private static float _nextSpawnT;
    private const float SpawnInterval = 45f; // раз в 45 с у города появляется именной наёмник
    private const int MaxAlive = 3;           // одновременно не более 3 именных наёмников в мире
    private static NamedMercenariesMonitor _monitor;

    /// <summary>Заспавненные именные наёмники (для теста/DIAG).</summary>
    public static IReadOnlyList<Bandit> Alive => _spawned;

    /// <summary>Регистрация монитора периодического спавна (вызывается из GameBootstrap при новой игре).</summary>
    public static void Ensure()
    {
        if (_monitor != null) return;
        var go = new GameObject("NamedMercenariesMonitor");
        _monitor = go.AddComponent<NamedMercenariesMonitor>();
    }

    /// <summary>
    /// Цена найма именного наёмника: база по черте + уровень.
    /// Храбрец: 60 + ур×6; Жадина: 90 + ур×8; Снайпер: 100 + ур×9.
    /// </summary>
    public static int PriceOf(Bandit.NamedTrait trait, int level)
    {
        switch (trait)
        {
            case Bandit.NamedTrait.Brave: return 60 + level * 6;
            case Bandit.NamedTrait.Greedy: return 90 + level * 8;
            case Bandit.NamedTrait.Sniper: return 100 + level * 9;
            default: return 50;
        }
    }

    /// <summary>
    /// Периодический спавн именных наёмников у городов — вызывается из GameBootstrap/тиков.
    /// У каждого города с вероятностью появляется именной наёмник (не чаще MaxAlive всего).
    /// </summary>
    public static void Tick()
    {
        if (Time.time < _nextSpawnT) return;
        _nextSpawnT = Time.time + SpawnInterval;

        // не плодить сверх лимита
        Prune();
        if (_spawned.Count >= MaxAlive) return;

        var cities = Cities.All;
        if (cities.Count == 0) return;

        // выбрать случайный город
        var city = cities[Random.Range(0, cities.Count)];

        // позиция вокруг города (в 8-20 м от центра)
        float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float dist = Random.Range(8f, 20f);
        Vector3 pos = city.Center + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * dist;

        SpawnNamedAt(pos);
    }

    /// <summary>Заспавнить именного наёмника в точке (детерминированно для теста).</summary>
    public static Bandit SpawnNamedAt(Vector3 pos)
    {
        var trait = Traits[Random.Range(0, Traits.Length)];
        string name = Names[Random.Range(0, Names.Length)];
        int level = Random.Range(3, 8); // именные наёмники посильнее обычных
        int price = PriceOf(trait, level);

        // форснем уровень и черту следующего бандита (Awake прочитает)
        Bandit.ForceNextLevel(level);
        Bandit.ForceNextNamedTrait(trait);

        var go = new GameObject("NamedMercenary");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one;
        var bandit = go.AddComponent<Bandit>();
        bandit.SetFaction(Faction.Neutral);   // нейтральный — не враждебен игроку
        bandit.SetHostile(false);
        bandit.SetNamedMeta(name, price);      // прозвание и цена найма

        _spawned.Add(bandit);
        Debug.Log($"[T-015] именной наёмник появился: {name} ({Bandit.TraitRus(trait)}), ур.{level}, цена {price}, в городе у ({city0(pos)})");
        return bandit;
    }

    private static string city0(Vector3 pos) => $"{pos.x:0},{pos.z:0}";

    /// <summary>Убрать мертвых/загруженных из списка.</summary>
    private static void Prune()
    {
        for (int i = _spawned.Count - 1; i >= 0; i--)
        {
            var b = _spawned[i];
            if (b == null || b.IsDead || b.IsCompanion) _spawned.RemoveAt(i);
        }
    }

    /// <summary>Новая игра: очистить список.</summary>
    public static void Reset()
    {
        _spawned.Clear();
        _nextSpawnT = Time.time + SpawnInterval; // первая поява через интервал
    }

    /// <summary>Количество живых именных наёмников в мире (не спутников).</summary>
    public static int AliveCount
    {
        get
        {
            Prune();
            int n = 0;
            foreach (var b in _spawned) if (b != null && !b.IsDead && !b.IsCompanion) n++;
            return n;
        }
    }
}

/// <summary>
/// T-015: монитор периодического спавна именных наёмников у городов.
/// </summary>
public class NamedMercenariesMonitor : MonoBehaviour
{
    private void Update()
    {
        NamedMercenaries.Tick();
    }
}
