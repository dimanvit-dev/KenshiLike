using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-033: Редкие малые биомы-аномалии (Dwarf Fortress). Маленькие уникальные области
/// (грибная роща, стеклянная пустошь, соляная арка) с редкими ресурсами. Аномалии —
/// круглые площадки 25 м радиуса с уникальным визуалом и ресурсом:
/// • Грибная роща: «дикий гриб» (еда, +20 сытости при поедании через B? — предмет-редкость)
/// • Стеклянная пустошь: «осколок стекла» (крафт-материал для будущей улучшенной брони)
/// • Соляная арка: «соляной кристалл» (редкий товар, продаётся торговцам дорого)
/// Подбор ресурса: войти в радиус 3 м от центра аномалии (один раз на аномалию).
/// </summary>
public static class BiomeAnomalies
{
    public enum AnomalyType { MushroomGrove, GlassWaste, SaltArch }

    public class Anomaly
    {
        public AnomalyType Type;
        public Vector3 Center;
        public float Radius = 25f;
        public string ResourceItem;   // «дикий гриб» / «осколок стекла» / «соляной кристалл»
        public string ResourceName;
        public bool Harvested;        // ресурс уже собран

        public Anomaly(AnomalyType type, Vector3 center, string resourceItem, string resourceName)
        {
            Type = type; Center = center; ResourceItem = resourceItem; ResourceName = resourceName;
        }
    }

    private static readonly List<Anomaly> _anomalies = new List<Anomaly>();

    /// <summary>Все аномалии сессии (для тестов и UI).</summary>
    public static IReadOnlyList<Anomaly> All => _anomalies;

    /// <summary>Сгенерировать аномалии при новой игре (3–5 штук, 300–800 м от старта).</summary>
    public static void GenerateForNewGame()
    {
        _anomalies.Clear();

        AnomalyType[] types = { AnomalyType.MushroomGrove, AnomalyType.GlassWaste, AnomalyType.SaltArch };
        int count = Random.Range(3, 6);
        for (int i = 0; i < count; i++)
        {
            var type = types[Random.Range(0, types.Length)];
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(300f, 800f);
            Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
            Vector3 center = new Vector3(flat.x, y, flat.y);

            string item, name;
            switch (type)
            {
                case AnomalyType.MushroomGrove: item = "дикий гриб"; name = "Грибная роща"; break;
                case AnomalyType.GlassWaste: item = "осколок стекла"; name = "Стеклянная пустошь"; break;
                default: item = "соляной кристалл"; name = "Соляная арка"; break;
            }

            _anomalies.Add(new Anomaly(type, center, item, name));
        }

        Debug.Log($"[BiomeAnomalies] сгенерировано аномалий: {_anomalies.Count}");
    }

    /// <summary>Вызывается каждый кадр из BiomeAnomaliesDriver: подбор ресурса при входе в 3 м.</summary>
    public static void Tick()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        foreach (var a in _anomalies)
        {
            if (a.Harvested) continue;

            float dist = Vector3.Distance(player.transform.position, a.Center);
            if (dist <= 3f)
            {
                a.Harvested = true;
                Inventory.Add(a.ResourceItem, 1);
                ControlsHint.Notice($"🍄 Редкость: {a.ResourceName} — +1 «{a.ResourceItem}»");
                WorldEventFeed.Report($"Ресурс аномалии собран: {a.ResourceName}", 0, a.Center);
                StoryTeller.ReportNews($"Герой нашёл редкость: {a.ResourceName}");
                Debug.Log($"[BiomeAnomalies] собран ресурс: {a.ResourceItem}");
            }
        }
    }

    /// <summary>T-033: форсировать аномалию у героя (для теста -anomalytest).</summary>
    public static Anomaly ForceSpawnAnomalyAtHero()
    {
        var player = GameObject.Find("Player");
        if (player == null) return null;

        var wg = WorldGenerator.Instance;
        Vector3 pos = player.transform.position;
        float y = wg != null ? wg.GetHeight(pos.x, pos.z) : pos.y;
        Vector3 center = new Vector3(pos.x, y, pos.z);

        var anomaly = new Anomaly(AnomalyType.MushroomGrove, center, "дикий гриб", "Грибная роща (тест)");
        _anomalies.Add(anomaly);
        Debug.Log($"[BiomeAnomalies] тестовая аномалия у героя");
        return anomaly;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame() => _anomalies.Clear();
}

/// <summary>Драйвер аномалий.</summary>
public class BiomeAnomaliesDriver : MonoBehaviour
{
    private void Start() => BiomeAnomalies.GenerateForNewGame();
    private void Update() => BiomeAnomalies.Tick();
}