using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Города пустоши: процедурные поселения с площадью, колодцем, домами, стеной,
/// воротами, рынком и населением (нейтральные стражники, торговцы, горожане).
/// Позиции детерминированы сидом, строятся один раз при старте, попадают на миникарту.
/// Хост-спавн (SpawnDirector) обходит города стороной — внутри безопасно.
/// </summary>
public static class Cities
{
    public struct CityInfo
    {
        public string Name;
        public Vector3 Center;
        public float Radius;
    }

    private static readonly List<CityInfo> _cities = new List<CityInfo>();
    private static readonly Dictionary<Color, Material> _materials = new Dictionary<Color, Material>();

    public static IReadOnlyList<CityInfo> All => _cities;

    /// <summary>Точка внутри города (или в его буфере)?</summary>
    public static bool InAny(float x, float z, float pad = 0f)
    {
        foreach (var c in _cities)
        {
            float dx = x - c.Center.x, dz = z - c.Center.z;
            float r = c.Radius + pad;
            if (dx * dx + dz * dz < r * r) return true;
        }
        return false;
    }

    private static Material Mat(Color c)
    {
        if (!_materials.TryGetValue(c, out var m))
        {
            m = GameShaders.CreateMaterial(c);
            _materials[c] = m;
        }
        return m;
    }

    /// <summary>Строит 3 города вокруг точки появления (детерминированно от сида мира).</summary>
    public static void BuildAll(WorldGenerator world, int worldSeed)
    {
        _cities.Clear();
        var rng = new System.Random(worldSeed ^ 0x5EED5EED);

        (string name, float angle, float dist)[] sites =
        {
            ("Каменный Брод", 18f, 170f),
            ("Соляной Путь", 138f, 260f),
            ("Красные Врата", 246f, 240f),
        };

        foreach (var site in sites)
        {
            if (!FindFlatSpot(world, site.angle, site.dist, rng, out Vector3 center)) continue;
            BuildCity(world, center, site.name, rng);
        }

        Debug.Log($"[City] городов построено: {_cities.Count} ({string.Join("; ", _cities.ConvertAll(c => $"{c.Name} @ {c.Center.x:F0},{c.Center.z:F0}"))})");
    }

    /// <summary>Ищет ровную площадку рядом с заданным направлением и дистанцией.</summary>
    private static bool FindFlatSpot(WorldGenerator world, float angleDeg, float distance, System.Random rng, out Vector3 center)
    {
        center = Vector3.zero;
        float bestScore = float.MaxValue;
        Vector3 bestCenter = Vector3.zero;
        bool foundBest = false;

        for (int attempt = 0; attempt < 150; attempt++)
        {
            // разброс шире: и по углу (±60°), и по дистанции (0.6..1.4)
            float ang = (angleDeg + (float)rng.NextDouble() * 120f - 60f) * Mathf.Deg2Rad;
            float dist = distance * (float)(0.6 + rng.NextDouble() * 0.8);
            float x = Mathf.Cos(ang) * dist;
            float z = Mathf.Sin(ang) * dist;

            // M28: города не строятся в Долине новичка — она остаётся тихим стартовым биомом
            if (BiomeMap.InStarterValley(x, z, 30f)) continue;

            // суммарный уклон по кольцу города — чем меньше, тем лучше площадка
            float slopeSum = 0f;
            bool water = false;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                float px = x + Mathf.Cos(a) * 13f;
                float pz = z + Mathf.Sin(a) * 13f;
                slopeSum += world.GetSlope(px, pz, 2f);
                if (world.GetHeight(px, pz) < world.WaterLevel + 0.9f) water = true;
            }
            if (water) continue;

            bool busy = InAny(x, z, 40f);
            if (!busy)
                foreach (var camp in BanditCamp.Camps)
                    if ((camp.center - new Vector3(x, 0f, z)).magnitude < 70f) { busy = true; break; }
            if (busy) continue;

            if (slopeSum < bestScore)
            {
                bestScore = slopeSum;
                bestCenter = new Vector3(x, world.GetHeight(x, z), z);
                foundBest = true;
            }

            // идеальная площадка — средний уклон по кольцу ниже 0.2
            if (slopeSum / 8f < 0.2f) break;
        }

        if (!foundBest) return false;
        center = bestCenter;
        return true;
    }

    private static void BuildCity(WorldGenerator world, Vector3 center, string name, System.Random rng)
    {
        const float radius = 14f;
        _cities.Add(new CityInfo { Name = name, Center = center, Radius = radius + 4f });

        var root = new GameObject($"City_{name}");
        root.transform.position = center;

        var batch = new ProceduralMesh.Batch();
        var solidBatch = new ProceduralMesh.Batch(); // только стены и дома — они с коллайдером
        var windowBatch = new ProceduralMesh.Batch(); // M38: светящиеся окна (Emissive, bloom ночью)
        var cube = ProceduralMesh.Prim(PrimitiveType.Cube);

        Color stone = new Color(0.52f, 0.50f, 0.46f);
        Color stoneDark = new Color(0.40f, 0.38f, 0.35f);
        Color wood = new Color(0.42f, 0.29f, 0.16f);
        Color plaster = new Color(0.68f, 0.62f, 0.50f);
        Color roofCol = new Color(0.62f, 0.52f, 0.30f);
        Color cloth = new Color(0.62f, 0.20f, 0.16f);

        void Part(Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, Color color, bool solid = false, float surface = SurfaceCodes.Flat)
        {
            var trs = ProceduralMesh.TRS(pos, rot, scale);
            batch.Add(mesh, trs, color, surface);
            if (solid) solidBatch.Add(mesh, trs, color, surface);
        }

        // --- площадь: каменный круг ---
        var disk = ProceduralMesh.TaperedCylinder(28, radius * 0.72f, radius * 0.72f, 0.22f, 1);
        Part(disk, new Vector3(0f, 0.02f, 0f), Quaternion.identity, Vector3.one, stone, surface: SurfaceCodes.Stone);

        // --- колодец в центре ---
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f;
            Part(cube, new Vector3(Mathf.Cos(a) * 1.15f, 0.34f, Mathf.Sin(a) * 1.15f),
                Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), new Vector3(0.55f, 0.5f, 0.3f), stoneDark, surface: SurfaceCodes.Stone);
        }
        for (int i = 0; i < 4; i++)
        {
            float a = (i * 90f + 45f) * Mathf.Deg2Rad;
            Part(cube, new Vector3(Mathf.Cos(a) * 1.3f, 1.2f, Mathf.Sin(a) * 1.3f),
                Quaternion.identity, new Vector3(0.14f, 2.4f, 0.14f), wood, surface: SurfaceCodes.Wood);
        }
        Part(ProceduralMesh.TaperedCylinder(4, 1.9f, 0.05f, 0.9f, 1),
            new Vector3(0f, 2.5f, 0f), Quaternion.Euler(0f, 45f, 0f), Vector3.one, cloth * 0.8f);

        // --- дома вокруг площади ---
        int houses = 5;
        for (int i = 0; i < houses; i++)
        {
            float a = (i * (360f / houses) + 20f + (float)rng.NextDouble() * 12f) * Mathf.Deg2Rad;
            float r = 8.5f + (float)rng.NextDouble() * 1.5f;
            Vector3 pos = new Vector3(Mathf.Cos(a) * r, 0.1f, Mathf.Sin(a) * r);
            Quaternion rot = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);

            float w = 3.6f + (float)rng.NextDouble() * 1.2f;
            float h = 2.6f + (float)rng.NextDouble() * 0.8f;
            float d = 3.2f + (float)rng.NextDouble() * 1.0f;
            Color wall = rng.NextDouble() < 0.5 ? plaster : plaster * 0.85f;

            Part(cube, pos + new Vector3(0f, h * 0.5f, 0f), rot, new Vector3(w, h, d), wall, true, SurfaceCodes.Plaster);
            // крыша-пирамида
            Part(ProceduralMesh.TaperedCylinder(4, Mathf.Max(w, d) * 0.78f, 0.05f, 1.1f, 1),
                pos + new Vector3(0f, h, 0f), rot * Quaternion.Euler(0f, 45f, 0f), Vector3.one, roofCol, surface: SurfaceCodes.Roof);
            // дверь и окна смотрят к площади
            Vector3 doorDir = (center - (center + pos)).normalized; // к центру
            Part(cube, pos + doorDir * (d * 0.5f + 0.03f) + new Vector3(0f, 0.75f, 0f), rot,
                new Vector3(0.9f, 1.5f, 0.08f), stoneDark, surface: SurfaceCodes.Wood);
            Part(cube, pos + doorDir * (d * 0.5f + 0.03f) + new Vector3(1.1f, 1.6f, 0f), rot,
                new Vector3(0.7f, 0.5f, 0.08f), stoneDark, surface: SurfaceCodes.Wood);

            // M38: два тёплых светящихся окна по бокам двери (ночью дают bloom-свечение)
            Vector3 right = rot * Vector3.right;
            Vector3 winOffset = pos + doorDir * (d * 0.5f + 0.045f) + Vector3.up * 1.68f;
            Color winCol = rng.NextDouble() < 0.25 ? new Color(1f, 0.78f, 0.52f) : new Color(1f, 0.88f, 0.66f);
            windowBatch.Add(cube, ProceduralMesh.TRS(winOffset + right * (w * 0.30f), rot, new Vector3(0.58f, 0.52f, 0.06f)), winCol);
            windowBatch.Add(cube, ProceduralMesh.TRS(winOffset - right * (w * 0.30f), rot, new Vector3(0.58f, 0.52f, 0.06f)), winCol * 0.9f);
        }

        // --- стена с воротами ---
        int segments = 20;
        for (int i = 0; i < segments; i++)
        {
            float a0 = i * 360f / segments;
            // проём под ворота с юга (угол 270°): два сегмента пропускаем
            if (Mathf.Abs(Mathf.DeltaAngle(a0, 270f)) < 18f) continue;

            float a = a0 * Mathf.Deg2Rad;
            float r = radius;
            Vector3 pos = new Vector3(Mathf.Cos(a) * r, 0.1f, Mathf.Sin(a) * r);
            float len = 2f * Mathf.PI * radius / segments + 0.2f;

            Part(cube, pos + new Vector3(0f, 1.1f, 0f),
                Quaternion.Euler(0f, -a0 + 90f, 0f), new Vector3(len, 2.2f, 0.5f), stone * 0.9f, true, SurfaceCodes.Stone);
            // зубцы
            Part(cube, pos + new Vector3(0f, 2.35f, 0f),
                Quaternion.Euler(0f, -a0 + 90f, 0f), new Vector3(len * 0.45f, 0.5f, 0.5f), stoneDark, true, SurfaceCodes.Stone);
        }

        // ворота: две башни и перекладина
        for (int side = -1; side <= 1; side += 2)
        {
            Part(cube, new Vector3(side * 2.2f, 2.0f, -radius), Quaternion.identity,
                new Vector3(1.6f, 4.0f, 1.6f), stoneDark, true, SurfaceCodes.Stone);
        }
        Part(cube, new Vector3(0f, 4.1f, -radius), Quaternion.identity, new Vector3(5.6f, 0.7f, 0.7f), wood, true, SurfaceCodes.Wood);

        // --- рынок: три навеса ---
        for (int i = 0; i < 3; i++)
        {
            float a = (200f + i * 45f) * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(a) * 5.4f, 0.1f, Mathf.Sin(a) * 5.4f);
            for (int p = 0; p < 4; p++)
            {
                float px = (p % 2 == 0 ? -0.9f : 0.9f);
                float pz = (p < 2 ? -0.7f : 0.7f);
                Part(cube, pos + new Vector3(px, 1.1f, pz), Quaternion.identity,
                    new Vector3(0.1f, 2.2f, 0.1f), wood, surface: SurfaceCodes.Wood);
            }
            Part(cube, pos + new Vector3(0f, 2.25f, 0f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f),
                new Vector3(2.4f, 0.12f, 1.9f), i == 0 ? cloth : (i == 1 ? new Color(0.24f, 0.36f, 0.22f) : plaster * 0.9f));
            Part(cube, pos + new Vector3(0f, 0.75f, 0f), Quaternion.identity, new Vector3(1.6f, 0.1f, 1.0f), wood, surface: SurfaceCodes.Wood);
        }

        // --- кузнечная зона: наковальня у оружейника, верстак у бронника ---
        for (int i = 0; i < 2; i++)
        {
            float angDeg = i == 0 ? 245f : 290f;
            var kind = i == 0 ? CraftingStationKind.Anvil : CraftingStationKind.Workbench;
            float a = angDeg * Mathf.Deg2Rad;
            float sx = center.x + Mathf.Cos(a) * 3.6f;
            float sz = center.z + Mathf.Sin(a) * 3.6f;
            CraftingStation.Build(new Vector3(sx, world.GetHeight(sx, sz), sz),
                Quaternion.Euler(0f, -angDeg + 90f, 0f), kind);
        }

        // --- знамёна у ворот ---
        for (int side = -1; side <= 1; side += 2)
        {
            Part(cube, new Vector3(side * 6.5f, 2.6f, -radius - 0.6f), Quaternion.identity,
                new Vector3(0.12f, 5.2f, 0.12f), wood);
            Part(cube, new Vector3(side * 6.5f + 0.55f, 4.6f, -radius - 0.6f), Quaternion.identity,
                new Vector3(1.1f, 0.7f, 0.05f), cloth);
        }

        // Фонари: тёплый свет у ворот и на площади, чтобы город было видно ночью
        for (int side = -1; side <= 1; side += 2)
        {
            var lantern = new GameObject("GateLantern");
            lantern.transform.SetParent(root.transform, false);
            lantern.transform.localPosition = new Vector3(side * 4.2f, 2.6f, -radius + 0.4f);
            var lamp = lantern.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.72f, 0.38f);
            lamp.range = 13f;
            lamp.intensity = 1.1f;
            lamp.shadows = LightShadows.None;
        }

        var plazaLight = new GameObject("PlazaLantern");
        plazaLight.transform.SetParent(root.transform, false);
        plazaLight.transform.localPosition = new Vector3(0f, 3.2f, 0f);
        var plazaLamp = plazaLight.AddComponent<Light>();
        plazaLamp.type = LightType.Point;
        plazaLamp.color = new Color(1f, 0.78f, 0.45f);
        plazaLamp.range = 18f;
        plazaLamp.intensity = 0.8f;
        plazaLamp.shadows = LightShadows.None;

        // Светящиеся лампы: шейдер мира не поддерживает точечные источники,
        // поэтому ночью город видно по emissive-плашкам (unlit)
        var lampBatch = new ProceduralMesh.Batch();
        var lampSphere = ProceduralMesh.Prim(PrimitiveType.Sphere);
        for (int side = -1; side <= 1; side += 2)
            lampBatch.Add(lampSphere, ProceduralMesh.TRS(new Vector3(side * 4.2f, 3.6f, -radius + 0.4f),
                Quaternion.identity, Vector3.one * 0.5f), new Color(1f, 0.86f, 0.52f));
        lampBatch.Add(lampSphere, ProceduralMesh.TRS(new Vector3(0f, 3.5f, 0f),
            Quaternion.identity, Vector3.one * 0.6f), new Color(1f, 0.86f, 0.52f));

        var lampGo = new GameObject("CityLamps");
        lampGo.transform.SetParent(root.transform, false);
        lampGo.AddComponent<MeshFilter>().sharedMesh = lampBatch.Build("CityLamps");
        // M38: фонари — HDR-эмиссия ночью (bloom-ореол), днём тёплые стеклянные шары
        lampGo.AddComponent<MeshRenderer>().sharedMaterial =
            GameShaders.CreateEmissiveMaterial(new Color(0.55f, 0.47f, 0.32f), new Color(3.2f, 2.1f, 0.95f), 0.05f);

        // M38: светящиеся окна домов
        var windowGo = new GameObject("CityWindows");
        windowGo.transform.SetParent(root.transform, false);
        windowGo.AddComponent<MeshFilter>().sharedMesh = windowBatch.Build("CityWindows");
        windowGo.AddComponent<MeshRenderer>().sharedMaterial =
            GameShaders.CreateEmissiveMaterial(new Color(0.12f, 0.12f, 0.14f), new Color(2.8f, 1.75f, 0.70f), 0.06f);

        var mesh = batch.Build("CityMesh");
        root.AddComponent<MeshFilter>().sharedMesh = mesh;
        root.AddComponent<MeshRenderer>().sharedMaterial = Mat(Color.white);

        // Коллизия только на стены и дома: площадь, колодец и рынок — проходимые,
        // иначе игрок застревает между мелкими деталями.
        root.AddComponent<MeshCollider>().sharedMesh = solidBatch.Build("CityCollider");

        var watch = root.AddComponent<CityWatch>();
        watch.CityName = name;
        watch.Radius = radius + 12f;
        SpawnPopulation(root.transform, center, watch);
        AddGateSign(root.transform, name);
    }

    /// <summary>Табличка с названием города у ворот (доска + текст).</summary>
    private static void AddGateSign(Transform root, string name)
    {
        var sign = new GameObject("GateSign");
        sign.transform.SetParent(root, false);
        sign.transform.localPosition = new Vector3(-7.5f, 0f, -14.6f);
        // без разворота: тексты ставим с двух сторон доски, чтобы читались с любой стороны

        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(pole.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(pole.GetComponent<MeshFilter>().sharedMesh);
        pole.GetComponent<MeshRenderer>().sharedMaterial = Mat(new Color(0.36f, 0.24f, 0.14f));
        pole.transform.SetParent(sign.transform, false);
        pole.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        pole.transform.localScale = new Vector3(0.16f, 1.5f, 0.16f);

        var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(board.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(board.GetComponent<MeshFilter>().sharedMesh);
        board.GetComponent<MeshRenderer>().sharedMaterial = Mat(new Color(0.55f, 0.42f, 0.24f));
        board.transform.SetParent(sign.transform, false);
        board.transform.localPosition = new Vector3(0f, 3.05f, 0f);
        board.transform.localScale = new Vector3(3.6f, 0.9f, 0.12f);

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // Два текста по сторонам доски: с юга и с севера — оба читаются
        for (int side = -1; side <= 1; side += 2)
        {
            var textGo = new GameObject(side < 0 ? "SignTextSouth" : "SignTextNorth");
            textGo.transform.SetParent(sign.transform, false);
            textGo.transform.localPosition = new Vector3(0f, 3.05f, -0.12f * side);
            textGo.transform.localRotation = side < 0 ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            var tm = textGo.AddComponent<TextMesh>();
            tm.text = name;
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = 0.055f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.12f, 0.09f, 0.06f);
            var tr = textGo.GetComponent<MeshRenderer>();
            if (font != null) tr.sharedMaterial = font.material;
        }
    }

    /// <summary>Население города: стража, торговцы, горожане — все нейтральные.</summary>
    private static void SpawnPopulation(Transform root, Vector3 center, CityWatch watch)
    {
        // стража у ворот и на площади (M43: 2 стражника на город вместо 3 — NPC реже)
        for (int i = 0; i < 2; i++)
        {
            float a = (30f + i * 120f) * Mathf.Deg2Rad;
            var go = new GameObject("CityGuard");
            go.transform.position = center + new Vector3(Mathf.Cos(a) * 10f, 0.1f, Mathf.Sin(a) * 10f);
            Bandit.ForceNextFaction(Faction.Neutral);
            Bandit.ForceNextLevel(4 + i);
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHostile(false);
            bandit.SetHome(center, 18f);
            watch.Register(bandit);
        }

        // торговцы: общий, оружие, броня
        Trader.TraderType[] types = { Trader.TraderType.General, Trader.TraderType.Weapon, Trader.TraderType.Armor };
        for (int i = 0; i < types.Length; i++)
        {
            float a = (200f + i * 45f) * Mathf.Deg2Rad;
            var go = new GameObject("CityTrader");
            go.transform.position = center + new Vector3(Mathf.Cos(a) * 5.4f, 0.1f, Mathf.Sin(a) * 5.4f);
            go.AddComponent<Trader>().Init(types[i], Faction.Neutral);
        }

        // горожане (M43: 2 горожанина на город вместо 3)
        for (int i = 0; i < 2; i++)
        {
            float a = (60f + i * 100f) * Mathf.Deg2Rad;
            var go = new GameObject("Citizen");
            go.transform.position = center + new Vector3(Mathf.Cos(a) * 7f, 0.1f, Mathf.Sin(a) * 7f);
            Bandit.ForceNextFaction(Faction.Neutral);
            Bandit.ForceNextLevel(1);
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHostile(false);
            bandit.SetHome(center, 12f);
        }

        // Тренировочный манекен у площади: безопасно качать меч и силу (Agent A)
        var dummyPos = center + new Vector3(4.2f, 0f, -2.6f);
        if (WorldGenerator.Instance != null)
            dummyPos.y = WorldGenerator.Instance.GetHeight(dummyPos.x, dummyPos.z) + 0.02f;
        TrainingDummy.Build(dummyPos);
    }
}
