using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Бандитский лагерь: палатки, частокол из кольев, костёр (точечный свет +
/// мерцающее пламя), ящики и бочки. Всё склеено в один меш (один draw call).
/// Вокруг лагеря бутстрап спавнит бандитов с привязкой к центру лагеря.
/// </summary>
public class BanditCamp : MonoBehaviour
{
    private static readonly Dictionary<Color, Material> _materials = new Dictionary<Color, Material>();

    [System.Serializable]
    public class CampInfo
    {
        public Vector3 center;
        public Faction faction;
        public int tier;
        public int chiefGen;                 // B-20: «поколение» главаря — детерминирует точку его спавна
        public float lastRespawn = -999f;    // B-20: время последнего пополнения (замедленный респавн)
        public GameObject gate;               // T-008: объект ворот (если есть)
    }

    private static readonly List<CampInfo> _camps = new List<CampInfo>();

    /// <summary>Статический реестр лагерей (B-3 маршруты караванов, B-4 респавн).</summary>
    public static IReadOnlyList<CampInfo> Camps => _camps;

    private static readonly Color RagDark  = new Color(0.30f, 0.14f, 0.12f);
    private static readonly Color RagRed   = new Color(0.42f, 0.16f, 0.13f);
    private static readonly Color WoodCol  = new Color(0.36f, 0.26f, 0.16f);
    private static readonly Color StoneCol = new Color(0.42f, 0.40f, 0.38f);
    private static readonly Color FlameCol = new Color(1f, 0.55f, 0.12f);

    private Light _fireLight;
    private readonly List<Transform> _flames = new List<Transform>();
    private float _t;
    private Faction _faction = Faction.Dustmen;

    private static Material Mat(Color c)
    {
        Material m;
        if (!_materials.TryGetValue(c, out m))
        {
            m = GameShaders.CreateMaterial(c);
            _materials[c] = m;
        }
        return m;
    }

    /// <summary>Строит лагерь в точке center. Возвращает позицию костра.</summary>
    public static Vector3 Build(Vector3 center, WorldGenerator world, int tier)
    {
        return Build(center, world, tier, Factions.Random());
    }

    /// <summary>Фракционный лагерь в духе Kenshi: палатки и знамёна в цветах фракции.</summary>
    public static Vector3 Build(Vector3 center, WorldGenerator world, int tier, Faction faction)
    {
        var go = new GameObject($"BanditCamp_{faction}");
        go.transform.position = center;
        var camp = go.AddComponent<BanditCamp>();
        camp._faction = faction;
        camp._campTier = tier; // B-9: тир лагеря для вышек/знамён/лута
        camp.BuildStructures();
        var info = new CampInfo { center = center, faction = faction, tier = tier }; // B-4
        SpawnForge(center, world);                 // наковальня и верстак в лагере
        SpawnBoss(center, world, tier, faction, info); // N-1: главарь лагеря (B-20: 3-й тир — вожак рангом выше)
        SpawnArchers(center, world, tier, faction); // B-8: 1-2 лучника на лагерь
        SpawnLootChest(center, world, tier, faction); // B-9: сундук с лутом
        Prisoners.BuildCage(center, world, tier, faction); // B-15: пленные в клетке (тиры 2+)
        PatrolManager.AddCamp(center, faction);    // N-2: патруль фракции
        RaidManager.Ensure();                      // B-16: налёты лагерей (лагеря 2+ тира)
        _camps.Add(info);
        return camp._firePos;
    }

    /// <summary>Кузнечный уголок лагеря: наковальня и верстак у частокола.</summary>
    private static void SpawnForge(Vector3 center, WorldGenerator world)
    {
        if (world == null) return;
        for (int i = 0; i < 2; i++)
        {
            float angDeg = i == 0 ? 30f : 330f;
            float a = angDeg * Mathf.Deg2Rad;
            float x = center.x + Mathf.Cos(a) * 2.4f;
            float z = center.z + Mathf.Sin(a) * 2.4f;
            CraftingStation.Build(new Vector3(x, world.GetHeight(x, z), z),
                Quaternion.Euler(0f, -angDeg + 90f, 0f),
                i == 0 ? CraftingStationKind.Anvil : CraftingStationKind.Workbench);
        }
    }

    /// <summary>
    /// N-1: главарь лагеря — крупнее (x1.3), уровень tier+3, HP x1.5, редкий дроп.
    /// B-20: у лагерей 3-го тира главарь рангом выше — уровень tier+4 (не выше 15), HP x1.6,
    /// крупнее (x1.5), знамя за спиной, лут в трупе.
    /// </summary>
    private static void SpawnBoss(Vector3 center, WorldGenerator world, int tier, Faction faction, CampInfo info)
    {
        if (world == null) return;
        bool chieftain = tier >= 3;

        // Точка спавна главаря 3-го тира детерминирована (хеш центра и поколения): она же — ключ
        // KillRegistry, поэтому убитый главарь не возвращается после загрузки сейва
        float unit = Mathf.Repeat(Mathf.Sin(center.x * 12.9898f + center.z * 78.233f + info.chiefGen * 37.719f) * 43758.5453f, 1f);
        float ang = chieftain ? unit * 2f * Mathf.PI : Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float x = center.x + Mathf.Cos(ang) * 3f;
        float z = center.z + Mathf.Sin(ang) * 3f;
        var go = new GameObject(chieftain ? "Chieftain" : "Boss");
        go.transform.position = new Vector3(x, world.GetHeight(x, z), z);
        go.transform.localScale = Vector3.one * (chieftain ? 1.5f : 1.3f);
        Bandit.ForceNextLevel(chieftain ? Mathf.Clamp(tier + 4, 1, 15) : Mathf.Clamp(tier + 3, 1, 10));
        Bandit.ForceNextFaction(faction);
        if (chieftain) Bandit.ForceNextChieftain();
        else Bandit.ForceNextBoss();
        var bandit = go.AddComponent<Bandit>();
        bandit.SetHome(center, 18f);
        if (chieftain)
            Debug.Log($"[Camp] главарь лагеря {Factions.Russian(faction)} ({x:0},{z:0}): уровень {bandit.Level}, HP {bandit.HealthMax:0}");
    }

    /// <summary>B-8: 1 лучник на лагерь (M43: реже — было 1-2; уровень как у остальных в этом лагере).</summary>
    private static void SpawnArchers(Vector3 center, WorldGenerator world, int tier, Faction faction)
    {
        if (world == null) return;

        // M43: один лучник на лагерь — население мира стало реже
        int archerCount = 1;
        for (int i = 0; i < archerCount; i++)
        {
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float rad = Random.Range(5f, 12f);
            float x = center.x + Mathf.Cos(ang) * rad;
            float z = center.z + Mathf.Sin(ang) * rad;

            var go = new GameObject("Archer");
            go.transform.position = new Vector3(x, world.GetHeight(x, z), z);
            go.transform.localScale = Vector3.one * Random.Range(0.95f, 1.1f);
            Bandit.ForceNextLevel(Mathf.Clamp(tier + Random.Range(0, 3), 1, 10));
            Bandit.ForceNextFaction(faction);
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHome(center, 16f);
            bandit.SetArcher(true);
        }
    }

    /// <summary>B-9: сундук с лутом у лагеря (30-80 золота + 1 железо/бинт; открывается один раз при подходе на 2 м).</summary>
    private static void SpawnLootChest(Vector3 center, WorldGenerator world, int tier, Faction faction)
    {
        if (world == null) return;

        // Позиция сундука: 4-8 м от центра лагеря, случайный угол (не у костра, чтобы не задеть наковальню)
        float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float rad = 4f + tier * 0.5f;
        Vector3 pos = new Vector3(center.x + Mathf.Cos(ang) * rad, 0f,
                                   center.z + Mathf.Sin(ang) * rad);
        pos.y = world.GetHeight(pos.x, pos.z) + 0.3f; // M27: сундук — по земле под ним, а не по высоте центра лагеря

        var go = new GameObject("LootChest");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 0.6f;

        // Процедурный сундук: куб (коробка) + тонкая полоска (крышка)
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = GameShaders.CreateMaterial(new Color(0.4f, 0.3f, 0.2f));

        // Компонент для проверки proximity и выдачи лута
        go.AddComponent<LootChest>();
    }

    // ---------------- B-20: главарь лагеря 3-го тира и деморализация ----------------

    private const float DemoralizedInterval = 180f; // сломленный лагерь пополняется вдвое реже (вместо 90 с)
    private static readonly Dictionary<CampInfo, bool> _demoralized = new Dictionary<CampInfo, bool>();

    /// <summary>Сколько лагерей сейчас сломлены (диагностика).</summary>
    public static int DemoralizedCount => _demoralized.Count;

    public static bool IsDemoralized(CampInfo camp) => camp != null && _demoralized.ContainsKey(camp);

    /// <summary>B-20: лагерь с этим центром деморализован? (PatrolManager даёт его патрулям ослабленных новичков).</summary>
    public static bool IsDemoralizedAt(Vector3 center)
    {
        return IsDemoralized(FindCamp(center));
    }

    /// <summary>B-20: главарь пал — лагерь деморализован: респавн вдвое медленнее, новички слабее на 20%.</summary>
    public static void OnChieftainDead(Bandit chieftain)
    {
        CampInfo camp = FindCamp(chieftain.Home);
        if (camp == null || _demoralized.ContainsKey(camp)) return;
        _demoralized[camp] = true;
        FactionJournal.Log($"Лагерь {Factions.Russian(camp.faction)} ({camp.center.x:0},{camp.center.z:0}) деморализован: главарь пал");

        var player = GameObject.Find("Player");
        if (player != null && Flat(player.transform.position, camp.center) <= 120f)
            ControlsHint.Notice($"Лагерь без главаря: {Factions.Russian(camp.faction)} сломлены — их меньше, и они слабее");
        Debug.Log($"[Camp] лагерь {Factions.Russian(camp.faction)} ({camp.center.x:0},{camp.center.z:0}) деморализован: пополнение раз в 180 с, новые бойцы слабее на 20%");
    }

    /// <summary>T-008: деморализовать лагерь по центру (ворота пали — аналог B-20).</summary>
    public static void DemoralizeCampAt(Vector3 center)
    {
        CampInfo info = FindCamp(center);
        if (info == null || _demoralized.ContainsKey(info)) return;
        _demoralized[info] = true;
        FactionJournal.Log($"Лагерь {Factions.Russian(info.faction)} ({info.center.x:0},{info.center.z:0}) деморализован: ворота пали");
        Debug.Log($"[T-008] лагерь {Factions.Russian(info.faction)} ({info.center.x:0},{info.center.z:0}) деморализован: ворота пали");
    }

    private static CampInfo FindCamp(Vector3 pos)
    {
        CampInfo best = null;
        float bestDist = 30f;
        foreach (var c in _camps)
        {
            float d = Flat(c.center, pos);
            if (d < bestDist) { bestDist = d; best = c; }
        }
        return best;
    }

    private static bool HasChieftain(CampInfo camp)
    {
        foreach (var b in Bandit.All)
            if (b != null && !b.IsDead && b.IsChieftain && Flat(b.Home, camp.center) < 30f) return true;
        return false;
    }

    /// <summary>Живые бойцы лагеря (привязаны к его центру и той же фракцией), включая главаря.</summary>
    private static int AliveResidents(CampInfo camp)
    {
        int alive = 0;
        foreach (var b in Bandit.All)
        {
            if (b == null || b.IsDead) continue;
            if ((b.Home - camp.center).magnitude < 16f && b.CurrentFaction == camp.faction) alive++;
        }
        return alive;
    }

    private static void SpawnResident(CampInfo camp, WorldGenerator world, bool demoralized)
    {
        float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float rad = Random.Range(4f, 10f);
        float px = camp.center.x + Mathf.Cos(ang) * rad;
        float pz = camp.center.z + Mathf.Sin(ang) * rad;
        var go = new GameObject("Bandit");
        go.transform.position = new Vector3(px, world.GetHeight(px, pz), pz);
        go.transform.localScale = Vector3.one * Random.Range(0.95f, 1.1f);
        Bandit.ForceNextLevel(Mathf.Clamp(camp.tier + Random.Range(0, 3), 1, 10));
        Bandit.ForceNextFaction(camp.faction);
        if (demoralized) Bandit.ForceNextDemoralized(); // B-20: новичок сломленного лагеря слабее на 20%
        var bandit = go.AddComponent<Bandit>();
        bandit.SetHome(camp.center, 14f);

        // B-8: 20-30% респавнящихся бандитов — лучники
        if (Random.value < 0.25f)
            bandit.SetArcher(true);
    }

    private static float Flat(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }

    /// <summary>
    /// B-4: держать у лагеря минимум 3 живых бандита; вызывается раз в 90 с.
    /// B-20: пока лагерь деморализован (главарь пал), пополнение идёт раз в 180 с и новичок слабее на 20%;
    /// полная зачистка снимает деморализацию — лагерь занимает новая банда со своим главарем.
    /// </summary>
    public static void RespawnTick(WorldGenerator world)
    {
        if (_camps.Count == 0 || world == null) return;

        foreach (var camp in _camps)
        {
            int alive = AliveResidents(camp);
            bool demoralized = IsDemoralized(camp);

            // B-20: полная зачистка снимает деморализацию — лагерь занимает новая банда со своим главарем
            if (demoralized && alive == 0)
            {
                _demoralized.Remove(camp);
                demoralized = false;
                camp.chiefGen++;
                Debug.Log($"[Camp] лагерь {Factions.Russian(camp.faction)} ({camp.center.x:0},{camp.center.z:0}) зачищен полностью — деморализация снята, лагерь заняла новая банда");
                if (camp.tier >= 3)
                    SpawnBoss(camp.center, world, camp.tier, camp.faction, camp);
            }

            if (alive >= 3) continue;
            if (demoralized && Time.time - camp.lastRespawn < DemoralizedInterval) continue;
            camp.lastRespawn = Time.time;

            SpawnResident(camp, world, demoralized);
            Debug.Log($"[Camp] лагерь {Factions.Russian(camp.faction)}: бандитов живо {alive + 1}{(demoralized ? " (лагерь без главаря — новичок слабее)" : "")}");
        }
    }

    /// <summary>
    /// B-20: самопроверка (-bosstest) — сила главаря, его смерть и лут, замедленный и ослабленный
    /// респавн, снятие деморализации при полной зачистке. Возвращает сводку для лога.
    /// </summary>
    public static string SelfTest()
    {
        var world = WorldGenerator.Instance;
        Bandit chief = null;
        foreach (var b in Bandit.All)
            if (b != null && !b.IsDead && b.IsChieftain && (chief == null || b.Level > chief.Level)) chief = b;
        if (chief == null || world == null) return "главаря 3-го тира не найдено";

        CampInfo camp = FindCamp(chief.Home);
        string report = $"главарь {Factions.Russian(camp.faction)} ({camp.center.x:0},{camp.center.z:0}): уровень {chief.Level}, HP {chief.HealthMax:0} против {40f + 20f * chief.Level:0} у обычного бойца того же уровня; лут: {Equipment.WeaponName(chief.ChiefWeaponId)}, {Equipment.ArmorName(chief.ChiefArmorId)}";

        // 1) Смерть главаря: лагерь деморализован, лут лежит в трупе
        chief.TakeDamage(99999f, default, false);
        CorpseLoot corpse = chief.GetComponent<CorpseLoot>(); // компонент появляется уже после смерти
        report += $"; после смерти деморализован={IsDemoralized(camp)}, труп обыскан={(corpse != null && corpse.TryLoot())}";

        // 2) В лагере оставляем одного бойца: пополнение должно прийти ослабленным, а второй раз подряд — нет
        bool kept = false;
        foreach (var b in Bandit.All)
        {
            if (b == null || b.IsDead || b.Demoralized) continue;
            if ((b.Home - camp.center).magnitude >= 16f || b.CurrentFaction != camp.faction) continue;
            if (!kept) { kept = true; continue; }
            b.TakeDamage(99999f, default, false);
        }
        RespawnTick(world);
        int recruits = 0;
        float recruitHp = 0f, recruitNormal = 0f;
        foreach (var b in Bandit.All)
            if (b != null && !b.IsDead && b.Demoralized) { recruits++; recruitHp = b.HealthMax; recruitNormal = 40f + 20f * b.Level; }
        report += $"; пополнение без главаря: новичков {recruits}, HP {recruitHp:0} вместо {recruitNormal:0}";
        RespawnTick(world);
        int recruitsAgain = 0;
        foreach (var b in Bandit.All)
            if (b != null && !b.IsDead && b.Demoralized) recruitsAgain++;
        report += $"; второй респавн сразу: новичков {recruitsAgain}";

        // 3) Полная зачистка: деморализация снимается, у лагеря снова есть главарь
        foreach (var b in Bandit.All)
        {
            if (b == null || b.IsDead) continue;
            if ((b.Home - camp.center).magnitude < 16f && b.CurrentFaction == camp.faction) b.TakeDamage(99999f, default, false);
        }
        RespawnTick(world);
        report += $"; после полной зачистки деморализован={IsDemoralized(camp)}, новый главарь={HasChieftain(camp)}";
        return report;
    }

    private Vector3 _firePos;
    private int _campTier; // B-9: тир лагеря для разнообразия вышек/знамён/лута

    private void BuildStructures()
    {
        var batch = new ProceduralMesh.Batch();
        var root = transform;

        // Цвета лагеря — палитра фракции (в духе Kenshi: лагерь принадлежит фракции)
        Color tentA = Factions.ClothDark(_faction) * 0.9f;
        Color tentB = Factions.Accent(_faction) * 0.55f;

        // Палатки: 2-3 конуса-шатра вокруг центра
        int tents = Random.Range(2, 4);
        for (int i = 0; i < tents; i++)
        {
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float rad = Random.Range(2.5f, 5f);
            Vector3 pos = new Vector3(Mathf.Cos(ang) * rad, -0.05f, Mathf.Sin(ang) * rad);
            batch.Add(ProceduralMesh.TaperedCylinder(6, 1.5f, 0.05f, 2.1f, 1),
                ProceduralMesh.TRS(pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one),
                Random.value < 0.5f ? tentA : tentB);
        }

        // B-9: вышка-наблюдатель (4 столба, площадка, лестница; без коллайдера)
        BuildWatchtower(batch);

        // Знамёна фракции: 2-4 шеста с флагом у входа в лагерь (чем выше тир — тем больше)
        int bannerCount = 2 + _campTier / 3; // 2..4
        for (int i = 0; i < bannerCount; i++)
        {
            float ang = (150f + i * 60f) * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(ang) * 6.5f, 0f, Mathf.Sin(ang) * 6.5f);
            batch.Add(ProceduralMesh.TaperedCylinder(5, 0.07f, 0.05f, 3.6f, 1),
                ProceduralMesh.TRS(pos, Quaternion.identity, Vector3.one), WoodCol);
            batch.Add(ProceduralMesh.Prim(PrimitiveType.Cube),
                ProceduralMesh.TRS(pos + Vector3.up * 3.1f + new Vector3(0.35f, 0f, 0f),
                    Quaternion.Euler(0f, 0f, 0f), new Vector3(0.7f, 0.45f, 0.04f)),
                Factions.Accent(_faction));
        }

        // B-9: трофейные знамёна/черепа в цветах фракции (1-3 штуки, зависят от тира)
        int trophies = 1 + _campTier / 4; // 1..3
        for (int i = 0; i < trophies; i++)
        {
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float rad = Random.Range(3f, 6f);
            Vector3 pos = new Vector3(Mathf.Cos(ang) * rad, 0.1f, Mathf.Sin(ang) * rad);
            // Череп или знамёнышко: упрощённо — куб в цвете фракции
            batch.Add(ProceduralMesh.Prim(PrimitiveType.Cube),
                ProceduralMesh.TRS(pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * 0.3f),
                Factions.Accent(_faction) * 0.8f);
        }

        // Частокол: дуга кольев вокруг лагеря (с проходом)
        int stakes = Random.Range(10, 16);
        float startAng = Random.Range(0f, 360f);
        for (int i = 0; i < stakes; i++)
        {
            float ang = (startAng + i * (300f / stakes)) * Mathf.Deg2Rad;
            float rad = 6.5f + Random.Range(-0.4f, 0.4f);
            Vector3 pos = new Vector3(Mathf.Cos(ang) * rad, -0.2f, Mathf.Sin(ang) * rad);
            float h = Random.Range(1.8f, 2.5f);
            batch.Add(ProceduralMesh.TaperedCylinder(5, 0.10f, 0.06f, h, 1),
                ProceduralMesh.TRS(pos, Quaternion.Euler(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f)), Vector3.one),
                WoodCol, SurfaceCodes.Wood);
        }

        // T-008: ворота в проходе частокола (дуга 300° — проход 60°)
        // Ворота — два столба и перекладина,Separate GameObject для удаления при штурме
        float gateAng = startAng + (300f / stakes) * stakes * 0.5f; // середина прохода
        float gateRad = 6.5f;
        Vector3 gatePos = new Vector3(Mathf.Cos(gateAng) * gateRad, 0f, Mathf.Sin(gateAng) * gateRad);
        BuildGate(gatePos, gateAng * Mathf.Rad2Deg, batch);

        // Костёр: камни в круг + брёвна
        _firePos = transform.position;
        Torch.RegisterFire(_firePos); // B-19: костёр — источник огня, волки к нему не подходят
        for (int i = 0; i < 6; i++)
        {
            float ang = i / 6f * Mathf.PI * 2f;
            Vector3 pos = new Vector3(Mathf.Cos(ang) * 0.8f, 0f, Mathf.Sin(ang) * 0.8f);
            batch.Add(ProceduralMesh.Prim(PrimitiveType.Sphere),
                ProceduralMesh.TRS(pos, Quaternion.identity, Vector3.one * Random.Range(0.18f, 0.3f)),
                StoneCol, SurfaceCodes.Stone);
        }
        for (int i = 0; i < 3; i++)
        {
            float ang = Random.Range(0f, 360f);
            batch.Add(ProceduralMesh.TaperedCylinder(6, 0.09f, 0.07f, 1.1f, 1),
                ProceduralMesh.TRS(Vector3.zero, Quaternion.Euler(90f, ang, 0f), Vector3.one),
                WoodCol, SurfaceCodes.Wood);
        }

        // Ящики и бочки
        for (int i = 0; i < Random.Range(2, 5); i++)
        {
            float ang = Random.Range(0f, 360f);
            float rad = Random.Range(1.5f, 4f);
            Vector3 pos = new Vector3(Mathf.Cos(ang) * rad, 0.2f, Mathf.Sin(ang) * rad);
            batch.Add(ProceduralMesh.Prim(PrimitiveType.Cube),
                ProceduralMesh.TRS(pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.35f, 0.6f)),
                WoodCol, SurfaceCodes.Wood);
        }
        for (int i = 0; i < 2; i++)
        {
            float ang = Random.Range(0f, 360f);
            float rad = Random.Range(1.5f, 4f);
            Vector3 pos = new Vector3(Mathf.Cos(ang) * rad, 0.35f, Mathf.Sin(ang) * rad);
            batch.Add(ProceduralMesh.TaperedCylinder(8, 0.28f, 0.24f, 0.7f, 1),
                ProceduralMesh.TRS(pos, Quaternion.identity, Vector3.one),
                WoodCol * 0.8f, SurfaceCodes.Wood);
        }

        var mesh = batch.Build("CampMesh");
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial = Mat(Color.white);

        // Пламя: три HDR-эмиссивных конуса (bloom-свечение), мерцают в Update (M38)
        var flameMat = GameShaders.CreateEmissiveMaterial(new Color(0.8f, 0.4f, 0.14f), new Color(3.4f, 1.6f, 0.42f), 0.3f, 1f);
        var flameMesh = ProceduralMesh.TaperedCylinder(6, 0.22f, 0.02f, 0.7f, 1);
        for (int i = 0; i < 3; i++)
        {
            var fl = new GameObject("Flame");
            fl.transform.SetParent(root, false);
            fl.transform.localPosition = new Vector3(Random.Range(-0.15f, 0.15f), 0.1f, Random.Range(-0.15f, 0.15f));
            fl.AddComponent<MeshFilter>().sharedMesh = flameMesh;
            fl.AddComponent<MeshRenderer>().sharedMaterial = flameMat;
            _flames.Add(fl.transform);
        }

        // Тёплый свет костра
        var lightGo = new GameObject("FireLight");
        lightGo.transform.SetParent(root, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        _fireLight = lightGo.AddComponent<Light>();
        _fireLight.type = LightType.Point;
        _fireLight.color = new Color(1f, 0.6f, 0.25f);
        _fireLight.range = 14f;
        _fireLight.shadows = LightShadows.None;
    }

    /// <summary>B-9: вышка-наблюдатель — 4 столба, площадка, лестница (без коллайдера, чтобы игрок не застревал).</summary>
    private void BuildWatchtower(ProceduralMesh.Batch batch)
    {
        // Позиция вышки: 8-12 м от центра лагеря, случайный угол
        float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float rad = 8f + _campTier * 0.5f; // чем выше тир — тем дальше
        Vector3 basePos = new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);

        // 4 столба (уголки вышки)
        float towerHeight = 3.5f + _campTier * 0.3f;
        float pillarSpacing = 1.2f;
        for (int i = 0; i < 4; i++)
        {
            float px = basePos.x + (i % 2 == 0 ? -pillarSpacing : pillarSpacing) * 0.5f;
            float pz = basePos.z + (i < 2 ? -pillarSpacing : pillarSpacing) * 0.5f;
            batch.Add(ProceduralMesh.TaperedCylinder(5, 0.12f, 0.08f, towerHeight, 1),
                ProceduralMesh.TRS(new Vector3(px, towerHeight * 0.5f, pz), Quaternion.identity, Vector3.one),
                WoodCol, SurfaceCodes.Wood);
        }

        // Площадка наверху
        batch.Add(ProceduralMesh.Prim(PrimitiveType.Cube),
            ProceduralMesh.TRS(basePos + Vector3.up * towerHeight, Quaternion.identity, new Vector3(2.5f, 0.15f, 2.5f)),
            WoodCol, SurfaceCodes.Wood);

        // Лестница (упрощённо — наклонная доска)
        batch.Add(ProceduralMesh.Prim(PrimitiveType.Cube),
            ProceduralMesh.TRS(basePos + new Vector3(1.5f, towerHeight * 0.5f, 0f),
                Quaternion.Euler(0f, 0f, -30f), new Vector3(0.4f, towerHeight, 0.1f)),
            WoodCol, SurfaceCodes.Wood);
    }

    /// <summary>Центр лагеря (для CampSiege).</summary>
    public Vector3 Center => transform.position;

    /// <summary>Фракция лагеря (для CampSiege).</summary>
    public Faction Faction => _faction;

    /// <summary>T-008: ворота лагеря.</summary>
    public GameObject Gate => _gate;
    private GameObject _gate;

    /// <summary>T-008: построить ворота — два столба и перекладина, отдельный GameObject.</summary>
    private void BuildGate(Vector3 localPos, float yawDeg, ProceduralMesh.Batch batch)
    {
        // Ворота — отдельный GameObject (чтобы можно было уничтожить при штурме).
        // Позиция в МИРОВЫХ координатах: центр лагеря + локальное смещение.
        var gateGo = new GameObject("CampGate");
        Vector3 worldPos = transform.position + localPos;
        worldPos.y = transform.position.y; // высота как у лагеря
        gateGo.transform.position = worldPos;
        gateGo.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

        var gateBatch = new ProceduralMesh.Batch();
        // Два столба
        float pillarH = 2.5f;
        float pillarSpacing = 1.4f;
        gateBatch.Add(ProceduralMesh.TaperedCylinder(5, 0.15f, 0.10f, pillarH, 1),
            ProceduralMesh.TRS(new Vector3(-pillarSpacing * 0.5f, pillarH * 0.5f, 0f), Quaternion.identity, Vector3.one),
            WoodCol, SurfaceCodes.Wood);
        gateBatch.Add(ProceduralMesh.TaperedCylinder(5, 0.15f, 0.10f, pillarH, 1),
            ProceduralMesh.TRS(new Vector3(pillarSpacing * 0.5f, pillarH * 0.5f, 0f), Quaternion.identity, Vector3.one),
            WoodCol, SurfaceCodes.Wood);
        // Перекладина
        gateBatch.Add(ProceduralMesh.Prim(PrimitiveType.Cube),
            ProceduralMesh.TRS(new Vector3(0f, pillarH * 0.85f, 0f), Quaternion.identity, new Vector3(pillarSpacing, 0.2f, 0.15f)),
            WoodCol * 0.8f, SurfaceCodes.Wood);

        var mesh = gateBatch.Build("GateMesh");
        gateGo.AddComponent<MeshFilter>().sharedMesh = mesh;
        gateGo.AddComponent<MeshRenderer>().sharedMaterial = Mat(Color.white);

        _gate = gateGo;

        // Регистрируем ворота в CampSiege для штурма
        CampSiege.RegisterGate(this, gateGo);
    }

    private void OnDestroy()
    {
        Torch.UnregisterFire(_firePos);
        // T-008: сброс ворот при уничтожении лагеря
        if (_gate != null)
        {
            CampSiege.UnregisterGate(this);
            _gate = null;
        }
    }

    private void Update()
    {
        _t += Time.deltaTime;

        if (_fireLight != null)
        {
            // N-5: ночью огонь лагерей ярче и дальше светит
            float nightMul = DayNightCycle.IsNight ? 1.8f : 1f;
            _fireLight.intensity = (1.4f + Mathf.Sin(_t * 11f) * 0.3f + Random.Range(-0.1f, 0.1f)) * nightMul;
            _fireLight.range = DayNightCycle.IsNight ? 20f : 14f;
        }

        foreach (var fl in _flames)
        {
            float s = 1f + Mathf.Sin(_t * 13f + fl.localPosition.x * 7f) * 0.25f;
            fl.localScale = new Vector3(s, 1f + Mathf.Sin(_t * 17f) * 0.3f, s);
        }
    }

    /// <summary>B-54: отдых у костра лагеря 2+ тира — F в 3 м от костра, если фракция не враждебна и в 20 м нет врагов.</summary>
    public static bool TryRestAtCampfire(Vector3 heroPos)
    {
        // Найти ближайший лагерь 2+ тира в 3 м от героя
        BanditCamp.CampInfo nearest = default;
        float bestDist = 3f;
        foreach (var camp in _camps)
        {
            if (camp.tier < 2) continue;
            float d = Vector3.Distance(heroPos, camp.center);
            if (d < bestDist) { bestDist = d; nearest = camp; }
        }
        if (bestDist >= 3f) return false; // нет костра рядом

        // Проверка: фракция не враждебна
        if (Reputation.IsHostile(nearest.faction))
        {
            ControlsHint.Notice("Здесь не отдохнуть");
            return false;
        }

        // Проверка: в 20 м нет врагов (бандитов враждебной фракции)
        int enemies = 0;
        foreach (var b in Bandit.All)
        {
            if (b == null || b.IsDead || !b.Hostile) continue;
            if (b.CurrentFaction != nearest.faction) continue;
            float d = Vector3.Distance(heroPos, b.transform.position);
            if (d < 20f) enemies++;
        }
        if (enemies > 0)
        {
            ControlsHint.Notice("Здесь не отдохнуть");
            return false;
        }

        // Отдых: SkipToMorning, полное лечение, Wounds.CureAll(), сытость −20
        DayNightCycle.SkipToMorning();
        // Полное лечение: HP до максимума
        var player = GameObject.Find("Player");
        if (player != null)
        {
            var combat = player.GetComponent<SwordCombat>();
            if (combat != null) combat.RefillHealth();
        }
        Wounds.CureAll();
        Hunger.Restore(Hunger.Value - 20f); // M28: было Restore(-20f) — обнуляло сытость

        ControlsHint.Notice("Вы отдохнули у костра: время — утро, раны исцелены, сытость −20");
        Debug.Log("[CampRest] отдых у костра лагеря");
        return true;
    }
}