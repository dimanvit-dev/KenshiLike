using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-036: Аномальные зоны с артефактами (S.T.A.L.K.E.R.). Опасные участки с видимыми
/// аномалиями (светящиеся сферы), редкими артефактами и риском для здоровья; нужны
/// защита, зелья или обход. Аномалии — круглые зоны 15–25 м радиуса с уроном 5 HP/с
/// при нахождении внутри; в центре — редкий артефакт («Аномальный кристалл», шанс 30%).
/// Аномалии спавнятся в 200–600 м от старта (3–6 штук); подбор артефакта — войти в центр (≤3 м).
/// </summary>
public static class AnomalyZones
{
    public class Zone
    {
        public Vector3 Center;
        public float Radius;
        public bool ArtifactSpawned;   // артефакт уже появился?
        public bool ArtifactCollected; // артефакт уже собран?

        public Zone(Vector3 center, float radius)
        {
            Center = center; Radius = radius;
        }
    }

    private static readonly List<Zone> _zones = new List<Zone>();
    private const int ArtifactChance = 30; // 30% шанс на артефакт в зоне

    /// <summary>Все зоны сессии (для тестов).</summary>
    public static IReadOnlyList<Zone> All => _zones;

    /// <summary>Сгенерировать аномальные зоны при новой игре (3–6 штук, 200–600 м от старта).</summary>
    public static void GenerateForNewGame()
    {
        _zones.Clear();

        int count = Random.Range(3, 7);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(200f, 600f);
            Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
            Vector3 center = new Vector3(flat.x, y, flat.y);
            float radius = Random.Range(15f, 25f);

            _zones.Add(new Zone(center, radius));
        }

        Debug.Log($"[AnomalyZones] сгенерировано зон: {_zones.Count}");
    }

    /// <summary>Вызывается каждый кадр из AnomalyZonesDriver: урон при нахождении внутри зоны.</summary>
    public static void Tick()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        var combat = player.GetComponent<SwordCombat>();
        if (combat == null) return;

        foreach (var zone in _zones)
        {
            float dist = Vector3.Distance(player.transform.position, zone.Center);
            if (dist <= zone.Radius)
            {
                // Урон: 5 HP/с (каждый кадр — deltaTime * 5)
                combat.TakeDamage(5f * Time.deltaTime);

                // Артефакт в центре (≤3 м): шанс 30%
                if (dist <= 3f && !zone.ArtifactSpawned && Random.value < ArtifactChance / 100f)
                {
                    zone.ArtifactSpawned = true;
                    Inventory.Add("аномальный кристалл", 1);
                    ControlsHint.Notice("🔮 Редкость: Аномальный кристалл!");
                    WorldEventFeed.Report("Аномальный кристалл найден в аномальной зоне", 0, zone.Center);
                    StoryTeller.ReportNews("Герой нашёл аномальный кристалл");
                    Debug.Log("[AnomalyZones] артефакт найден: аномальный кристалл");
                }
            }
        }
    }

    /// <summary>T-036: форсировать зону у героя (для теста -anomalyzonetest).</summary>
    public static Zone ForceSpawnZoneAtHero()
    {
        var player = GameObject.Find("Player");
        if (player == null) return null;

        var wg = WorldGenerator.Instance;
        Vector3 pos = player.transform.position;
        float y = wg != null ? wg.GetHeight(pos.x, pos.z) : pos.y;
        Vector3 center = new Vector3(pos.x, y, pos.z);

        var zone = new Zone(center, 20f);
        _zones.Add(zone);
        Debug.Log("[AnomalyZones] тестовая зона у героя");
        return zone;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame() => _zones.Clear();

    /// <summary>T-039: перемешать зоны после выброса (новые случайные позиции).</summary>
    public static void ShuffleZones()
    {
        foreach (var zone in _zones)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(200f, 600f);
            Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
            zone.Center = new Vector3(flat.x, y, flat.y);
        }
        Debug.Log($"[AnomalyZones] зоны перемешаны после выброса: {_zones.Count}");
    }
}

/// <summary>Драйвер аномальных зон.</summary>
public class AnomalyZonesDriver : MonoBehaviour
{
    private void Start() => AnomalyZones.GenerateForNewGame();
    private void Update() => AnomalyZones.Tick();
}