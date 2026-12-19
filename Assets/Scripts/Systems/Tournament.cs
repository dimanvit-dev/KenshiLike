using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-003: Турниры на арене — город раз в несколько дней проводит турнир:
/// платный вход, бои один на один, ставки, награда и слава.
/// </summary>
public static class Tournament
{
    /// <summary>T-003: состояние турнира одного города.</summary>
    public class TournamentState
    {
        public Vector3 cityCenter;
        public string cityName;
        public int lastTournamentDay;  // день последнего турнира (-1 — ещё не было)
        public int intervalDays;       // интервал в днях (3)
        public int entryFee;           // платный вход (30 золота)
        public int prizeGold;          // награда победителю (100-200)
        public int reputationReward;   // награда репутацией (+3)
    }

    private static readonly List<TournamentState> _tournaments = new List<TournamentState>();
    private static bool _initialized;
    private static TournamentMonitor _monitor;

    /// <summary>
    /// T-003: инициализировать турниры для всех городов.
    /// </summary>
    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        foreach (var city in Cities.All)
        {
            _tournaments.Add(new TournamentState
            {
                cityCenter = city.Center,
                cityName = city.Name,
                lastTournamentDay = 1 - 3, // T-003: первый турнир доступен с 1-го дня
                intervalDays = 3,
                entryFee = 30,
                prizeGold = Random.Range(100, 201),
                reputationReward = 3
            });
        }

        // Создать монитор (проверка нажатия F в городе)
        var go = new GameObject("TournamentMonitor");
        _monitor = go.AddComponent<TournamentMonitor>();

        Debug.Log($"[Tournament] инициализировано турниров: {_tournaments.Count}");
    }

    /// <summary>
    /// T-003: проверить, идёт ли турнир в ближайшем городе (герой в 30 м от центра).
    /// </summary>
    public static TournamentState GetActiveTournament(Vector3 heroPos, float radius = 30f)
    {
        foreach (var t in _tournaments)
        {
            float dist = Vector3.Distance(heroPos, t.cityCenter);
            if (dist <= radius && IsTournamentDay(t))
                return t;
        }
        return null;
    }

    /// <summary>
    /// T-003: является ли сегодня днём турнира для этого города.
    /// </summary>
    private static bool IsTournamentDay(TournamentState t)
    {
        int currentDay = DayNightCycle.DayCount;
        return currentDay >= t.lastTournamentDay + t.intervalDays;
    }

    /// <summary>
    /// T-003: участие в турнире — платный вход, спавн противника, бой 1 на 1.
    /// Возвращает true, если турнир начался.
    /// </summary>
    public static bool JoinTournament(TournamentState t, Transform hero)
    {
        if (hero == null) return false;

        // Проверка: есть ли золото на вход
        if (Inventory.Get("золото") < t.entryFee)
        {
            ControlsHint.Notice($"Нужно {t.entryFee} золота для участия в турнире");
            return false;
        }

        // Списать вход
        Inventory.Remove("золото", t.entryFee);

        // Отметить день турнира
        t.lastTournamentDay = DayNightCycle.DayCount;

        // Спавн противника (бандит-гладиатор уровня 5-7)
        SpawnOpponent(t, hero);

        ControlsHint.Notice($"Турнир в городе {t.cityName}: вход {t.entryFee} зол., приз {t.prizeGold} зол. + {t.reputationReward} репутации");
        Debug.Log($"[Tournament] турнир в городе {t.cityName}: день {t.lastTournamentDay}, вход {t.entryFee}");
        return true;
    }

    /// <summary>
    /// T-003: спавн противника для турнира (бандит-гладиатор).
    /// </summary>
    private static void SpawnOpponent(TournamentState t, Transform hero)
    {
        // Спавн в 10 м от героя
        Vector3 spawnPos = hero.position + Vector3.right * 10f;
        spawnPos.y = 0f; // TODO: получить высоту земли

        var go = new GameObject("TournamentOpponent");
        go.transform.position = spawnPos;
        Bandit.ForceNextLevel(Random.Range(5, 8));
        Bandit.ForceNextFaction(Faction.Dustmen);
        var bandit = go.AddComponent<Bandit>();
        bandit.SetHostile(true);
        bandit.SetHome(t.cityCenter, 20f);
        bandit.TournamentTag = true; // T-003: метка для наград

        Debug.Log($"[Tournament] противник заспавнен: уровень {bandit.Level}, позиция ({spawnPos.x:0},{spawnPos.z:0})");
    }

    /// <summary>
    /// T-003: победил в турнире — награда золота и репутации.
    /// Вызывается при убийстве противника турнира. Ищет турнир по близости
    /// (независимо от «дня турнира» — после участия день уже сброшен).
    /// </summary>
    public static void OnTournamentVictory(Vector3 pos)
    {
        // Найти ближайший турнир по расстоянию (без проверки дня)
        TournamentState nearest = null;
        float bestDist = 60f;
        foreach (var t in _tournaments)
        {
            float dist = Vector3.Distance(pos, t.cityCenter);
            if (dist < bestDist) { bestDist = dist; nearest = t; }
        }
        var t2 = nearest;
        if (t2 == null)
        {
            Debug.Log("[Tournament] победа без турнира рядом — награда не начислена");
            return;
        }

        Inventory.Add("золото", t2.prizeGold);
        Reputation.Add(Faction.Neutral, t2.reputationReward);

        ControlsHint.Notice($"Победа в турнире! +{t2.prizeGold} золота, +{t2.reputationReward} репутации Нейтралов");
        Debug.Log($"[Tournament] победа в турнире {t2.cityName}: +{t2.prizeGold} зол., +{t2.reputationReward} реп.");
    }

    /// <summary>
    /// T-003: получить список активных турниров (для отладки/тестов).
    /// </summary>
    public static int ActiveTournamentCount => _tournaments.Count;

    /// <summary>
    /// T-003: получить активный турнир для героя (для тестов).
    /// </summary>
    public static TournamentState GetTournamentAt(Vector3 pos, float radius = 30f)
    {
        return GetActiveTournament(pos, radius);
    }
}

/// <summary>
/// T-003: монитор турниров — показывает подсказку «F — участвовать» в городе с турниром.
/// </summary>
public class TournamentMonitor : MonoBehaviour
{
    private Transform _player;
    private float _hintTimer;

    private void Update()
    {
        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
            else return;
        }

        // Проверка: есть ли активный турнир рядом
        var tournament = Tournament.GetActiveTournament(_player.position);
        if (tournament == null) return;

        // Показать подсказку раз в 5 секунд
        _hintTimer -= Time.deltaTime;
        if (_hintTimer <= 0f)
        {
            _hintTimer = 5f;
            ControlsHint.Notice($"В городе {tournament.cityName} проходит турнир! F — участвовать ({tournament.entryFee} зол.)");
        }

        // Нажатие F — участие; защита от конфликта с торговцем (F у прилавка = меню торга):
        // если торговец в 5 м — участие не засчитывается
        if (Input.GetKeyDown(KeyCode.F))
        {
            float traderDist = Trader.NearestTraderDist(_player.position);
            if (traderDist < 5f)
                ControlsHint.Notice("Отойдите от торговца, чтобы участвовать в турнире");
            else
                Tournament.JoinTournament(tournament, _player);
        }
    }
}