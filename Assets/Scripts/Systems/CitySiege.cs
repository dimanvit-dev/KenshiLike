using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-076: Осада города фракцией (Gothic / Elex). Враждебная фракция собирает отряд и атакует город;
/// стража и герой держат оборону, исход меняет город. Упрощённо:
/// — раз в 10–20 минут случайная враждебная фракция (Бандиты/Дастмен/Шек/Хивер) осаждает город;
/// — осада длится 60 секунд: 5–10 врагов атакуют город (центр города), стража защищает;
/// — если герой в городе (≤30 м от центра) — помогает страже; исход: победа (+репутация города) или
///   поражение (−репутация, город теряет здоровье);
/// — исход влияет на репутацию фракции города.
/// </summary>
public static class CitySiege
{
    public class Siege
    {
        public Faction Attacker; // фракция-агрессор
        public Cities.CityInfo City; // город под атакой
        public float StartTime;
        public int Enemies; // число врагов
        public bool Resolved; // осада закончилась
        public bool Victory; // победа защитников

        public Siege(Faction attacker, Cities.CityInfo city, int enemies)
        {
            Attacker = attacker;
            City = city;
            StartTime = Time.time;
            Enemies = enemies;
        }
    }

    private static readonly List<Siege> _sieges = new List<Siege>();
    private static float _nextSiegeTime = -1f;
    private static int _victories;
    private static int _defeats;

    /// <summary>Сколько осад победой закончилось.</summary>
    public static int Victories => _victories;
    /// <summary>Сколько осад поражением закончилось.</summary>
    public static int Defeats => _defeats;
    /// <summary>Все осады сессии (для тестов).</summary>
    public static IReadOnlyList<Siege> All => _sieges;

    /// <summary>Вызывается каждый кадр из CitySiegeDriver.</summary>
    public static void Tick()
    {
        // Появление осады: раз в 10–20 минут
        if (_nextSiegeTime < 0f) _nextSiegeTime = Time.time + Random.Range(600f, 1200f);
        if (Time.time >= _nextSiegeTime && _sieges.Count < 2)
        {
            StartSiege();
            _nextSiegeTime = Time.time + Random.Range(600f, 1200f);
        }

        // Разрешение старых осад (> 60 с)
        for (int i = _sieges.Count - 1; i >= 0; i--)
        {
            if (Time.time - _sieges[i].StartTime > 60f)
            {
                ResolveSiege(_sieges[i]);
                _sieges.RemoveAt(i);
            }
        }
    }

    private static void StartSiege()
    {
        if (Cities.All.Count == 0) return;

        // Случайная враждебная фракция
        Faction[] factions = new[] { Faction.Dustmen, Faction.Shek, Faction.Hivers };
        Faction attacker = factions[Random.Range(0, factions.Length)];

        // Случайный город
        Cities.CityInfo city = Cities.All[Random.Range(0, Cities.All.Count)];

        int enemies = Random.Range(5, 11);
        var siege = new Siege(attacker, city, enemies);
        _sieges.Add(siege);

        ControlsHint.Notice($"⚔️ Осада города {city.Name}: фракция {attacker} атакует ({enemies} врагов)");
        WorldEventFeed.Report($"Осада: {city.Name}", 1, city.Center);
        Debug.Log($"[CitySiege] осада: {city.Name}, атакующий={attacker}, врагов={enemies}");

        // Спавн врагов рядом с городом (упрощённо: не спавним реально, только логика)
    }

    private static void ResolveSiege(Siege siege)
    {
        siege.Resolved = true;

        // Упрощённо: исход зависит от того, был ли герой в городе (≤30 м от центра)
        var player = GameObject.Find("Player");
        bool heroInCity = false;
        if (player != null)
        {
            float dist = Vector3.Distance(player.transform.position, siege.City.Center);
            heroInCity = dist <= 30f;
        }

        // Победа, если герой в городе ИЛИ случайный шанс 50%
        bool victory = heroInCity || Random.value < 0.5f;

        if (victory)
        {
            _victories++;
            Reputation.Add(siege.Attacker, -2); // атакующая фракция теряет репутацию
            ControlsHint.Notice($"🛡️ Осада города {siege.City.Name} отбита!");
            WorldEventFeed.Report("Осада отбита", 0, siege.City.Center);
            Debug.Log($"[CitySiege] осада отбита: {siege.City.Name}");
        }
        else
        {
            _defeats++;
            Reputation.Add(siege.Attacker, 2); // атакующая фракция получает репутацию
            ControlsHint.Notice($"💀 Город {siege.City.Name} пал под атакой {siege.Attacker}");
            WorldEventFeed.Report("Город пал", 1, siege.City.Center);
            Debug.Log($"[CitySiege] город пал: {siege.City.Name}");
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _sieges.Clear();
        _nextSiegeTime = -1f;
        _victories = 0;
        _defeats = 0;
    }
}

/// <summary>Драйвер осад города.</summary>
public class CitySiegeDriver : MonoBehaviour
{
    private void Update() => CitySiege.Tick();
}