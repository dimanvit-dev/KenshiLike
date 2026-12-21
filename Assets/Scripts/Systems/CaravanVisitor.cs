using UnityEngine;

/// <summary>
/// T-022: визиты караванов к стоянке героя (RimWorld). Раз в ~2.5 минуты (первый —
/// через минуту) к позиции героя прибывает небольшой караван-визитёр: лидер-торговец
/// с редким товаром (цена ×1.5, 1 шт) + 2 нейтральных охранника. Визит несёт новости
/// в ленту рассказчика (T-019) и уведомление; через 45 с караван уходит.
/// </summary>
public static class CaravanVisitor
{
    private const float FirstVisitDelay = 60f;   // первый визит через 60 с игры
    private const float VisitInterval = 150f;   // базовый интервал между визитами
    private const float StayDuration = 45f;     // сколько стоит визитёр у героя

    private static float _nextVisit = -1f;      // Time.time следующего визита (-1 — не запланирован)
    private static float _leaveTime;             // Time.time ухода текущего визита
    private static GameObject _visitorRoot;      // корень текущего визита (null — визита нет)

    /// <summary>Число состоявшихся визитов (для тестов и статистики).</summary>
    public static int VisitCount { get; private set; }
    /// <summary>Идёт ли сейчас визит.</summary>
    public static bool VisitorActive => _visitorRoot != null;

    /// <summary>Вызывается каждый кадр из CaravanVisitorDriver.</summary>
    public static void Tick()
    {
        if (_nextVisit < 0f) _nextVisit = Time.time + FirstVisitDelay;

        // Уход визитёра
        if (_visitorRoot != null && Time.time >= _leaveTime)
            Leave();

        // Новый визит (только если предыдущий ушёл)
        if (_visitorRoot == null && Time.time >= _nextVisit)
        {
            Spawn();
            _nextVisit = Time.time + VisitInterval + Random.Range(-20f, 30f);
        }
    }

    private static void Spawn()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 basePos = player.transform.position;
        var wg = WorldGenerator.Instance;

        var root = new GameObject("VisitorCaravan");
        _visitorRoot = root;

        // Лидер-торговец: 6 м впереди героя
        Vector3 leaderPos = basePos + player.transform.forward * 6f;
        if (wg != null) leaderPos.y = wg.GetHeight(leaderPos.x, leaderPos.z);
        var leaderGo = new GameObject("VisitorCaravanLeader");
        leaderGo.transform.SetParent(root.transform);
        leaderGo.transform.position = leaderPos;
        Bandit.ForceNextFaction(Faction.Neutral);
        var leader = leaderGo.AddComponent<Bandit>();
        leader.SetHostile(false);
        var trader = leaderGo.AddComponent<Trader>();
        trader.SetMobile();
        trader.Init(Trader.TraderType.General, Faction.Neutral);
        trader.AddVisitorRareItem(); // редкий товар визита (T-022)
        if (Random.value < 0.30f) trader.MakeArtisan(); // T-034: 30% — мастер-ремесленник

        // 2 нейтральных охранника с разбросом
        for (int i = 0; i < 2; i++)
        {
            Vector3 mPos = basePos + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f));
            if (wg != null) mPos.y = wg.GetHeight(mPos.x, mPos.z);
            var go = new GameObject("VisitorCaravanGuard");
            go.transform.SetParent(root.transform);
            go.transform.position = mPos;
            Bandit.ForceNextFaction(Faction.Neutral);
            var guard = go.AddComponent<Bandit>();
            guard.SetHostile(false);
        }

        VisitCount++;
        _leaveTime = Time.time + StayDuration;

        ControlsHint.Notice("🐪 Караван с редким товаром прибыл на стоянку");
        StoryTeller.ReportNews("Караван-визитёр у стоянки: редкий товар по завышенной цене, охрана нейтральна");
        Debug.Log($"[CaravanVisitor] визит #{VisitCount}: лидер @ {leaderPos}, уход через {StayDuration:0} с");
    }

    private static void Leave()
    {
        if (_visitorRoot == null) return;
        Object.Destroy(_visitorRoot);
        _visitorRoot = null;
        ControlsHint.Notice("Караван-визитёр ушёл с стоянки");
        Debug.Log("[CaravanVisitor] визитёр ушёл");
    }

    /// <summary>T-022: форсировать визит прямо сейчас (для теста -caravanvisittest).</summary>
    public static void ForceVisit()
    {
        if (_visitorRoot != null) return;
        Spawn();
        _nextVisit = Time.time + VisitInterval;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        if (_visitorRoot != null) { Object.Destroy(_visitorRoot); _visitorRoot = null; }
        _nextVisit = -1f;
        VisitCount = 0;
    }
}

/// <summary>T-022: драйвер визитов караванов — вызывает CaravanVisitor.Tick каждый кадр.</summary>
public class CaravanVisitorDriver : MonoBehaviour
{
    private void Update() => CaravanVisitor.Tick();
}