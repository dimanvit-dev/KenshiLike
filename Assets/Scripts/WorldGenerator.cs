using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Процедурный "кусок мира": heightmap-рельеф (плотная сетка, макро-шумовая
/// палитра: луга/проплешины/скальные склоны/песок) + деревья двух пород и камни.
/// Все деревья/камни склеены в По одному мешу на группу (один draw call).
/// Всё генерируется в Awake из кода.
/// </summary>
public class WorldGenerator : MonoBehaviour
{
    [Header("Рельеф")]
    [SerializeField] private int gridSize = 192;          // клеток по стороне
    [SerializeField] private float worldSize = 240f;      // размер участка в метрах
    [SerializeField] private float heightScale = 14f;     // максимальный перепад высот
    [SerializeField] private float noiseScale = 0.012f;   // частота шума
    [SerializeField] private int seed = 2026;

    [Header("Растительность и камни")]
    [SerializeField] private int treeCount = 110;
    [SerializeField] private int rockCount = 110;
    [SerializeField] private int bushCount = 150;
    [SerializeField] private int flowerCount = 200;    // пустошь: вместо цветов — сухие травы
    [SerializeField] private int logCount = 14;
    [SerializeField] private int stumpCount = 18;

    [Header("Вода")]
    [SerializeField] private float waterLevel = -1.9f;   // ниже — пруды/озёра

    private static readonly Color[] FlowerPalette =
    {
        new Color(0.72f, 0.60f, 0.30f),  // сухая солома
        new Color(0.60f, 0.45f, 0.22f),  // выжженная охра
        new Color(0.78f, 0.72f, 0.55f),  // бледная пыль
        new Color(0.55f, 0.35f, 0.20f),  // ржавчина
        new Color(0.45f, 0.42f, 0.25f),  // сухая олива
    };

    /// <summary>Размер участка в метрах (для GrassScatter).</summary>
    public float WorldSize => worldSize;

    /// <summary>Уровень воды (вычисляется в Awake как 5-й перцентиль высот).</summary>
    public float WaterLevel => waterLevel;

    private void Awake()
    {
        Random.InitState(seed);
        // Вода — по квантилю реального распределения высот: ~8% карты затапливается,
        // пруды в низинах при любой форме шума.
        waterLevel = ComputeWaterLevel();
        BuildTerrain();
        ScatterProps();
        BuildWater();
        BuildCloudShadows();
    }

    /// <summary>Меш рельефа — общий с прозрачным слоем теней от облаков.</summary>
    private Mesh _terrainMesh;

    /// <summary>Мягкие тени от облаков: тот же меш рельефа +fbm-шейдер, без теней от света.</summary>
    private void BuildCloudShadows()
    {
        if (_terrainMesh == null) return;

        var go = new GameObject("CloudShadows");
        go.AddComponent<MeshFilter>().sharedMesh = _terrainMesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = GameShaders.CreateCloudShadowMaterial();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    /// <summary>8-й перцентиль высот сетки: уровень воды для прудов в низинах.</summary>
    private float ComputeWaterLevel()
    {
        const int samples = 64;
        var heights = new List<float>(samples * samples);
        for (int z = 0; z < samples; z++)
            for (int x = 0; x < samples; x++)
            {
                float wx = -worldSize * 0.5f + worldSize * x / (samples - 1f);
                float wz = -worldSize * 0.5f + worldSize * z / (samples - 1f);
                heights.Add(GetHeight(wx, wz));
            }
        heights.Sort();
        int idx = Mathf.Clamp((int)(heights.Count * 0.05f), 0, heights.Count - 1);
        return heights[idx];
    }

    /// <summary>
    /// Высота рельефа в точке (фрактальный шум Перлина, 4 октавы).
    /// Используется и для меша, и для расстановки объектов, и для спавна игрока.
    /// </summary>
    public float GetHeight(float x, float z)
    {
        float n = 0f, amp = 1f, freq = noiseScale, norm = 0f;
        for (int octave = 0; octave < 4; octave++)
        {
            n += amp * Mathf.PerlinNoise(x * freq + 137f, z * freq + 137f);
            norm += amp;
            amp *= 0.5f;
            freq *= 2f;
        }
        n /= norm;

        // Слегка растягиваем диапазон, чтобы рельеф не был слишком плоским
        float t = Mathf.Clamp01((n - 0.35f) / 0.55f);
        float h = t * heightScale - 2f;

        // === В стиле Kenshi: эродированные плато/мезы ===
        // Редкая маска выбирает области плато; там высота террасами — плоские столы.
        // Подъёмники между ярусами — пологие склоны (не вертикальные стены),
        // чтобы мир был проходим: к любому лагерю можно дойти пешком.
        float plateau = Mathf.PerlinNoise(x * 0.008f + 500f, z * 0.008f + 900f);
        plateau = Mathf.SmoothStep(0.50f, 0.72f, plateau);
        if (plateau > 0.01f)
        {
            float stepSize = 2.2f;
            float fr = h / stepSize;
            float fl = Mathf.Floor(fr);
            float ft = fr - fl;
            float riser = Mathf.SmoothStep(0.25f, 0.75f, ft);   // пологий подъёмник между ярусами
            float terraced = (fl + riser) * stepSize + stepSize * 0.5f;
            h = Mathf.Lerp(h, terraced, plateau * 0.85f);
        }

        // === В стиле Kenshi: сухие русла (вади) ===
        // Меандрующие каналы вдоль изопинт шума; пологие стенки — по ним можно спускаться и подниматься.
        float wadiNoise = Mathf.PerlinNoise(x * 0.014f + 777f, z * 0.014f + 333f);
        float wadi = 1f - Mathf.Abs(wadiNoise * 2f - 1f);
        wadi = Mathf.SmoothStep(0.62f, 0.97f, wadi);
        h -= wadi * 2.4f;

        return h;
    }

    /// <summary>Наклон рельефа в точке (градиент высоты).</summary>
    public float GetSlope(float x, float z, float step)
    {
        float hx = GetHeight(x + step, z) - GetHeight(x - step, z);
        float hz = GetHeight(x, z + step) - GetHeight(x, z - step);
        return new Vector2(hx, hz).magnitude / (2f * step);
    }

    /// <summary>
    /// Цвет поверхности в стиле пустоши Kenshi: пыльная охра, выжженная
    /// земля, ржавые пятна; камень на склонах. Зелени нет.
    /// </summary>
    private Color ColorFor(float height, float slope, float x, float z)
    {
        float macro = Mathf.PerlinNoise(x * 0.02f + 311f, z * 0.02f + 77f);

        // Пыльная охра: выжженная земля
        Color dustA = new Color(0.52f, 0.42f, 0.27f);
        Color dustB = new Color(0.64f, 0.54f, 0.37f);
        Color dust = Color.Lerp(dustA, dustB, macro);

        // Ржавые пятна оксида железа
        if (macro > 0.58f)
            dust = Color.Lerp(dust, new Color(0.54f, 0.30f, 0.17f), (macro - 0.58f) / 0.42f * 0.8f);

        Color rock = new Color(0.47f, 0.43f, 0.39f);
        Color sand = new Color(0.72f, 0.62f, 0.44f);   // бледный песок в низинах

        Color c = Color.Lerp(sand, dust, Mathf.Clamp01((height + 2.4f) / 2.6f));
        c = Color.Lerp(c, rock, Mathf.Clamp01((slope - 0.4f) / 0.8f));

        // Пыльные бледные столы плато (вместо снежных шапок)
        if (height > 7f)
            c = Color.Lerp(c, new Color(0.80f, 0.73f, 0.58f), Mathf.Clamp01((height - 7f) / 4f) * 0.55f);

        // Лёгкая вариация оттенка, чтобы не было однотонно
        float v = Random.Range(0.94f, 1.06f);
        return new Color(c.r * v, c.g * v, c.b * v);
    }

    private void BuildTerrain()
    {
        int vps = gridSize + 1;                 // вершин по стороне
        int quadCount = gridSize * gridSize;

        var vertices = new Vector3[vps * vps];
        var colors = new Color[vps * vps];
        var triangles = new int[quadCount * 6];

        float half = worldSize * 0.5f;
        float step = worldSize / gridSize;

        for (int z = 0; z < vps; z++)
        {
            for (int x = 0; x < vps; x++)
            {
                float wx = -half + x * step;
                float wz = -half + z * step;
                float h = GetHeight(wx, wz);
                float slope = GetSlope(wx, wz, step);

                int i = z * vps + x;
                vertices[i] = new Vector3(wx, h, wz);
                colors[i] = ColorFor(h, slope, wx, wz);
            }
        }

        // Квады: два треугольника. Unity (left-handed): front-face = обход по часовой
        // при взгляде на грань; при взгляде сверху это [i0,i3,i1]/[i0,i2,i3] — нормаль +Y.
        int t = 0;
        for (int z = 0; z < gridSize; z++)
        {
            for (int x = 0; x < gridSize; x++)
            {
                int i0 = z * vps + x;          // левый-верхний
                int i1 = i0 + 1;               // правый-верхний
                int i2 = i0 + vps;             // левый-нижний
                int i3 = i2 + 1;               // правый-нижний

                triangles[t++] = i0;
                triangles[t++] = i3;
                triangles[t++] = i1;

                triangles[t++] = i0;
                triangles[t++] = i2;
                triangles[t++] = i3;
            }
        }

        var mesh = new Mesh
        {
            name = "TerrainChunk",
            indexFormat = UnityEngine.Rendering.IndexFormat.UInt32
        };
        _terrainMesh = mesh;
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var mat = GameShaders.CreateMaterial(Color.white);

        var go = new GameObject("Terrain");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.AddComponent<MeshCollider>();
    }

    // ---- Палитра деревьев/камней (пустошь: сухие соломенные и выжженные тона) ----
    private static Color TrunkColor(float v) => Color.Lerp(new Color(0.38f, 0.26f, 0.16f), new Color(0.27f, 0.18f, 0.11f), v);
    private static Color CrownColor()
    {
        float v = Random.value;
        // Сухая крона: солома, выжженная олива
        Color dry = Color.Lerp(new Color(0.56f, 0.46f, 0.22f), new Color(0.40f, 0.35f, 0.19f), v);
        // Редкие ржавые деревья (~10%)
        if (Random.value < 0.10f) dry = new Color(0.58f, 0.38f, 0.16f);
        return dry * Random.Range(0.9f, 1.1f);
    }
    private static Color ConiferColor() => new Color(0.34f, 0.35f, 0.19f) * Random.Range(0.85f, 1.15f);
    private static Color RockColor() => new Color(0.46f, 0.44f, 0.41f) * Random.Range(0.8f, 1.15f);

    private void ScatterProps()
    {
        var treeBatch = new ProceduralMesh.Batch();
        var rockBatch = new ProceduralMesh.Batch();

        // Шаблоны частей
        Mesh broadTrunk = MakeBroadleafTrunk();
        Mesh crown1 = MakeCrownCluster(1);
        Mesh crown2 = MakeCrownCluster(2);
        Mesh coniferTrunk = ProceduralMesh.TaperedCylinder(8, 0.16f, 0.03f, 4.6f, 2);
        Mesh coniferFoliage = MakeConiferFoliage();
        Mesh[] rockTpl = { MakeRockMesh(), MakeRockMesh(), MakeRockMesh(), MakeRockMesh() };
        Mesh deadTrunk = MakeDeadTrunk();
        Mesh bushBlob = MakeBushBlob();

        float half = worldSize * 0.5f - 8f;

        for (int i = 0; i < treeCount; i++)
        {
            Vector2 p = RandomPointInBounds(half);
            float ground = GetHeight(p.x, p.y);
            float slope = GetSlope(p.x, p.y, 1f);
            if (slope > 0.9f) continue; // на крутых склонах не сажаем

            Matrix4x4 m = ProceduralMesh.TRS(
                new Vector3(p.x, ground - 0.1f, p.y),
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                Vector3.one * Random.Range(0.75f, 1.3f));

            float species = Random.value;
            if (species < 0.52f) // широколистное
            {
                treeBatch.Add(broadTrunk, m, TrunkColor(Random.value));
                treeBatch.Add(Random.value < 0.5f ? crown1 : crown2, m, CrownColor());
            }
            else if (species < 0.74f) // хвойное
            {
                treeBatch.Add(coniferTrunk, m, TrunkColor(0.9f));
                treeBatch.Add(coniferFoliage, m, ConiferColor());
            }
            else if (species < 0.88f) // мёртвое дерево: белёсый ствол, сухая крона
            {
                treeBatch.Add(broadTrunk, m, new Color(0.72f, 0.68f, 0.60f) * Random.Range(0.9f, 1.05f));
                treeBatch.Add(Random.value < 0.5f ? crown1 : crown2, m, new Color(0.52f, 0.44f, 0.24f) * Random.Range(0.9f, 1.1f));
            }
            else // сухое дерево
            {
                treeBatch.Add(deadTrunk, m, new Color(0.44f, 0.38f, 0.32f) * Random.Range(0.85f, 1.1f));
            }
        }

        // Камни кластерами (как в природе: гряды, а не ровный шум)
        int clusters = Mathf.Max(4, rockCount / 5);
        for (int c = 0; c < clusters; c++)
        {
            Vector2 center = RandomPointInBounds(half);
            int per = Random.Range(3, 7);
            for (int i = 0; i < per; i++)
            {
                Vector2 p = center + new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(-2.5f, 2.5f));
                p.x = Mathf.Clamp(p.x, -half, half);
                p.y = Mathf.Clamp(p.y, -half, half);
                float ground = GetHeight(p.x, p.y);

                Matrix4x4 m = ProceduralMesh.TRS(
                    new Vector3(p.x, ground - 0.15f, p.y),
                    Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(0f, 360f), Random.Range(-8f, 8f)),
                    new Vector3(Random.Range(0.4f, 1.5f), Random.Range(0.3f, 1.1f), Random.Range(0.4f, 1.5f)));

                rockBatch.Add(rockTpl[Random.Range(0, rockTpl.Length)], m, RockColor());
            }
        }

        // Кусты: кластеры сплюснутых сфер
        var bushBatch = new ProceduralMesh.Batch();
        for (int i = 0; i < bushCount; i++)
        {
            Vector2 p = RandomPointInBounds(half);
            float ground = GetHeight(p.x, p.y);
            if (GetSlope(p.x, p.y, 1f) > 0.9f) continue;

            Color col = ConiferColor();
            int blobs = Random.Range(2, 4);
            for (int bI = 0; bI < blobs; bI++)
            {
                Vector3 off = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0f, 0.3f), Random.Range(-0.4f, 0.4f));
                float s = Random.Range(0.35f, 0.7f);
                bushBatch.Add(bushBlob,
                    ProceduralMesh.TRS(new Vector3(p.x + off.x, ground + 0.12f + off.y, p.y + off.z),
                        Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * s),
                    col * Random.Range(0.8f, 1.15f));
            }
        }

        // Цветы: мелкие цветные кубики в траве
        var flowerBatch = new ProceduralMesh.Batch();
        Mesh petal = ProceduralMesh.Prim(PrimitiveType.Cube);
        for (int i = 0; i < flowerCount; i++)
        {
            Vector2 p = RandomPointInBounds(half);
            float ground = GetHeight(p.x, p.y);
            if (GetSlope(p.x, p.y, 0.7f) > 0.7f) continue;

            float s = Random.Range(0.05f, 0.10f);
            flowerBatch.Add(petal,
                ProceduralMesh.TRS(new Vector3(p.x, ground + Random.Range(0.10f, 0.30f), p.y),
                    Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * s),
                FlowerPalette[Random.Range(0, FlowerPalette.Length)]);
        }

        // Валунные валы и пни: мёртвое дерево ландшафта
        var debrisBatch = new ProceduralMesh.Batch();
        for (int i = 0; i < logCount; i++)
        {
            Vector2 p = RandomPointInBounds(half);
            float ground = GetHeight(p.x, p.y);
            var logMesh = ProceduralMesh.TaperedCylinder(7, 0.16f, 0.11f, Random.Range(2.2f, 3.4f), 1);
            Matrix4x4 m = ProceduralMesh.TRS(
                new Vector3(p.x, ground + 0.14f, p.y),
                Quaternion.Euler(0f, Random.Range(0f, 360f), 90f), Vector3.one);
            debrisBatch.Add(logMesh, m, TrunkColor(Random.value));
        }
        Mesh stumpTpl = ProceduralMesh.TaperedCylinder(8, 0.30f, 0.22f, 0.6f, 1);
        for (int i = 0; i < stumpCount; i++)
        {
            Vector2 p = RandomPointInBounds(half);
            float ground = GetHeight(p.x, p.y);
            Matrix4x4 m = ProceduralMesh.TRS(
                new Vector3(p.x, ground - 0.05f, p.y),
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                Vector3.one * Random.Range(0.7f, 1.2f));
            debrisBatch.Add(stumpTpl, m, TrunkColor(Random.value) * 0.8f);
        }

        CreateMerged("Trees", treeBatch.Build("TreesMesh"), GameShaders.CreateMaterial(Color.white));
        CreateMerged("Rocks", rockBatch.Build("RocksMesh"), GameShaders.CreateMaterial(Color.white));
        CreateMerged("Bushes", bushBatch.Build("BushesMesh"), GameShaders.CreateMaterial(Color.white));
        CreateMerged("Flowers", flowerBatch.Build("FlowersMesh"), GameShaders.CreateMaterial(Color.white));
        CreateMerged("Debris", debrisBatch.Build("DebrisMesh"), GameShaders.CreateMaterial(Color.white));
        Debug.Log($"[World] деревьев+камней+кустов+цветов: {treeBatch.TriangleCount + rockBatch.TriangleCount + bushBatch.TriangleCount + flowerBatch.TriangleCount + debrisBatch.TriangleCount} треугольников в слитных мешах");
    }

    /// <summary>Вода: сетка квадов на уровне waterLevel — пруды в низинах + волны в шейдере.</summary>
    private void BuildWater()
    {
        float half = worldSize * 0.5f + 60f;
        const int n = 96;
        int vps = n + 1;
        float step = half * 2f / n;

        var verts = new Vector3[vps * vps];
        var cols = new Color[vps * vps];
        var tris = new int[n * n * 6];

        for (int z = 0; z < vps; z++)
            for (int x = 0; x < vps; x++)
            {
                int i = z * vps + x;
                verts[i] = new Vector3(-half + x * step, waterLevel, -half + z * step);
                cols[i] = Color.white;
            }

        int t = 0;
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i0 = z * vps + x;
                int i1 = i0 + 1;
                int i2 = i0 + vps;
                int i3 = i2 + 1;
                tris[t++] = i0; tris[t++] = i1; tris[t++] = i2;
                tris[t++] = i1; tris[t++] = i3; tris[t++] = i2;
            }

        var mesh = new Mesh
        {
            name = "WaterSurface",
            indexFormat = UnityEngine.Rendering.IndexFormat.UInt32
        };
        mesh.SetVertices(verts);
        mesh.SetColors(cols);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        var go = new GameObject("Water");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateWaterMaterial();
    }

    /// <summary>Сухое дерево: ствол с голыми сукровинами, без кроны.</summary>
    private static Mesh MakeDeadTrunk()
    {
        var batch = new ProceduralMesh.Batch();
        batch.Add(ProceduralMesh.TaperedCylinder(7, 0.22f, 0.05f, 4.2f, 2), Matrix4x4.identity, Color.white);
        batch.Add(ProceduralMesh.TaperedCylinder(5, 0.07f, 0.015f, 1.3f, 1),
            ProceduralMesh.TRS(new Vector3(0.15f, 2.6f, 0f), Quaternion.Euler(0f, 0f, -55f), Vector3.one), Color.white);
        batch.Add(ProceduralMesh.TaperedCylinder(5, 0.06f, 0.015f, 1.1f, 1),
            ProceduralMesh.TRS(new Vector3(-0.12f, 3.1f, 0.05f), Quaternion.Euler(0f, 0f, 50f), Vector3.one), Color.white);
        return batch.Build("DeadTrunk");
    }

    /// <summary>Куст: сплюснутая сфера-кластер.</summary>
    private static Mesh MakeBushBlob()
    {
        var blob = Object.Instantiate(ProceduralMesh.Prim(PrimitiveType.Sphere));
        var v = blob.vertices;
        for (int i = 0; i < v.Length; i++)
            v[i] = new Vector3(v[i].x, v[i].y * 0.6f, v[i].z);
        blob.SetVertices(v);
        blob.RecalculateNormals();
        return blob;
    }

    /// <summary>Ствол широколиственного: сужающийся ствол + две сукровины.</summary>
    private static Mesh MakeBroadleafTrunk()
    {
        var batch = new ProceduralMesh.Batch();
        batch.Add(ProceduralMesh.TaperedCylinder(8, 0.20f, 0.07f, 3.8f, 3), Matrix4x4.identity, Color.white);
        batch.Add(ProceduralMesh.TaperedCylinder(6, 0.07f, 0.02f, 1.15f, 1),
            ProceduralMesh.TRS(new Vector3(0.12f, 2.3f, 0.08f), Quaternion.Euler(10f, 0f, -48f), Vector3.one), Color.white);
        batch.Add(ProceduralMesh.TaperedCylinder(6, 0.06f, 0.02f, 1.0f, 1),
            ProceduralMesh.TRS(new Vector3(-0.1f, 2.75f, -0.06f), Quaternion.Euler(-15f, 0f, 45f), Vector3.one), Color.white);
        return batch.Build("BroadleafTrunk");
    }

    /// <summary>Крона: кластер из 6 случайно деформированных сфер (варианты формы).</summary>
    private static Mesh MakeCrownCluster(int variant)
    {
        var batch = new ProceduralMesh.Batch();
        var sphere = ProceduralMesh.Prim(PrimitiveType.Sphere);

        var offsets = new Vector3[]
        {
            new Vector3( 0.00f, 3.50f,  0.00f),
            new Vector3( 0.75f, 3.10f,  0.45f),
            new Vector3(-0.70f, 3.20f, -0.50f),
            new Vector3( 0.30f, 4.00f, -0.65f),
            new Vector3(-0.45f, 3.40f,  0.70f),
            new Vector3( 0.10f, 3.00f,  0.85f),
        };

        for (int i = 0; i < offsets.Length; i++)
        {
            var blob = Object.Instantiate(sphere);
            var v = blob.vertices;
            for (int j = 0; j < v.Length; j++)
                v[j] *= Random.Range(0.82f, 1.18f);
            blob.SetVertices(v);
            blob.RecalculateNormals();

            float s = (i == 0) ? Random.Range(1.35f, 1.6f) : Random.Range(0.7f, 1.1f);
            batch.Add(blob, ProceduralMesh.TRS(offsets[i], Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * s), Color.white);
            Object.DestroyImmediate(blob);
        }

        return batch.Build("CrownCluster" + variant);
    }

    /// <summary>Хвоя: четыре яруса конусов, уменьшающихся кверху.</summary>
    private static Mesh MakeConiferFoliage()
    {
        var batch = new ProceduralMesh.Batch();
        batch.Add(ProceduralMesh.TaperedCylinder(9, 1.15f, 0.02f, 1.5f, 1), ProceduralMesh.TRS(new Vector3(0f, 1.1f, 0f), Quaternion.identity, Vector3.one), Color.white);
        batch.Add(ProceduralMesh.TaperedCylinder(9, 0.90f, 0.02f, 1.35f, 1), ProceduralMesh.TRS(new Vector3(0f, 2.2f, 0f), Quaternion.Euler(0f, 25f, 0f), Vector3.one), Color.white);
        batch.Add(ProceduralMesh.TaperedCylinder(9, 0.65f, 0.02f, 1.2f, 1), ProceduralMesh.TRS(new Vector3(0f, 3.2f, 0f), Quaternion.Euler(0f, 50f, 0f), Vector3.one), Color.white);
        batch.Add(ProceduralMesh.TaperedCylinder(9, 0.35f, 0.02f, 0.9f, 1), ProceduralMesh.TRS(new Vector3(0f, 4.1f, 0f), Quaternion.identity, Vector3.one), Color.white);
        return batch.Build("ConiferFoliage");
    }

    private Vector2 RandomPointInBounds(float half)
    {
        return new Vector2(Random.Range(-half, half), Random.Range(-half, half));
    }

    private static void CreateMerged(string name, Mesh mesh, Material material)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    /// <summary>Камешек: сфера со случайно деформированными вершинами.</summary>
    private static Mesh MakeRockMesh()
    {
        var rock = Object.Instantiate(ProceduralMesh.Prim(PrimitiveType.Sphere));
        rock.name = "RockMesh";

        var verts = rock.vertices;
        for (int i = 0; i < verts.Length; i++)
            verts[i] *= Random.Range(0.7f, 1.3f);
        rock.SetVertices(verts);
        rock.RecalculateNormals();
        return rock;
    }
}