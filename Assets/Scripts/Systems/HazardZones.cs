using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-042: Вредные участки биомов (S.T.A.L.K.E.R.). Локальные зоны с ядовитой водой,
/// газом или топью, требующие защиты или обхода. Упрощённо: 3–5 вредных зон (200–600 м
/// от старта); урон 3 HP/с при нахождении внутри, броня снижает урон (множитель
/// 1 − Reduction брони); обход — просто обойти зону.
/// </summary>
public static class HazardZones
{
    public enum HazardType { PoisonWater, Gas, Quagmire }

    public class Zone
    {
        public HazardType Type;
        public Vector3 Center;
        public float Radius = 12f;
        public string RussianName; // «ядовитая вода» / «газовая взвесь» / «топь»

        public Zone(HazardType type, Vector3 center, string name)
        {
            Type = type; Center = center; RussianName = name;
        }
    }

    private static readonly List<Zone> _zones = new List<Zone>();
    private static readonly HazardType[] _types = { HazardType.PoisonWater, HazardType.Gas, HazardType.Quagmire };
    private static readonly string[] _names = { "ядовитая вода", "газовая взвесь", "топь" };

    /// <summary>Все вредные зоны сессии (для тестов).</summary>
    public static IReadOnlyList<Zone> All => _zones;

    /// <summary>Сгенерировать вредные зоны при новой игре (3–5 штук, 200–600 м от старта).</summary>
    public static void GenerateForNewGame()
    {
        _zones.Clear();

        int count = Random.Range(3, 6);
        for (int i = 0; i < count; i++)
        {
            var type = _types[Random.Range(0, _types.Length)];
            string name = _names[(int)type];

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(200f, 600f);
            Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
            Vector3 center = new Vector3(flat.x, y, flat.y);

            _zones.Add(new Zone(type, center, name));
        }

        Debug.Log($"[HazardZones] сгенерировано вредных зон: {_zones.Count}");
    }

    /// <summary>Вызывается каждый кадр из HazardZonesDriver: урон при нахождении внутри зоны.</summary>
    public static void Tick()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        var combat = player.GetComponent<SwordCombat>();
        if (combat == null) return;

        // Броня снижает урон: множитель (1 − Reduction)
        float armorMul = 1f - Equipment.Armor.Reduction;

        foreach (var zone in _zones)
        {
            float dist = Vector3.Distance(player.transform.position, zone.Center);
            if (dist <= zone.Radius)
            {
                // Урон: 3 HP/с × снижение бронёй
                float dmg = 3f * Time.deltaTime * Mathf.Max(0.1f, armorMul);
                combat.TakeDamage(dmg);

                // Топь замедляет (упрощённо: уведомление раз в 5 с)
                if (zone.Type == HazardType.Quagmire && Time.time - _lastQuagNotice > 5f)
                {
                    _lastQuagNotice = Time.time;
                    ControlsHint.Notice("Топь: движение затруднено");
                }
            }
        }
    }

    private static float _lastQuagNotice;

    /// <summary>T-042: форсировать зону у героя (для теста -hazardtest).</summary>
    public static Zone ForceSpawnZoneAtHero()
    {
        var player = GameObject.Find("Player");
        if (player == null) return null;

        var wg = WorldGenerator.Instance;
        Vector3 pos = player.transform.position;
        float y = wg != null ? wg.GetHeight(pos.x, pos.z) : pos.y;
        Vector3 center = new Vector3(pos.x, y, pos.z);

        var zone = new Zone(HazardType.PoisonWater, center, "ядовитая вода (тест)");
        _zones.Add(zone);
        Debug.Log("[HazardZones] тестовая вредная зона у героя");
        return zone;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame() => _zones.Clear();
}

/// <summary>Драйвер вредных зон.</summary>
public class HazardZonesDriver : MonoBehaviour
{
    private void Start() => HazardZones.GenerateForNewGame();
    private void Update() => HazardZones.Tick();
}