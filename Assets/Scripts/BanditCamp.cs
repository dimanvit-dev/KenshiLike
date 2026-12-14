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
        SpawnForge(center, world);                 // наковальня и верстак в лагере
        SpawnBoss(center, world, tier, faction); // N-1: главарь лагеря
        SpawnArchers(center, world, tier, faction); // B-8: 1-2 лучника на лагерь
        SpawnLootChest(center, world, tier, faction); // B-9: сундук с лутом
        Prisoners.BuildCage(center, world, tier, faction); // B-15: пленные в клетке (тиры 2+)
        PatrolManager.AddCamp(center, faction);    // N-2: патруль фракции
        RaidManager.Ensure();                      // B-16: налёты лагерей (лагеря 2+ тира)
        _camps.Add(new CampInfo { center = center, faction = faction, tier = tier }); // B-4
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

    /// <summary>N-1: главарь лагеря — крупнее (x1.3), уровень tier+3, HP x1.5, редкий дроп.</summary>
    private static void SpawnBoss(Vector3 center, WorldGenerator world, int tier, Faction faction)
    {
        if (world == null) return;
        float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float x = center.x + Mathf.Cos(ang) * 3f;
        float z = center.z + Mathf.Sin(ang) * 3f;
        var go = new GameObject("Boss");
        go.transform.position = new Vector3(x, world.GetHeight(x, z), z);
        go.transform.localScale = Vector3.one * 1.3f;
        Bandit.ForceNextLevel(Mathf.Clamp(tier + 3, 1, 10));
        Bandit.ForceNextFaction(faction);
        Bandit.ForceNextBoss();
        go.AddComponent<Bandit>();
        go.GetComponent<Bandit>().SetHome(center, 18f);
    }

    /// <summary>B-8: 1-2 лучника на лагерь (уровень как у остальных в этом лагере).</summary>
    private static void SpawnArchers(Vector3 center, WorldGenerator world, int tier, Faction faction)
    {
        if (world == null) return;

        // 1-2 лучника на лагерь
        int archerCount = Random.Range(1, 3); // 1..2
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
        Vector3 pos = new Vector3(center.x + Mathf.Cos(ang) * rad, world.GetHeight(center.x, center.z) + 0.3f,
                                   center.z + Mathf.Sin(ang) * rad);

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

    /// <summary>B-4: держать у лагеря минимум 3 живых бандита; вызывается раз в 90 с.</summary>
    public static void RespawnTick(WorldGenerator world)
    {
        if (_camps.Count == 0 || world == null) return;
        var all = FindObjectsOfType<Bandit>();
        foreach (var camp in _camps)
        {
            int alive = 0;
            foreach (var b in all)
            {
                if (b.IsDead) continue;
                if ((b.Home - camp.center).magnitude < 16f && b.CurrentFaction == camp.faction) alive++;
            }
            if (alive >= 3) continue;

            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float rad = Random.Range(4f, 10f);
            float px = camp.center.x + Mathf.Cos(ang) * rad;
            float pz = camp.center.z + Mathf.Sin(ang) * rad;
            var go = new GameObject("Bandit");
            go.transform.position = new Vector3(px, world.GetHeight(px, pz), pz);
            go.transform.localScale = Vector3.one * Random.Range(0.95f, 1.1f);
            Bandit.ForceNextLevel(Mathf.Clamp(camp.tier + Random.Range(0, 3), 1, 10));
            Bandit.ForceNextFaction(camp.faction);
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHome(camp.center, 14f);

            // B-8: 20-30% респавнящихся бандитов — лучники
            if (Random.value < 0.25f)
                bandit.SetArcher(true);

            Debug.Log($"[Camp] лагерь {Factions.Russian(camp.faction)}: бандитов живо {alive + 1}");
        }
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

        // Пламя: три неосвещаемых конуса, мерцают в Update
        var flameMat = GameShaders.CreateUnlitMaterial(FlameCol);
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

    private void OnDestroy()
    {
        Torch.UnregisterFire(_firePos);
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
}