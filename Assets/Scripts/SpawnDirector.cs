using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Директор населения пустоши: держит плотность врагов вокруг игрока и подсеивает новые
/// группы за пределами видимости — мир не «вымирает» после зачистки.
/// Часть спавнов — стычки: две враждующие фракции появляются рядом, и Bandit сам находит
/// чужака через FactionRelations. Слишком далёкие враги убираются, чтобы население
/// не росло бесконечно и не копились объекты.
/// </summary>
public class SpawnDirector : MonoBehaviour
{
    // M43: NPC в мире стали заметно реже — меньше цели населения, мельче волны и стычки
    [Header("Население")]
    [SerializeField] private int banditTarget = 14;
    [SerializeField] private int wolfTarget = 10;
    [SerializeField] private int robotTarget = 5;      // стражи заброшенных руин
    [SerializeField] private int maxPerWave = 3;

    [Header("Дистанции")]
    [SerializeField] private float minSpawnDistance = 70f;   // не появляемся на глазах
    [SerializeField] private float maxSpawnDistance = 165f;
    [SerializeField] private float cullDistance = 260f;

    [Header("Стычки фракций")]
    [SerializeField] private float skirmishChance = 0.28f;
    [SerializeField] private int skirmishGroup = 2;

    private WorldGenerator _world;
    private Transform _player;
    private float _timer = 4f;

    public void Init(WorldGenerator world) { _world = world; }

    private void Update()
    {
        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        _timer = 4f;

        if (_world == null)
        {
            _world = FindObjectOfType<WorldGenerator>();
            if (_world == null) return;
        }
        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
        }
        if (_player == null) return;

        CullFarEnemies();

        int bandits = WildBandits();
        if (bandits < banditTarget && TryPickSpot(out Vector3 center))
        {
            if (Random.value < skirmishChance)
                SpawnSkirmish(center);
            else
                SpawnBanditPack(center, Mathf.Clamp(banditTarget - bandits, 1, maxPerWave), Factions.Random());
        }

        int wolves = AliveWolves();
        if (wolves < wolfTarget && TryPickSpot(out Vector3 wolfSpot))
            SpawnWolfPack(wolfSpot, Mathf.Clamp(wolfTarget - wolves, 1, maxPerWave));

        // Роботы живут только в заброшенных руинах: их не бывает в пустоши или джунглях
        int robots = WildRobots();
        if (robots < robotTarget && TryPickRuinsSpot(out Vector3 ruinsSpot))
            SpawnRobotPack(ruinsSpot, Mathf.Clamp(robotTarget - robots, 1, 2));
    }

    // ----- Спавн -----

    private void SpawnBanditPack(Vector3 center, int count, Faction faction)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = Jitter(center, 7f);
            SpawnBandit(pos, faction, LevelNear(pos), center, 18f);
        }
    }

    /// <summary>Две враждующие группы в 18 м друг от друга — дерутся сразу, без участия игрока.</summary>
    private void SpawnSkirmish(Vector3 center)
    {
        var factions = new List<Faction> { Faction.Dustmen, Faction.Shek, Faction.Hivers };
        Faction a = factions[Random.Range(0, factions.Count)];
        factions.Remove(a);
        Faction b = factions[Random.Range(0, factions.Count)];

        float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
        Vector3 centerA = center + dir * 9f;
        Vector3 centerB = center - dir * 9f;

        int countA = Random.Range(2, skirmishGroup + 1);
        int countB = Random.Range(2, skirmishGroup + 1);

        for (int i = 0; i < countA; i++)
        {
            Vector3 pos = Jitter(centerA, 3.5f);
            SpawnBandit(pos, a, LevelNear(pos), centerA, 16f);
        }
        for (int i = 0; i < countB; i++)
        {
            Vector3 pos = Jitter(centerB, 3.5f);
            SpawnBandit(pos, b, LevelNear(pos), centerB, 16f);
        }

        Debug.Log($"[Spawn] стычка: {Factions.Russian(a)} ({countA}) против {Factions.Russian(b)} ({countB})");
    }

    private Bandit SpawnBandit(Vector3 pos, Faction faction, int level, Vector3 home, float homeRadius)
    {
        var go = new GameObject("Bandit");
        go.transform.position = new Vector3(pos.x, _world.GetHeight(pos.x, pos.z), pos.z);
        go.transform.localScale = Vector3.one * Random.Range(0.95f, 1.1f);

        Bandit.ForceNextFaction(faction);
        Bandit.ForceNextLevel(Mathf.Clamp(level, 1, 10));
        // M40 (T-314): HP и урон масштабируются тиром зоны
        int tier = ZoneDanger.TierAt(pos.x, pos.z);
        Bandit.ForceNextHealthScale(ZoneDanger.EnemyHealthMul(tier));
        Bandit.ForceNextDamageScale(ZoneDanger.EnemyDamageMul(tier));
        var bandit = go.AddComponent<Bandit>();
        if (homeRadius > 0f) bandit.SetHome(home, homeRadius);
        bandit.SetWild(true);   // M25: порождение директора — можно выгружать вдали
        return bandit;
    }

    private void SpawnWolfPack(Vector3 center, int count)
    {
        // T-024: фауна по биомам — в скалах/каньонах волки реже
        if (!BiomeFauna.ShouldSpawnWolvesHere(center)) return;

        for (int i = 0; i < count; i++)
        {
            Vector3 pos = Jitter(center, 5f);
            var go = new GameObject("Wolf");
            go.transform.position = new Vector3(pos.x, _world.GetHeight(pos.x, pos.z), pos.z);
            go.transform.localScale = Vector3.one * Random.Range(0.9f, 1.15f);
            // M40 (T-314): HP и урон волков масштабируются тиром зоны
            int wtier = ZoneDanger.TierAt(pos.x, pos.z);
            Wolf.ForceNextHealthScale(ZoneDanger.EnemyHealthMul(wtier));
            Wolf.ForceNextDamageScale(ZoneDanger.EnemyDamageMul(wtier));
            go.AddComponent<Wolf>();
        }
    }

    /// <summary>Стая роботов в руинах: 1-3 машины вокруг точки, дом — сама точка.</summary>
    private void SpawnRobotPack(Vector3 center, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = Jitter(center, 5f);
            var go = new GameObject("Robot");
            go.transform.position = new Vector3(pos.x, _world.GetHeight(pos.x, pos.z), pos.z);
            go.transform.localScale = Vector3.one * Random.Range(1f, 1.12f);
            Robot.ForceNextLevel(RobotLevelAt(pos));
            var robot = go.AddComponent<Robot>();
            robot.SetHome(center, 16f);
            robot.SetWild(true);   // M25: порождение директора — можно выгружать вдали
        }
        Debug.Log($"[Spawn] роботы в руинах: {count} (уровни {RobotLevelAt(center)})");
    }

    /// <summary>
    /// Уровень робота: у края города-призрака — 3-5, в сердце руин — до 20.
    /// Далёкие острова руин (по шуму) дают 2-6, к ним добавляется удалённость от старта.
    /// </summary>
    public static int RobotLevelAt(Vector3 pos)
    {
        float dAnchor = Vector2.Distance(new Vector2(pos.x, pos.z), BiomeMap.RuinsAnchor);

        int byDepth;
        if (dAnchor <= BiomeMap.RuinsAnchorRadius)
            byDepth = Mathf.RoundToInt(Mathf.Lerp(3f, 20f, 1f - dAnchor / BiomeMap.RuinsAnchorRadius));
        else
            byDepth = Mathf.RoundToInt(Mathf.Lerp(6f, 2f, Mathf.Clamp01((dAnchor - BiomeMap.RuinsAnchorRadius) / 40f)));

        float fromStart = new Vector2(pos.x, pos.z).magnitude;
        int byDistance = Mathf.RoundToInt(Mathf.Lerp(2f, 14f, Mathf.InverseLerp(120f, 700f, fromStart)));

        return Mathf.Clamp(Mathf.Max(byDepth, byDistance) + Random.Range(-1, 2), 1, 20);
    }

    // ----- Служебное -----

    /// <summary>Убрать врагов, оставшихся далеко за спиной: их место займут новые.</summary>
    private void CullFarEnemies()
    {
        // M25: выгружаем только «диких» (спавн директора). Караваны, охрана лагерей и POI,
        // пленники, спутники, охотники за головами и Страж руин вдали не исчезают.
        foreach (var bandit in FindObjectsOfType<Bandit>())
        {
            if (bandit.IsDead || !bandit.IsWild) continue;
            if (DistanceFlat(bandit.transform.position, _player.position) > cullDistance)
                Destroy(bandit.gameObject);
        }
        foreach (var wolf in FindObjectsOfType<Wolf>())
        {
            if (wolf.IsDead) continue;
            if (DistanceFlat(wolf.transform.position, _player.position) > cullDistance)
                Destroy(wolf.gameObject);
        }
        foreach (var robot in FindObjectsOfType<Robot>())
        {
            if (robot.IsDead || !robot.IsWild) continue;
            if (DistanceFlat(robot.transform.position, _player.position) > cullDistance)
                Destroy(robot.gameObject);
        }
    }

    private bool TryPickSpot(out Vector3 pos, float minDist = -1f, float maxDist = -1f)
    {
        if (minDist < 0f) minDist = minSpawnDistance;
        if (maxDist < 0f) maxDist = maxSpawnDistance;
        pos = Vector3.zero;

        Vector2 playerFlat = new Vector2(_player.position.x, _player.position.z);
        float waterLevel = _world.WaterLevel;

        for (int i = 0; i < 30; i++)
        {
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float dist = Random.Range(minDist, maxDist);
            // Мир чанкенный и бесконечный: спавним вокруг игрока без жёстких границ карты
            float x = _player.position.x + Mathf.Cos(ang) * dist;
            float z = _player.position.z + Mathf.Sin(ang) * dist;

            if (Vector2.Distance(new Vector2(x, z), playerFlat) < minDist * 0.8f) continue;
            if (_world.GetSlope(x, z, 1.5f) > 0.65f) continue;

            float y = _world.GetHeight(x, z);
            if (y < waterLevel + 0.9f) continue; // не спавним в прудах
            if (Cities.InAny(x, z, 12f)) continue; // города — безопасная зона
            if (BiomeMap.InStarterValley(x, z, 30f)) continue; // M28: Долина новичка — безопасная зона

            pos = new Vector3(x, y, z);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Точка спавна роботов: только в биоме руин, не в воде, не в городе и не на крутом склоне.
    /// </summary>
    private bool TryPickRuinsSpot(out Vector3 pos)
    {
        pos = Vector3.zero;
        for (int i = 0; i < 40; i++)
        {
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float dist = Random.Range(60f, 190f);
            float x = _player.position.x + Mathf.Cos(ang) * dist;
            float z = _player.position.z + Mathf.Sin(ang) * dist;

            if (_world.BiomeAt(x, z) != Biome.Ruins) continue;
            if (_world.GetSlope(x, z, 1.5f) > 0.6f) continue;

            float y = _world.GetHeight(x, z);
            if (y < _world.WaterLevel + 0.9f) continue;
            if (Cities.InAny(x, z, 12f)) continue;

            pos = new Vector3(x, y, z);
            return true;
        }
        return false;
    }

    /// <summary>Уровень врага растёт с удалением от игрока: рядом — слабые, дальше — сильные.</summary>
    private int LevelNear(Vector3 pos)
    {
        float d = DistanceFlat(pos, _player.position);
        int baseLevel = Mathf.RoundToInt(Mathf.Lerp(1f, 9f, Mathf.InverseLerp(60f, 200f, d)));
        // M40 (T-314): тир зоны задаёт минимальный уровень врага (Долина — T1, слабые)
        int tier = ZoneDanger.TierAt(pos.x, pos.z);
        int zoneBase = tier <= 1 ? 1 : Mathf.Clamp(1 + (tier - 1) * 2, 1, 10);
        baseLevel = Mathf.Max(baseLevel, zoneBase);
        return Mathf.Clamp(baseLevel + Random.Range(-1, 2), 1, 10);
    }

    private Vector3 Jitter(Vector3 center, float radius)
    {
        return center + new Vector3(Random.Range(-radius, radius), 0f, Random.Range(-radius, radius));
    }

    private static float DistanceFlat(Vector3 a, Vector3 b) =>
        new Vector2(a.x - b.x, a.z - b.z).magnitude;

    // ----- Диагностика (используется в [DIAG]) -----

    public static int AliveBandits()
    {
        int n = 0;
        foreach (var b in FindObjectsOfType<Bandit>()) if (!b.IsDead) n++;
        return n;
    }

    public static int AliveWolves()
    {
        int n = 0;
        foreach (var w in FindObjectsOfType<Wolf>()) if (!w.IsDead) n++;
        return n;
    }

    public static int AliveRobots() => Robot.AliveCount;

    /// <summary>M25: «дикие» бандиты — только порождение директора (их и выгружаем, и под них считаем плотность).</summary>
    public static int WildBandits()
    {
        int n = 0;
        foreach (var b in FindObjectsOfType<Bandit>()) if (!b.IsDead && b.IsWild) n++;
        return n;
    }

    /// <summary>M25: «дикие» роботы — только порождение директора (роботы фортов POI и босс не в счёт).</summary>
    public static int WildRobots()
    {
        int n = 0;
        foreach (var r in FindObjectsOfType<Robot>()) if (!r.IsDead && r.IsWild) n++;
        return n;
    }

    /// <summary>Сколько пар враждующих бандитов уже сошлись в бою (ближе 20 м друг к другу).</summary>
    public static int ActiveSkirmishes()
    {
        var all = FindObjectsOfType<Bandit>();
        int pairs = 0;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].IsDead) continue;
            for (int j = i + 1; j < all.Length; j++)
            {
                if (all[j].IsDead) continue;
                if (!FactionRelations.AreHostile(all[i].CurrentFaction, all[j].CurrentFaction)) continue;
                if (DistanceFlat(all[i].transform.position, all[j].transform.position) < 20f) pairs++;
            }
        }
        return pairs;
    }
}
