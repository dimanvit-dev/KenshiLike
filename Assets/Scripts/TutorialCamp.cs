using UnityEngine;

/// <summary>
/// M28: «Школа новичка» в Долине новичка (рядом с точкой спавна, z ≈ +20).
/// Ставит процедурный лагерь: вывеска, палатки, знамёна, костёр с отдыхом до утра (F),
/// три тренировочных манекена, наставник (E — советы и прогресс обучения) и торговец
/// припасами (F — купить еду и бинты). Площадка вокруг расчищена от деревьев/камней.
/// </summary>
public static class TutorialCamp
{
    public const float CenterX = 0f;
    public const float CenterZ = 20f;
    public const float ClearingRadius = 14f;
    public const float FireX = 0f;
    public const float FireZ = 21.6f;
    public const float TraderX = 5.6f;
    public const float TraderZ = 22.4f;
    public const float MentorX = -2.6f;
    public const float MentorZ = 22.4f;

    public static bool Built { get; private set; }
    public static Vector3 Center { get; private set; }
    public static Vector3 FirePos { get; private set; }
    public static int DummyCount { get; private set; }
    public static bool HasMentor { get; private set; }
    public static bool HasTrader { get; private set; }

    /// <summary>Точка внутри расчищенной площадки школы (здесь не растут деревья/камни)?</summary>
    public static bool InClearing(float x, float z, float pad = 2f)
    {
        float dx = x - CenterX, dz = z - CenterZ;
        float r = ClearingRadius + pad;
        return dx * dx + dz * dz < r * r;
    }

    public static void Build(WorldGenerator world)
    {
        if (Built || world == null) return;
        Built = true;

        float cx = CenterX, cz = CenterZ;
        Center = new Vector3(cx, world.GetHeight(cx, cz), cz);
        FirePos = new Vector3(FireX, world.GetHeight(FireX, FireZ), FireZ);

        var root = new GameObject("TutorialCamp");
        root.transform.position = Center;

        float Gy(float lx, float lz) => world.GetHeight(cx + lx, cz + lz) - Center.y;

        var batch = new ProceduralMesh.Batch();
        var cube = ProceduralMesh.Prim(PrimitiveType.Cube);
        Color wood = new Color(0.42f, 0.29f, 0.16f);
        Color woodDark = new Color(0.30f, 0.21f, 0.12f);
        Color canvas = new Color(0.74f, 0.68f, 0.52f);
        Color canvasShade = new Color(0.60f, 0.54f, 0.40f);
        Color bannerGreen = new Color(0.22f, 0.44f, 0.26f);
        Color clothRed = new Color(0.58f, 0.24f, 0.18f);
        Color stone = new Color(0.48f, 0.46f, 0.42f);

        void Part(Mesh mesh, float lx, float lz, float dy, Vector3 scale, Color col, float yaw = 0f, float surf = SurfaceCodes.Flat)
        {
            batch.Add(mesh, ProceduralMesh.TRS(new Vector3(lx, Gy(lx, lz) + dy, lz), Quaternion.Euler(0f, yaw, 0f), scale), col, surf);
        }

        // --- Входная вывеска «ШКОЛА НОВИЧКА» (юг лагеря, лицом к точке старта) ---
        float signZ = -8.2f;
        Part(cube, -1.7f, signZ, 1.45f, new Vector3(0.18f, 2.9f, 0.18f), woodDark, 0f, SurfaceCodes.Wood);
        Part(cube, 1.7f, signZ, 1.45f, new Vector3(0.18f, 2.9f, 0.18f), woodDark, 0f, SurfaceCodes.Wood);
        Part(cube, 0f, signZ, 2.9f, new Vector3(3.9f, 0.95f, 0.14f), new Color(0.55f, 0.42f, 0.24f), 0f, SurfaceCodes.Wood);

        // --- Палатки ---
        void Tent(float tx, float tz, float yaw)
        {
            Part(cube, tx, tz, 0.78f, new Vector3(2.9f, 1.55f, 2.3f), canvasShade, yaw);
            Part(ProceduralMesh.TaperedCylinder(4, 2.3f, 0.05f, 1.05f, 1), tx, tz, 1.55f, Vector3.one, canvas, yaw + 45f, SurfaceCodes.Flat);
            // колышки по углам
            Part(cube, tx - 1.6f, tz - 1.3f, 0.5f, new Vector3(0.09f, 1.0f, 0.09f), woodDark, 0f, SurfaceCodes.Wood);
            Part(cube, tx + 1.6f, tz + 1.3f, 0.5f, new Vector3(0.09f, 1.0f, 0.09f), woodDark, 0f, SurfaceCodes.Wood);
        }
        Tent(-7.2f, 3.4f, 8f);
        Tent(7.4f, 4.2f, -6f);

        // --- Знамёна у входа ---
        void Banner(float bx, float bz, Color col)
        {
            Part(cube, bx, bz, 2.3f, new Vector3(0.14f, 4.6f, 0.14f), woodDark, 0f, SurfaceCodes.Wood);
            Part(cube, bx + 0.66f, bz, 3.65f, new Vector3(1.2f, 0.72f, 0.05f), col, 0f, SurfaceCodes.Flat);
            Part(cube, bx + 0.66f, bz, 2.95f, new Vector3(1.05f, 0.5f, 0.05f), col * 0.85f, 0f, SurfaceCodes.Flat);
        }
        Banner(-6.6f, -3.2f, bannerGreen);
        Banner(6.6f, -3.2f, bannerGreen);

        // --- Лавка торговца: стол, навес, ящики ---
        float sx = 5.6f, sz = 2.4f;
        for (int i = 0; i < 4; i++)
        {
            float px = sx + (i % 2 == 0 ? -1.0f : 1.0f);
            float pz = sz + (i < 2 ? -0.8f : 0.8f);
            Part(cube, px, pz, 1.05f, new Vector3(0.09f, 2.1f, 0.09f), wood, 0f, SurfaceCodes.Wood);
        }
        Part(cube, sx, sz, 2.15f, new Vector3(2.5f, 0.1f, 1.95f), clothRed, 0f, SurfaceCodes.Flat);
        Part(cube, sx, sz, 0.86f, new Vector3(1.8f, 0.12f, 0.85f), wood, 0f, SurfaceCodes.Wood);
        Part(cube, sx - 0.75f, sz, 0.42f, new Vector3(0.12f, 0.84f, 0.12f), woodDark, 0f, SurfaceCodes.Wood);
        Part(cube, sx + 0.75f, sz, 0.42f, new Vector3(0.12f, 0.84f, 0.12f), woodDark, 0f, SurfaceCodes.Wood);
        // ящики у палатки
        Part(cube, -4.9f, 4.3f, 0.35f, new Vector3(0.7f, 0.7f, 0.7f), wood, 12f, SurfaceCodes.Wood);
        Part(cube, -4.3f, 4.6f, 0.25f, new Vector3(0.5f, 0.5f, 0.5f), woodDark, -8f, SurfaceCodes.Wood);
        Part(ProceduralMesh.TaperedCylinder(10, 0.34f, 0.34f, 0.9f, 1), 4.9f, 4.6f, 0.45f, Vector3.one, woodDark, 0f, SurfaceCodes.Wood);

        // --- Костёр (камни, брёвна, пламя) ---
        float fx = FireX - cx, fz = FireZ - cz;
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f;
            Part(cube, fx + Mathf.Cos(a) * 0.85f, fz + Mathf.Sin(a) * 0.85f, 0.11f,
                new Vector3(0.28f, 0.22f, 0.24f), stone * (0.9f + 0.05f * (i % 3)), a * Mathf.Rad2Deg, SurfaceCodes.Stone);
        }
        Part(cube, fx, fz, 0.14f, new Vector3(1.05f, 0.15f, 0.17f), woodDark, 15f, SurfaceCodes.Wood);
        Part(cube, fx, fz, 0.15f, new Vector3(1.05f, 0.15f, 0.17f), woodDark, 75f, SurfaceCodes.Wood);
        Part(cube, fx, fz, 0.16f, new Vector3(1.05f, 0.15f, 0.17f), woodDark, 135f, SurfaceCodes.Wood);
        var flame = ProceduralMesh.TaperedCylinder(5, 0.24f, 0.02f, 0.8f, 2);
        // M38: пламя костра — отдельный HDR-эмиссивный меш (bloom-свечение)
        var flameBatch = new ProceduralMesh.Batch();
        flameBatch.Add(flame, ProceduralMesh.TRS(new Vector3(fx, Gy(fx, fz) + 0.55f, fz), Quaternion.identity, Vector3.one), new Color(1f, 0.84f, 0.55f));
        flameBatch.Add(flame, ProceduralMesh.TRS(new Vector3(fx + 0.12f, Gy(fx + 0.12f, fz - 0.08f) + 0.48f, fz - 0.08f), Quaternion.identity, new Vector3(0.7f, 0.8f, 0.7f)), new Color(1f, 0.9f, 0.65f));
        flameBatch.Add(flame, ProceduralMesh.TRS(new Vector3(fx - 0.10f, Gy(fx - 0.10f, fz + 0.10f) + 0.44f, fz + 0.10f), Quaternion.identity, new Vector3(0.6f, 0.7f, 0.6f)), new Color(1f, 0.82f, 0.5f));

        var mesh = batch.Build("TutorialCampMesh");
        root.AddComponent<MeshFilter>().sharedMesh = mesh;
        root.AddComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(Color.white);

        var flameGo = new GameObject("TutorialCampFlames");
        flameGo.transform.SetParent(root.transform, false);
        flameGo.AddComponent<MeshFilter>().sharedMesh = flameBatch.Build("TutorialCampFlames");
        flameGo.AddComponent<MeshRenderer>().sharedMaterial =
            GameShaders.CreateEmissiveMaterial(new Color(0.8f, 0.4f, 0.14f), new Color(3.1f, 1.55f, 0.4f), 0.28f, 1f);

        // Вывеска: текст с двух сторон доски (как у ворот городов)
        var signGo = new GameObject("TrainingSign");
        signGo.transform.SetParent(root.transform, false);
        signGo.transform.localPosition = new Vector3(0f, Gy(0f, signZ), signZ);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        for (int side = -1; side <= 1; side += 2)
        {
            var textGo = new GameObject(side < 0 ? "SignTextSouth" : "SignTextNorth");
            textGo.transform.SetParent(signGo.transform, false);
            textGo.transform.localPosition = new Vector3(0f, 2.9f, -0.10f * side);
            textGo.transform.localRotation = side < 0 ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            var tm = textGo.AddComponent<TextMesh>();
            tm.text = "ШКОЛА НОВИЧКА\nДолина новичка";
            tm.font = font;
            tm.fontSize = 48;
            tm.characterSize = 0.045f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.12f, 0.09f, 0.06f);
            var tr = textGo.GetComponent<MeshRenderer>();
            if (font != null) tr.sharedMaterial = font.material;
        }

        // --- Три тренировочных манекена перед лагерем ---
        DummyCount = 0;
        Vector3[] dummyOffsets =
        {
            new Vector3(-4f, 0f, -4.4f),
            new Vector3(0f, 0f, -5.8f),
            new Vector3(4f, 0f, -4.4f),
        };
        foreach (var off in dummyOffsets)
        {
            float px = cx + off.x, pz = cz + off.z;
            Vector3 pos = new Vector3(px, world.GetHeight(px, pz) + 0.02f, pz);
            TrainingDummy.Build(pos);
            DummyCount++;
        }

        // --- Костёр: свет и отдых до утра (F в 3 м) ---
        var fireGo = new GameObject("TutorialCampfire");
        fireGo.transform.SetParent(root.transform, false);
        fireGo.transform.position = FirePos;
        fireGo.AddComponent<TutorialCampfire>();

        // --- Наставник (E — советы и прогресс обучения) ---
        float mx = MentorX, mz = MentorZ;
        var mentorGo = new GameObject("TutorialMentor");
        mentorGo.transform.position = new Vector3(mx, world.GetHeight(mx, mz), mz);
        Bandit.ForceNextFaction(Faction.Neutral);
        Bandit.ForceNextLevel(1);
        var mentor = mentorGo.AddComponent<Bandit>();
        mentor.SetHostile(false);
        mentor.SetHome(Center, 6f);
        mentorGo.AddComponent<TutorialMentor>();
        HasMentor = true;

        // --- Торговец припасами (F в 4 м — купить еду и бинты) ---
        var traderGo = new GameObject("TutorialTrader");
        traderGo.transform.position = new Vector3(TraderX, world.GetHeight(TraderX, TraderZ), TraderZ);
        var trader = traderGo.AddComponent<Trader>();
        trader.Init(Trader.TraderType.Food, Faction.Neutral);
        HasTrader = true;

        Debug.Log($"[TutorialCamp] школа новичка построена @ ({cx:0},{cz:0}): манекенов {DummyCount}, наставник {HasMentor}, торговец {HasTrader}, костёр ({FirePos.x:0},{FirePos.z:0})");
    }
}
