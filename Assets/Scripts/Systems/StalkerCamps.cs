using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-040: Стоянки сталкеров-одиночек (S.T.A.L.K.E.R.). Небольшие нейтральные стоянки
/// с уникальными торговцами, слухами и мини-заказами на хабар. Упрощённо: 2–4 стоянки
/// (200–500 м от старта), каждая — торговец (Trader) + слух (StoryTeller).
/// </summary>
public static class StalkerCamps
{
    public class Camp
    {
        public Vector3 Position;
        public Trader Trader;
        public string Rumor;

        public Camp(Vector3 pos, Trader trader, string rumor)
        {
            Position = pos; Trader = trader; Rumor = rumor;
        }
    }

    private static readonly List<Camp> _camps = new List<Camp>();
    private static readonly string[] _rumors = new[]
    {
        "Говорят, на севере появился новый выброс.",
        "Бандиты напали на караван yesterday.",
        "Аномалии активизировались после выброса.",
        "Один сталкер видел странный свет в болоте.",
        "Проводники берут больше — спрос не rastet."
    };

    /// <summary>Все стоянки сессии (для тестов).</summary>
    public static IReadOnlyList<Camp> All => _camps;

    /// <summary>Сгенерировать стоянки при новой игре (2–4 штуки, 200–500 м от старта).</summary>
    public static void GenerateForNewGame()
    {
        _camps.Clear();

        int count = Random.Range(2, 5);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(200f, 500f);
            Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
            Vector3 pos = new Vector3(flat.x, y, flat.y);

            // Торговец-одиночка
            var traderGo = new GameObject("StalkerCampTrader");
            traderGo.transform.position = pos;
            var trader = traderGo.AddComponent<Trader>();
            trader.Init(Trader.TraderType.General, Faction.Neutral);

            string rumor = _rumors[Random.Range(0, _rumors.Length)];
            _camps.Add(new Camp(pos, trader, rumor));
        }

        Debug.Log($"[StalkerCamps] сгенерировано стоянок: {_camps.Count}");
    }

    /// <summary>T-040: форсировать стоянку у героя (для теста -stalkercamptest).</summary>
    public static Camp ForceSpawnCampAtHero()
    {
        var player = GameObject.Find("Player");
        if (player == null) return null;

        var wg = WorldGenerator.Instance;
        Vector3 pos = player.transform.position;
        float y = wg != null ? wg.GetHeight(pos.x, pos.z) : pos.y;
        Vector3 center = new Vector3(pos.x, y, pos.z);

        var traderGo = new GameObject("StalkerCampTraderTest");
        traderGo.transform.position = center;
        var trader = traderGo.AddComponent<Trader>();
        trader.Init(Trader.TraderType.General, Faction.Neutral);

        var camp = new Camp(center, trader, "Тестовый слух");
        _camps.Add(camp);
        Debug.Log("[StalkerCamps] тестовая стоянка у героя");
        return camp;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        foreach (var camp in _camps)
        {
            if (camp.Trader != null)
                Object.Destroy(camp.Trader.gameObject);
        }
        _camps.Clear();
    }
}

/// <summary>Драйвер стоянок сталкеров.</summary>
public class StalkerCampsDriver : MonoBehaviour
{
    private void Start() => StalkerCamps.GenerateForNewGame();
}