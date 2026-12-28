using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Чанкенный ("бесконечный") мир в духе Kenshi: рельеф — детерминированный
/// шум Перлина ( heightmap-сетка на каждый чанк 80×80 м ), поэтому любой чанк
/// можно выгрузить и построить заново с идентичным содержанием.
/// Вокруг игрока держится квадрат чанков (радиус chunkRadius); дальние выгружаются.
/// Растительность/камни каждого чанка детерминированы сидом чанка — при возврате
/// мир выглядит одинаково. Все меши склеены: 1 рендерер props + 1 grass на чанк.
/// </summary>
public class WorldGenerator : MonoBehaviour
{
    [Header("Рельеф")]
    [SerializeField] private float heightScale = 14f;     // максимальный перепад высот
    [SerializeField] private float noiseScale = 0.012f;   // частота шума
    [SerializeField] private int seed = 2026;

    [Header("Чанки мира")]
    [SerializeField] private float chunkSize = 80f;        // метр на чанк
    [SerializeField] private int chunkQuads = 64;          // квадов на сторону (1.25 м)
    [SerializeField] private int chunkRadius = 2;          // радиус загруженных чанков (5×5)
    [SerializeField] private int chunksPerFrame = 2;       // бюджет достройки за кадр

    [Header("Пропы на чанк (80×80 м)")]
    [SerializeField] private int treePerChunk = 12;
    [SerializeField] private int rockClustersPerChunk = 2;
    [SerializeField] private int bushPerChunk = 16;
    [SerializeField] private int flowerPerChunk = 20;
    [SerializeField] private int logPerChunk = 2;
    [SerializeField] private int stumpPerChunk = 3;
    [SerializeField] private int grassPerChunk = 2800;

    /// <summary>Размер "родной" зоны 240 м — для спавна волков/бандитов/лагерей.</summary>
    public const float worldSize = 240f;
    public float WorldSize => worldSize;
    /// <summary>M31: пруд в Долине новичка — видимая вода и плавание рядом со стартом.</summary>
    public const float ValleyPondX = 42f;
    public const float ValleyPondZ = -30f;
    public const float ValleyPondRadius = 38f;
    public static bool InValleyPond(float x, float z, float pad = 0f)
    {
        float dx = x - ValleyPondX, dz = z - ValleyPondZ;
        float r = ValleyPondRadius + pad;
        return dx * dx + dz * dz < r * r;
    }
    /// <summary>Сид мира (для детерминированных городов и прочих систем).</summary>
    public int Seed => seed;

    private float _waterLevel = -1.9f;

    /// <summary>РЈСЂРѕРІРµРЅСЊ РІРѕРґС‹ (SpawnDirector РёС‰РµС‚ РЅРёР·РёРЅС‹).</summary>
    public float WaterLevel => _waterLevel;
    private Transform _player;
    private Transform _water;
    private float _streamTimer;

    private class Chunk
    {
        public readonly GameObject root = new GameObject("chunk");
        public readonly List<Mesh> meshes = new List<Mesh>();
    }

    private readonly Dictionary<string, Chunk> _chunks = new Dictionary<string, Chunk>();
    private readonly Queue<string> _buildQueue = new Queue<string>();
    private readonly HashSet<string> _queued = new HashSet<string>();

    // ---------------- shared materials/templates ----------------
    private static Material _whiteMat;
    private static Material _cloudShadowMat;
    private static bool _templatesBuilt;
    private static Mesh _broadTrunk, _crown1, _crown2, _coniferTrunk, _coniferFoliage, _deadTrunk, _bushBlob, _petal, _stumpTpl, _reedTpl, _beamTpl, _slabTpl;
    private static readonly Mesh[] RockTpl = new Mesh[4];
    private static readonly Mesh[] LogTpl = new Mesh[2];

    private void Awake()
    {
        Instance = this;
        Random.InitState(seed);
        _waterLevel = ComputeWaterLevel();
        EnsureTemplates();
        BuildWater();

        // Стартовый квадрат чанков вокруг точки появления игрока (0,0)
        for (int dz = -chunkRadius; dz <= chunkRadius; dz++)
            for (int dx = -chunkRadius; dx <= chunkRadius; dx++)
                BuildChunk(dx, dz);

        Debug.Log($"[World] чанкенный мир: стартовых чанков {_chunks.Count}, размер чанка {chunkSize} м");

        // Для отладки: ближайшее болото кольцами от центра (координаты для скриншота)
        for (float ring = 80f; ring <= 2200f; ring += 80f)
        {
            bool found = false;
            for (int i = 0; i < 24 && !found; i++)
            {
                float a = i * Mathf.PI * 2f / 24f;
                float wx = Mathf.Cos(a) * ring;
                float wz = Mathf.Sin(a) * ring;
                if (BiomeMap.At(wx, wz) == Biome.Swamp)
                {
                    Debug.Log($"[Biome] ближайшее болото: {wx:0},{wz:0} ({ring:0} м от старта)");
                    found = true;
                }
            }
            if (found) break;
        }
    }

    private void Update()
    {
        _streamTimer -= Time.deltaTime;
        if (_streamTimer > 0f) return;
        _streamTimer = 0.35f;

        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p == null) return;
            _player = p.transform;
        }

        int pcx = Mathf.FloorToInt(_player.position.x / chunkSize);
        int pcz = Mathf.FloorToInt(_player.position.z / chunkSize);

        // 1) постановка в очередь недостающих чанков (ближайшие первыми)
        var missing = new List<string>();
        for (int dz = -chunkRadius; dz <= chunkRadius; dz++)
            for (int dx = -chunkRadius; dx <= chunkRadius; dx++)
            {
                string key = Key(pcx + dx, pcz + dz);
                if (!_chunks.ContainsKey(key) && !_queued.Contains(key))
                {
                    _queued.Add(key);
                    missing.Add(key);
                }
            }
        missing.Sort((a, b) =>
        {
            int ax, az, bx, bz;
            Decode(a, out ax, out az); Decode(b, out bx, out bz);
            float da = (ax - pcx) * (ax - pcx) + (az - pcz) * (az - pcz);
            float db = (bx - pcx) * (bx - pcx) + (bz - pcz) * (bz - pcz);
            return da.CompareTo(db);
        });
        foreach (var k in missing) _buildQueue.Enqueue(k);

        // 2) достройка с бюджетом за кадр
        int built = 0;
        while (_buildQueue.Count > 0 && built < chunksPerFrame)
        {
            string key = _buildQueue.Dequeue();
            _queued.Remove(key);
            if (_chunks.ContainsKey(key)) continue;
            int cx, cz;
            Decode(key, out cx, out cz);
            BuildChunk(cx, cz);
            built++;
        }

        // 3) выгрузка дальних чанков (с запасом в 1, чтобы не дёргать при границы)
        var toRemove = new List<string>();
        foreach (var kv in _chunks)
        {
            int cx, cz;
            Decode(kv.Key, out cx, out cz);
            if (Mathf.Abs(cx - pcx) > chunkRadius + 1 || Mathf.Abs(cz - pcz) > chunkRadius + 1)
                toRemove.Add(kv.Key);
        }
        foreach (var key in toRemove) UnloadChunk(key);

        // 4) водная гладь следует за игроком (сетка шагов 12.5 м — фазы волн стабильны)
        if (_water != null)
        {
            float step = 1200f / 96f;
            float wx = Mathf.Round(_player.position.x / step) * step;
            float wz = Mathf.Round(_player.position.z / step) * step;
            // B-84/M31: плоскость приподнята на 0.03 над уровнем воды — нет z-fight с берегом
            _water.position = new Vector3(wx, _waterLevel + 0.03f, wz);
        }
    }

    /// <summary>Сколько чанков сейчас загружено (для диагностики).</summary>
    public int ChunkCount => _chunks.Count;

    /// <summary>Единственный генератор мира — плавание и вода спрашивают высоту через него.</summary>
    public static WorldGenerator Instance { get; private set; }

    /// <summary>Глубина воды в точке: 0 — сухо, больше — метров до дна.</summary>
    public float WaterDepthAt(float x, float z)
    {
        float ground = GetHeight(x, z);
        return Mathf.Max(0f, _waterLevel - ground);
    }

    private static string Key(int cx, int cz) => cx + "|" + cz;
    private static void Decode(string key, out int cx, out int cz)
    {
        int bar = key.IndexOf('|');
        cx = int.Parse(key.Substring(0, bar));
        cz = int.Parse(key.Substring(bar + 1));
    }

    private int ChunkSeed(int cx, int cz)
    {
        unchecked
        {
            uint h = (uint)cx * 0x9E3779B1u ^ (uint)cz * 0x85EBCA6Bu ^ (uint)seed ^ 0xC2B2AE3Du;
            return (int)(h & 0x7FFFFFFFu);
        }
    }

    private static double RR(System.Random rng, double min, double max) => min + rng.NextDouble() * (max - min);

    // ---------------- построение чанка ----------------

    private void BuildChunk(int cx, int cz)
    {
        var rng = new System.Random(ChunkSeed(cx, cz));
        var chunk = new Chunk();
        chunk.root.name = $"Chunk_{cx}_{cz}";
        chunk.root.transform.SetParent(transform, false);

        BuildTerrainChunk(chunk, cx, cz);
        BuildPropsChunk(chunk, cx, cz, rng);
        BuildGrassChunk(chunk, cx, cz, rng);

        _chunks[Key(cx, cz)] = chunk;
    }

    private void UnloadChunk(string key)
    {
        if (!_chunks.TryGetValue(key, out var chunk)) return;
        _chunks.Remove(key);
        foreach (var m in chunk.meshes)
            if (m != null) Destroy(m);
        Destroy(chunk.root);

        // Руины чанка выгружаются — убираем его тайники лута (Agent B)
        int ux, uz;
        Decode(key, out ux, out uz);
        RuinLoot.Instance.RemoveChunk(ux, uz);
    }

    /// <summary>Рельеф чанка: сетка квадов, аналитические нормали (бесшовно между чанками), вершинные цвета.</summary>
    private void BuildTerrainChunk(Chunk chunk, int cx, int cz)
    {
        int q = chunkQuads;
        int vps = q + 1;
        float step = chunkSize / q;
        float x0 = cx * chunkSize;
        float z0 = cz * chunkSize;

        var vertices = new Vector3[vps * vps];
        var colors = new Color[vps * vps];
        var normals = new Vector3[vps * vps];
        var triangles = new int[q * q * 6];

        for (int z = 0; z < vps; z++)
            for (int x = 0; x < vps; x++)
            {
                float wx = x0 + x * step;
                float wz = z0 + z * step;
                float h = GetHeight(wx, wz);
                float slope = GetSlope(wx, wz, step);

                int i = z * vps + x;
                vertices[i] = new Vector3(wx, h, wz);
                colors[i] = ColorFor(h, slope, wx, wz);

                // Аналитическая нормаль из градиента — совпадает на границах чанков
                float dhdx = (GetHeight(wx + step, wz) - GetHeight(wx - step, wz)) / (2f * step);
                float dhdz = (GetHeight(wx, wz + step) - GetHeight(wx, wz - step)) / (2f * step);
                normals[i] = new Vector3(-dhdx, 1f, -dhdz).normalized;
            }

        // Квады: два треугольника. Unity (left-handed): front-face при взгляде сверху — [i0,i3,i1]/[i0,i2,i3], нормаль +Y.
        int t = 0;
        for (int z = 0; z < q; z++)
            for (int x = 0; x < q; x++)
            {
                int i0 = z * vps + x;
                int i1 = i0 + 1;
                int i2 = i0 + vps;
                int i3 = i2 + 1;

                triangles[t++] = i0; triangles[t++] = i3; triangles[t++] = i1;
                triangles[t++] = i0; triangles[t++] = i2; triangles[t++] = i3;
            }

        var mesh = new Mesh { name = "TerrainChunk", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        chunk.meshes.Add(mesh);

        var mat = WhiteMat();
        var go = new GameObject("Terrain");
        go.transform.SetParent(chunk.root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.AddComponent<MeshCollider>();

        // Мягкие тени от облаков: тот же меш + fbm-шейдер
        var shadowGo = new GameObject("CloudShadows");
        shadowGo.transform.SetParent(chunk.root.transform, false);
        shadowGo.AddComponent<MeshFilter>().sharedMesh = mesh;
        var sr = shadowGo.AddComponent<MeshRenderer>();
        sr.sharedMaterial = CloudShadowMat();
        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sr.receiveShadows = false;
    }

    /// <summary>Пропы чанка: деревья/камни/кусты/цветы/валуны/пни — один склеенный меш.</summary>
    private void BuildPropsChunk(Chunk chunk, int cx, int cz, System.Random rng)
    {
        EnsureTemplates();
        var batch = new ProceduralMesh.Batch();
        float x0 = cx * chunkSize;
        float z0 = cz * chunkSize;
        float pad = 2f;

        Biome biome = BiomeMap.At(x0 + chunkSize * 0.5f, z0 + chunkSize * 0.5f);
        int treeCount = Mathf.RoundToInt(treePerChunk * BiomeMap.Vegetation(biome));
        int rockClusters = Mathf.RoundToInt(rockClustersPerChunk * BiomeMap.Stone(biome));
        int bushCount = Mathf.RoundToInt(bushPerChunk * BiomeMap.Vegetation(biome));

        // Окраска растительности биома: джунгли зелёные, скалы — сушняк
        Color Tint(Color c)
        {
            if (biome == Biome.Jungle) return Color.Lerp(c, BiomeMap.Foliage(Biome.Jungle, 0.55f), 0.65f);
            if (biome == Biome.Rocks) return Color.Lerp(c, BiomeMap.Foliage(Biome.Rocks, 0.5f), 0.45f);
            if (biome == Biome.Ash) return Color.Lerp(c, BiomeMap.Foliage(Biome.Ash, 0.4f), 0.7f); // M26: обугленная листва
            if (biome == Biome.Canyon) return Color.Lerp(c, BiomeMap.Foliage(Biome.Canyon, 0.5f), 0.6f); // M27: рыжая листва
            if (biome == Biome.Salt) return Color.Lerp(c, BiomeMap.Foliage(Biome.Salt, 0.5f), 0.5f); // M27: бледная
            if (biome == Biome.Valley) return Color.Lerp(c, BiomeMap.Foliage(Biome.Valley, 0.5f), 0.6f); // M28: свежая зелень долины
            return c;
        }

        Color RockTint(Color c) => biome == Biome.Desert ? c : Color.Lerp(c, BiomeMap.Rock(biome), 0.6f);

        // Болото: камыш густыми пятнами + редкие мёртвые деревья вместо леса
        if (biome == Biome.Swamp)
        {
            for (int c = 0; c < 14; c++)
            {
                float rx = x0 + (float)RR(rng, 3f, chunkSize - 3f);
                float rz = z0 + (float)RR(rng, 3f, chunkSize - 3f);
                if (GetSlope(rx, rz, 1f) > 0.55f) continue;

                int stems = (int)RR(rng, 4, 10);
                for (int s = 0; s < stems; s++)
                {
                    float px = rx + (float)RR(rng, -1.4f, 1.4f);
                    float pz = rz + (float)RR(rng, -1.4f, 1.4f);
                    float gy = GetHeight(px, pz);
                    var trs = ProceduralMesh.TRS(new Vector3(px, gy - 0.05f, pz),
                        Quaternion.Euler((float)RR(rng, -6f, 6f), (float)RR(rng, 0f, 360f), (float)RR(rng, -6f, 6f)),
                        new Vector3(1f, (float)RR(rng, 0.8f, 1.5f), 1f));
                    batch.Add(_reedTpl, trs, BiomeMap.Foliage(Biome.Swamp, (float)rng.NextDouble()));
                }
            }
        }

        // Деревья
        for (int i = 0; i < treeCount; i++)
        {
            float px = x0 + pad + (float)RR(rng, 0f, chunkSize - 2f * pad);
            float pz = z0 + pad + (float)RR(rng, 0f, chunkSize - 2f * pad);
            if (TutorialCamp.InClearing(px, pz, 3f)) continue; // M28: не заслонять Школу новичка
            if (InValleyPond(px, pz, -12f)) continue; // M31: пруд Долины новичка остаётся чистым
            float ground = GetHeight(px, pz);
            if (GetSlope(px, pz, 1f) > 0.9f) continue;

            Matrix4x4 m = ProceduralMesh.TRS(
                new Vector3(px, ground - 0.1f, pz),
                Quaternion.Euler(0f, (float)RR(rng, 0f, 360f), 0f),
                Vector3.one * (float)RR(rng, 0.75, 1.3));

            double species = rng.NextDouble();
            if (species < 0.52) // широколистное
            {
                batch.Add(_broadTrunk, m, TrunkColor(rng.NextDouble()), SurfaceCodes.Wood);
                batch.Add(rng.NextDouble() < 0.5 ? _crown1 : _crown2, m, Tint(CrownColor(rng)));
            }
            else if (species < 0.74) // хвойное
            {
                batch.Add(_coniferTrunk, m, TrunkColor(0.9), SurfaceCodes.Wood);
                batch.Add(_coniferFoliage, m, Tint(ConiferColor(rng)));
            }
            else if (species < 0.88) // мёртвое дерево
            {
                batch.Add(_broadTrunk, m, new Color(0.72f, 0.68f, 0.60f) * (float)RR(rng, 0.9f, 1.05f), SurfaceCodes.Wood);
                batch.Add(rng.NextDouble() < 0.5 ? _crown1 : _crown2, m, new Color(0.52f, 0.44f, 0.24f) * (float)RR(rng, 0.9f, 1.1f));
            }
            else // сухое дерево
            {
                batch.Add(_deadTrunk, m, new Color(0.44f, 0.38f, 0.32f) * (float)RR(rng, 0.85f, 1.1f), SurfaceCodes.Wood);
            }
        }

        // Камни кластерами
        for (int c = 0; c < rockClusters; c++)
        {
            float ccx = x0 + (float)RR(rng, 4f, chunkSize - 4f);
            float ccz = z0 + (float)RR(rng, 4f, chunkSize - 4f);
            if (TutorialCamp.InClearing(ccx, ccz, 5f)) continue; // M28: камни не мешают школе новичка
            if (InValleyPond(ccx, ccz, -12f)) continue; // M31: камни не торчат из пруда
            int per = (int)RR(rng, 3, 7);
            for (int i = 0; i < per; i++)
            {
                float px = ccx + (float)RR(rng, -2.5f, 2.5f);
                float pz = ccz + (float)RR(rng, -2.5f, 2.5f);
                float ground = GetHeight(px, pz);
                Matrix4x4 m = ProceduralMesh.TRS(
                    new Vector3(px, ground - 0.15f, pz),
                    Quaternion.Euler((float)RR(rng, -8f, 8f), (float)RR(rng, 0f, 360f), (float)RR(rng, -8f, 8f)),
                    new Vector3((float)RR(rng, 0.4f, 1.5f), (float)RR(rng, 0.3f, 1.1f), (float)RR(rng, 0.4f, 1.5f)));
                batch.Add(RockTpl[rng.Next(RockTpl.Length)], m, RockTint(RockColor(rng)), SurfaceCodes.Stone);
            }
        }

        // Кусты: кластеры сплюснутых сфер
        var bushBlob = _bushBlob;
        for (int i = 0; i < bushCount; i++)
        {
            float px = x0 + (float)RR(rng, 1f, chunkSize - 1f);
            float pz = z0 + (float)RR(rng, 1f, chunkSize - 1f);
            if (TutorialCamp.InClearing(px, pz, 1f)) continue; // M28
            if (InValleyPond(px, pz, -12f)) continue; // M31: кусты не в пруду
            float ground = GetHeight(px, pz);
            if (GetSlope(px, pz, 1f) > 0.9f) continue;

            Color col = Tint(ConiferColor(rng));
            int blobs = (int)RR(rng, 2, 4);
            for (int b = 0; b < blobs; b++)
            {
                Vector3 off = new Vector3((float)RR(rng, -0.4f, 0.4f), (float)RR(rng, 0f, 0.3f), (float)RR(rng, -0.4f, 0.4f));
                float s = (float)RR(rng, 0.35f, 0.7f);
                batch.Add(bushBlob,
                    ProceduralMesh.TRS(new Vector3(px + off.x, ground + 0.12f + off.y, pz + off.z),
                        Quaternion.Euler(0f, (float)RR(rng, 0f, 360f), 0f), Vector3.one * s),
                    col * (float)RR(rng, 0.8f, 1.15f));
            }
        }

        // Цветы: мелкие цветные кубики в траве
        for (int i = 0; i < flowerPerChunk; i++)
        {
            float px = x0 + (float)RR(rng, 1f, chunkSize - 1f);
            float pz = z0 + (float)RR(rng, 1f, chunkSize - 1f);
            float ground = GetHeight(px, pz);
            if (GetSlope(px, pz, 0.7f) > 0.7f) continue;

            float s = (float)RR(rng, 0.05f, 0.10f);
            batch.Add(_petal,
                ProceduralMesh.TRS(new Vector3(px, ground + (float)RR(rng, 0.10f, 0.30f), pz),
                    Quaternion.Euler(0f, (float)RR(rng, 0f, 360f), 0f), Vector3.one * s),
                (biome == Biome.Valley ? ValleyFlowerPalette : FlowerPalette)[rng.Next(FlowerPalette.Length)]);
        }

        // Валунные брёвна и пни
        for (int i = 0; i < logPerChunk; i++)
        {
            float px = x0 + (float)RR(rng, 2f, chunkSize - 2f);
            float pz = z0 + (float)RR(rng, 2f, chunkSize - 2f);
            if (TutorialCamp.InClearing(px, pz, 1f)) continue; // M28
            if (InValleyPond(px, pz, -12f)) continue; // M31
            float ground = GetHeight(px, pz);
            Matrix4x4 m = ProceduralMesh.TRS(
                new Vector3(px, ground + 0.14f, pz),
                Quaternion.Euler(0f, (float)RR(rng, 0f, 360f), 90f), Vector3.one);
            batch.Add(LogTpl[rng.Next(LogTpl.Length)], m, TrunkColor(rng.NextDouble()), SurfaceCodes.Wood);
        }
        for (int i = 0; i < stumpPerChunk; i++)
        {
            float px = x0 + (float)RR(rng, 2f, chunkSize - 2f);
            float pz = z0 + (float)RR(rng, 2f, chunkSize - 2f);
            if (TutorialCamp.InClearing(px, pz, 1f)) continue; // M28
            if (InValleyPond(px, pz, -12f)) continue; // M31
            float ground = GetHeight(px, pz);
            Matrix4x4 m = ProceduralMesh.TRS(
                new Vector3(px, ground - 0.05f, pz),
                Quaternion.Euler(0f, (float)RR(rng, 0f, 360f), 0f),
                Vector3.one * (float)RR(rng, 0.7f, 1.2f));
            batch.Add(_stumpTpl, m, TrunkColor(rng.NextDouble()) * 0.8f, SurfaceCodes.Wood);
        }

        // Руины/POI (Agent B): детерминированы сидом чанка; тайники лута — в RuinLoot.
        // В биоме руин построек больше: город-призрак должен выглядеть как город.
        // M28: в Долине новичка руин нет — стартовый луг чистый.
        if (biome != Biome.Valley)
        {
            int ruinSites = biome == Biome.Ruins ? 5 : 1;
            double ruinChance = biome == Biome.Ruins ? 1.0 : 0.35;
            for (int r = 0; r < ruinSites; r++)
            {
                var ruinSpots = RuinsScatter.AppendTo(batch, this, cx, cz, rng, chunkSize, ruinChance);
                RuinLoot.Instance.RegisterSpots(cx, cz, ruinSpots);

                // T-031: многоуровневые подземелья — спавним в руинах (шанс 30%)
                if (biome == Biome.Ruins && RR(rng, 0.0, 1.0) < 0.30 && ruinSpots.Count > 0)
                {
                    var spot = ruinSpots[rng.Next(0, ruinSpots.Count)];
                    Underground.SpawnDungeon(spot);
                }
            }
        }

        // Биом руин: металлолом — ржавые балки, битые плиты, кучи щебня
        if (biome == Biome.Ruins)
        {            Color rustA = new Color(0.44f, 0.25f, 0.15f);
            Color rustB = new Color(0.30f, 0.19f, 0.13f);
            Color slabC = new Color(0.44f, 0.43f, 0.40f);

            for (int c = 0; c < 12; c++)
            {
                float px = x0 + (float)RR(rng, 2f, chunkSize - 2f);
                float pz = z0 + (float)RR(rng, 2f, chunkSize - 2f);
                if (GetSlope(px, pz, 1f) > 0.85f) continue;
                float gy = GetHeight(px, pz);

                if (rng.NextDouble() < 0.55)
                {
                    // балка/труба, торчащая из земли под случайным углом
                    batch.Add(_beamTpl, ProceduralMesh.TRS(
                        new Vector3(px, gy + (float)RR(rng, 0.1f, 0.5f), pz),
                        Quaternion.Euler((float)RR(rng, -30f, 30f), (float)RR(rng, 0f, 360f), (float)RR(rng, -75f, 75f)),
                        new Vector3((float)RR(rng, 0.8f, 1.4f), (float)RR(rng, 2.4f, 4.2f), (float)RR(rng, 0.8f, 1.4f))),
                        Color.Lerp(rustA, rustB, (float)rng.NextDouble()));
                }
                else
                {
                    // вывороченная плита мостовой
                    batch.Add(_slabTpl, ProceduralMesh.TRS(
                        new Vector3(px, gy + 0.06f, pz),
                        Quaternion.Euler((float)RR(rng, -6f, 6f), (float)RR(rng, 0f, 360f), (float)RR(rng, -6f, 6f)),
                        new Vector3((float)RR(rng, 1.4f, 2.4f), 0.18f, (float)RR(rng, 1.4f, 2.4f))),
                        slabC * (float)RR(rng, 0.85f, 1.1f));
                }

                // щебень вокруг
                int rubble = (int)RR(rng, 2, 5);
                for (int i = 0; i < rubble; i++)
                {
                    float rx2 = px + (float)RR(rng, -2f, 2f);
                    float rz2 = pz + (float)RR(rng, -2f, 2f);
                    float s = (float)RR(rng, 0.12f, 0.42f);
                    batch.Add(_slabTpl, ProceduralMesh.TRS(
                        new Vector3(rx2, GetHeight(rx2, rz2) + s * 0.35f, rz2),
                        Quaternion.Euler((float)RR(rng, 0f, 45f), (float)RR(rng, 0f, 360f), (float)RR(rng, 0f, 45f)),
                        Vector3.one * s),
                        Color.Lerp(slabC, rustB, (float)rng.NextDouble() * 0.5f));
                }
            }
        }

        // Сердце города-призрака: обрушенная башня-храм и тайник в центре якоря руин
        if (BiomeMap.RuinsAnchor.x >= x0 && BiomeMap.RuinsAnchor.x < x0 + chunkSize &&
            BiomeMap.RuinsAnchor.y >= z0 && BiomeMap.RuinsAnchor.y < z0 + chunkSize)
        {
            BuildRuinsCore(batch, rng);
            var coreSpots = new List<Vector3>
            {
                new Vector3(BiomeMap.RuinsAnchor.x + 2.5f, GetHeight(BiomeMap.RuinsAnchor.x + 2.5f, BiomeMap.RuinsAnchor.y + 1.5f),
                            BiomeMap.RuinsAnchor.y + 1.5f)
            };
            RuinLoot.Instance.RegisterSpots(cx, cz, coreSpots);
        }

        var mesh = batch.Build("PropsChunk");
        chunk.meshes.Add(mesh);
        var go = new GameObject("Props");
        go.transform.SetParent(chunk.root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = WhiteMat();
    }

    /// <summary>
    /// Центральный монумент города-призрака: кольцо битых плит, четыре обломанные
    /// колонны, трёхъярусная рухнувшая башня и ржавые балки. Арена стража руин.
    /// </summary>
    private void BuildRuinsCore(ProceduralMesh.Batch batch, System.Random rng)
    {
        float cx = BiomeMap.RuinsAnchor.x;
        float cz = BiomeMap.RuinsAnchor.y;
        float ground = GetHeight(cx, cz);

        Color stone = new Color(0.46f, 0.44f, 0.41f);
        Color stoneDark = new Color(0.31f, 0.30f, 0.28f);
        Color rust = new Color(0.42f, 0.24f, 0.14f);

        // Кольцо битых плит — основание площади
        const int ring = 16;
        for (int i = 0; i < ring; i++)
        {
            float a = i / (float)ring * Mathf.PI * 2f;
            float r = 12f + (float)RR(rng, -0.5f, 0.5f);
            float px = cx + Mathf.Cos(a) * r;
            float pz = cz + Mathf.Sin(a) * r;
            float g = GetHeight(px, pz);
            float h = (float)RR(rng, 0.5f, 1.4f);
            batch.Add(_slabTpl, ProceduralMesh.TRS(
                new Vector3(px, g + h * 0.4f, pz),
                Quaternion.Euler((float)RR(rng, -6f, 6f), a * Mathf.Rad2Deg + 90f, (float)RR(rng, -6f, 6f)),
                new Vector3(2.4f, h, 0.55f)), stone * (float)RR(rng, 0.85f, 1.05f), SurfaceCodes.Stone);
        }

        // Четыре обломанные колонны по углам площади
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
            float px = cx + Mathf.Cos(a) * 7.5f;
            float pz = cz + Mathf.Sin(a) * 7.5f;
            float g = GetHeight(px, pz);
            float h = (float)RR(rng, 2.6f, 4.6f);
            Quaternion rot = Quaternion.Euler((float)RR(rng, -4f, 4f), (float)RR(rng, 0f, 360f), (float)RR(rng, -4f, 4f));
            batch.Add(_beamTpl, ProceduralMesh.TRS(new Vector3(px, g - 0.1f, pz), rot, new Vector3(4f, h, 4f)), stone, SurfaceCodes.Stone);
            batch.Add(_slabTpl, ProceduralMesh.TRS(new Vector3(px, g + h - 0.1f, pz), rot, new Vector3(1.2f, 0.2f, 1.2f)), stoneDark, SurfaceCodes.Stone);
        }

        // Центральная башня: три яруса, каждый со своим смещением — «рухнула»
        float y = ground;
        float w = 4.6f;
        for (int tier = 0; tier < 3; tier++)
        {
            float h = tier == 0 ? 3.6f : tier == 1 ? 2.4f : 1.6f;
            float px = cx + (float)RR(rng, -0.7f, 0.7f);
            float pz = cz + (float)RR(rng, -0.7f, 0.7f);
            batch.Add(_slabTpl, ProceduralMesh.TRS(
                new Vector3(px, y + h * 0.5f, pz),
                Quaternion.Euler(0f, (float)RR(rng, 0f, 40f), (float)RR(rng, -2f, 2f)),
                new Vector3(w, h, w * 0.8f)), tier == 0 ? stone : stoneDark, SurfaceCodes.Stone);
            y += h;
            w *= 0.7f;
        }

        // Ржавые балки, прислонённые к башне
        for (int i = 0; i < 6; i++)
        {
            float a = (float)RR(rng, 0f, Mathf.PI * 2f);
            float r = (float)RR(rng, 3.5f, 6.5f);
            float px = cx + Mathf.Cos(a) * r;
            float pz = cz + Mathf.Sin(a) * r;
            batch.Add(_beamTpl, ProceduralMesh.TRS(
                new Vector3(px, GetHeight(px, pz) + 0.2f, pz),
                Quaternion.Euler((float)RR(rng, 20f, 45f), a * Mathf.Rad2Deg, (float)RR(rng, -20f, 20f)),
                new Vector3(0.8f, (float)RR(rng, 3.5f, 5.5f), 0.8f)), rust, SurfaceCodes.Wood);
        }

        // Трофейный сундук у подножия башни — видно, ради чего лезть к боссу
        float chx = cx + 2.5f;
        float chz = cz + 1.5f;
        float cg = GetHeight(chx, chz);
        Quaternion chestRot = Quaternion.Euler(0f, 25f, 0f);
        batch.Add(_slabTpl, ProceduralMesh.TRS(new Vector3(chx, cg + 0.24f, chz), chestRot, new Vector3(0.85f, 0.48f, 0.6f)), new Color(0.40f, 0.26f, 0.15f), SurfaceCodes.Wood);
        batch.Add(_slabTpl, ProceduralMesh.TRS(new Vector3(chx, cg + 0.5f, chz), chestRot, new Vector3(0.9f, 0.06f, 0.65f)), new Color(0.78f, 0.62f, 0.2f));
    }

    /// <summary>Трава чанка: в джунглях гуще, в скалах почти нет.</summary>
    private void BuildGrassChunk(Chunk chunk, int cx, int cz, System.Random rng)
    {
        Biome biome = BiomeMap.At((cx + 0.5f) * chunkSize, (cz + 0.5f) * chunkSize);
        int blades = Mathf.RoundToInt(grassPerChunk * Mathf.Clamp(BiomeMap.Vegetation(biome), 0.2f, 2f));
        var mesh = GrassScatter.BuildChunkMesh(this, cx * chunkSize, cz * chunkSize, chunkSize, rng, blades);
        chunk.meshes.Add(mesh);
        var go = new GameObject("Grass");
        go.transform.SetParent(chunk.root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = GrassMat();
    }

    // ---------------- материалы/шаблоны ----------------

    private static Material WhiteMat()
    {
        if (_whiteMat == null) _whiteMat = GameShaders.CreateMaterial(Color.white);
        return _whiteMat;
    }

    private static Material _grassMat;

    /// <summary>M37: трава использует отдельный шейдер с ветром (Grass.shader).</summary>
    private static Material GrassMat()
    {
        if (_grassMat == null) _grassMat = GameShaders.CreateGrassMaterial(Color.white);
        return _grassMat;
    }

    private static Material CloudShadowMat()
    {
        if (_cloudShadowMat == null) _cloudShadowMat = GameShaders.CreateCloudShadowMaterial();
        return _cloudShadowMat;
    }

    private static void EnsureTemplates()
    {
        if (_templatesBuilt) return;
        _templatesBuilt = true;

        _broadTrunk = MakeBroadleafTrunk();
        _crown1 = MakeCrownCluster(1);
        _crown2 = MakeCrownCluster(2);
        _coniferTrunk = ProceduralMesh.TaperedCylinder(8, 0.16f, 0.03f, 4.6f, 2);
        _coniferFoliage = MakeConiferFoliage();
        _deadTrunk = MakeDeadTrunk();
        _bushBlob = MakeBushBlob();
        _petal = ProceduralMesh.Prim(PrimitiveType.Cube);
        _stumpTpl = ProceduralMesh.TaperedCylinder(8, 0.30f, 0.22f, 0.6f, 1);
        _reedTpl = ProceduralMesh.TaperedCylinder(4, 0.025f, 0.006f, 1.25f, 1);
        _beamTpl = ProceduralMesh.TaperedCylinder(4, 0.09f, 0.09f, 1f, 1);   // ржавая балка (масштаб по Y — длина)
        _slabTpl = ProceduralMesh.Prim(PrimitiveType.Cube);                  // плита/щебень
        for (int i = 0; i < RockTpl.Length; i++) RockTpl[i] = MakeRockMesh();
        LogTpl[0] = ProceduralMesh.TaperedCylinder(7, 0.16f, 0.11f, 2.4f, 1);
        LogTpl[1] = ProceduralMesh.TaperedCylinder(7, 0.16f, 0.11f, 3.2f, 1);
    }

    private static readonly Color[] FlowerPalette =
    {
        new Color(0.72f, 0.60f, 0.30f),  // сухая солома
        new Color(0.60f, 0.45f, 0.22f),  // выжженная охра
        new Color(0.78f, 0.72f, 0.55f),  // бледная пыль
        new Color(0.55f, 0.35f, 0.20f),  // ржавчина
        new Color(0.45f, 0.42f, 0.25f),  // сухая олива
    };

    // M28: цветы Долины новичка — яркий луг (мак, васильки, лютики, ромашки)
    private static readonly Color[] ValleyFlowerPalette =
    {
        new Color(0.88f, 0.32f, 0.26f),
        new Color(0.42f, 0.52f, 0.88f),
        new Color(0.95f, 0.82f, 0.32f),
        new Color(0.94f, 0.93f, 0.88f),
        new Color(0.72f, 0.46f, 0.82f),
    };

    // ---------------- рельеф (детерминированный, бесконечный) ----------------

    /// <summary>
    /// Высота рельефа в точке (фрактальный шум Перлина, 4 октавы + плато + вади).
    /// Чистая функция координат — любой чанк восстанавливается идентично.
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

        float t = Mathf.Clamp01((n - 0.35f) / 0.55f);
        float h = t * heightScale - 2f;

        // Эродированные плато/мезы: террасы с пологими подъёмниками (мир проходим)
        float plateau = Mathf.PerlinNoise(x * 0.008f + 500f, z * 0.008f + 900f);
        plateau = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.50f, 0.72f, plateau));
        if (plateau > 0.01f)
        {
            float stepSize = 2.2f;
            float fr = h / stepSize;
            float fl = Mathf.Floor(fr);
            float ft = fr - fl;
            float riser = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.75f, ft));
            float terraced = (fl + riser) * stepSize + stepSize * 0.5f;
            h = Mathf.Lerp(h, terraced, plateau * 0.85f);
        }

        // Сухие русла (вади): пологие стенки, спуск/подъём возможен
        float wadiNoise = Mathf.PerlinNoise(x * 0.014f + 777f, z * 0.014f + 333f);
        float wadi = 1f - Mathf.Abs(wadiNoise * 2f - 1f);
        wadi = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.97f, wadi));
        h -= wadi * 2.4f;

        // Биомы: джунгли — низины с водой, скалы — приподнятый рваный камень
        Biome biome = BiomeMap.At(x, z);
        h += BiomeMap.HeightBias(biome);

        float rugged = (Mathf.PerlinNoise(x * 0.055f + 53f, z * 0.055f + 91f) - 0.5f)
                     + 0.5f * (Mathf.PerlinNoise(x * 0.17f + 17f, z * 0.17f + 33f) - 0.5f);
        h += rugged * BiomeMap.Ruggedness(biome) * 4f;

        // M33: более сложный рельеф — крупные подъёмы/низины в масштабе биомов, гряды и рябь
        float macro = Mathf.PerlinNoise(x * 0.0017f + 613f, z * 0.0017f + 29f) - 0.5f;
        float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.0062f + 283f, z * 0.0062f + 157f) * 2f - 1f);
        h += macro * 5.2f;
        float ridgeAmp = biome == Biome.Canyon || biome == Biome.Rocks ? 3.6f
                       : biome == Biome.Desert || biome == Biome.Ash ? 1.8f : 1.0f;
        h += (ridge - 0.55f) * ridgeAmp;
        if (biome == Biome.Desert)
        {
            // песчаные дюны с извилистым гребнем
            float duneWarp = Mathf.PerlinNoise(x * 0.018f + 7f, z * 0.018f + 23f) * 4.5f;
            h += Mathf.Sin((x + z * 0.4f) * 0.09f + duneWarp) * 0.55f;
        }
        else if (biome == Biome.Swamp || biome == Biome.Jungle)
        {
            // кочки и перепады низин
            h += (Mathf.PerlinNoise(x * 0.032f + 91f, z * 0.032f + 43f) - 0.5f) * (biome == Biome.Swamp ? 1.4f : 0.9f);
        }
        else if (biome == Biome.Salt)
        {
            // почти плоская соляная корка с лёгкой рябью
            h += (Mathf.PerlinNoise(x * 0.045f + 131f, z * 0.045f + 67f) - 0.5f) * 0.35f;
        }

        // M28: Долина новичка — пологая чаша с мягкими волнами (чистая функция расстояния от старта).
        // Радиус долины не масштабируется: это компактная обучающая зона у старта.
        // Сглаживаем плавно до 185 м, чтобы на границе долины не было обрывов.
        float valleyDist = Mathf.Sqrt(x * x + z * z);
        if (valleyDist < 185f)
        {
            float valleyW = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(95f, 185f, valleyDist));
            float valleyWave = Mathf.PerlinNoise(x * 0.028f + 41f, z * 0.028f + 83f) * 1.1f
                             + Mathf.Sin(x * 0.05f) * 0.15f;
            h = Mathf.Lerp(h, 2.4f + valleyWave - 0.55f, valleyW);

            // M31: чаша пруда в Долине новичка (дно ниже уровня воды — можно плавать)
            float pdx = x - ValleyPondX, pdz = z - ValleyPondZ;
            float pd = Mathf.Sqrt(pdx * pdx + pdz * pdz);
            if (pd < ValleyPondRadius)
            {
                float pk = Mathf.Clamp01(1f - pd / ValleyPondRadius);
                float bowl = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(pk * 1.45f));
                h -= bowl * 11.5f * valleyW;
            }
        }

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
    /// Цвет поверхности: у каждого биома своя палитра — выжженная охра пустоши,
    /// серый гранит скал, тёмная мокрая земля и мох джунглей.
    /// </summary>
    private Color ColorFor(float height, float slope, float x, float z)
    {
        Biome biome = BiomeMap.At(x, z);
        float macro = Mathf.PerlinNoise(x * 0.02f + 311f, z * 0.02f + 77f);

        Color c = BiomeMap.Ground(biome, macro);

        // Камень на склонах
        c = Color.Lerp(c, BiomeMap.Rock(biome), Mathf.Clamp01((slope - 0.4f) / 0.8f));

        // Скалы: крупные каменные пятна на плоских участках
        if (biome == Biome.Rocks)
        {
            float patch = Mathf.PerlinNoise(x * 0.09f + 71f, z * 0.09f + 19f);
            if (patch > 0.58f)
                c = Color.Lerp(c, BiomeMap.Rock(biome) * 0.92f, (patch - 0.58f) / 0.42f * 0.75f);
        }

        // Джунгли: мокрая земля у воды
        if (biome == Biome.Jungle && height < WaterLevel + 0.8f)
            c = Color.Lerp(c, new Color(0.20f, 0.22f, 0.14f), 0.65f);

        // Вершины светлее, низины темнее — одинаково для всех биомов
        float shade = Mathf.Lerp(0.82f, 1.12f, Mathf.Clamp01((height + 4f) / 22f));
        c *= shade;

        // Детерминированная вариация оттенка (без Random — иначе чанки бы "мерцали")
        float v = 0.94f + 0.12f * Mathf.PerlinNoise(x * 3.1f + 7.7f, z * 3.3f - 4.1f);

        // Альфа = код биома (0..4): шейдер по нему выбирает рисунок поверхности
        // (дюны пустоши, трещины скал, мох джунглей, тина болота, плиты руин).
        // У пропсов альфа 1 — детализация выключена.
        float biomeCode = biome == Biome.Rocks ? 1f : biome == Biome.Jungle ? 2f
                        : biome == Biome.Swamp ? 3f : biome == Biome.Ruins ? 4f
                        : biome == Biome.Valley ? 2f : 0f; // M28: долина — трава/мох
        return new Color(c.r * v, c.g * v, c.b * v, biomeCode / 5f);
    }

    /// <summary>Биом в точке (для спавна, миникарты и диагностики).</summary>
    public Biome BiomeAt(float x, float z) => BiomeMap.At(x, z);

    /// <summary>
    /// M27: минимальная высота в радиусе — постройки сажаем на самый низкий угол фундамента,
    /// иначе на склоне часть стен/столбов «висит» в воздухе.
    /// </summary>
    public float MinHeightAround(float x, float z, float radius)
    {
        float min = GetHeight(x, z);
        for (int i = 0; i < 12; i++)
        {
            float a = i / 12f * Mathf.PI * 2f;
            float h = GetHeight(x + Mathf.Cos(a) * radius, z + Mathf.Sin(a) * radius);
            if (h < min) min = h;
        }
        return min;
    }

    /// <summary>M27: перепад высот в радиусе — фильтр «слишком косых» площадок для POI/лагерей.</summary>
    public float HeightSpread(float x, float z, float radius)
    {
        float min = GetHeight(x, z), max = min;
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f;
            float h = GetHeight(x + Mathf.Cos(a) * radius, z + Mathf.Sin(a) * radius);
            if (h < min) min = h;
            if (h > max) max = h;
        }
        return max - min;
    }
    /// <summary>Цвет поверхности для миникарты: быстро, без расчёта склона.</summary>
    public Color SurfaceColorAt(float x, float z)
    {
        float h = GetHeight(x, z);
        Biome biome = BiomeMap.At(x, z);
        float macro = Mathf.PerlinNoise(x * 0.02f + 311f, z * 0.02f + 77f);
        Color c = BiomeMap.Ground(biome, macro);

        if (h < WaterLevel)
        {
            // M31/B-84: сине-бирюзовая вода на картах M/N, глубже — темнее
            float depth = Mathf.Clamp01((WaterLevel - h) / 3f);
            return new Color(0.10f, 0.42f, 0.60f) * Mathf.Lerp(1.0f, 0.55f, depth);
        }

        float shade = Mathf.Lerp(0.80f, 1.15f, Mathf.Clamp01((h + 4f) / 22f));
        return c * shade;
    }

    /// <summary>M31: 5-й перцентиль высот по большой области мира — единый уровень океана/озёр.</summary>
    private float ComputeWaterLevel()
    {
        const int samples = 64;
        const float scanHalf = 600f;
        var heights = new List<float>(samples * samples);
        for (int z = 0; z < samples; z++)
            for (int x = 0; x < samples; x++)
            {
                float wx = -scanHalf + 2f * scanHalf * x / (samples - 1f);
                float wz = -scanHalf + 2f * scanHalf * z / (samples - 1f);
                // M31: пруд Долины новичка не должен занижать глобальный уровень воды
                if (InValleyPond(wx, wz, 6f)) continue;
                heights.Add(GetHeight(wx, wz));
            }
        heights.Sort();
        int idx = Mathf.Clamp((int)(heights.Count * 0.05f), 0, heights.Count - 1);
        return heights[idx];
    }

    /// <summary>Вода: большая плоскость на уровне воды; следует за игроком (см. Update).</summary>
    private void BuildWater()
    {
        const int n = 96;
        int vps = n + 1;
        float half = 600f;
        float step = half * 2f / n;

        var verts = new Vector3[vps * vps];
        var cols = new Color[vps * vps];
        var tris = new int[n * n * 6];

        for (int z = 0; z < vps; z++)
            for (int x = 0; x < vps; x++)
            {
                int i = z * vps + x;
                verts[i] = new Vector3(-half + x * step, 0f, -half + z * step);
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

        var mesh = new Mesh { name = "WaterSurface", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetColors(cols);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        var go = new GameObject("Water");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateWaterMaterial();
        _water = go.transform;
    }

    // ---------------- палитра/шаблоны пропов ----------------

    private static Color TrunkColor(double v) => Color.Lerp(new Color(0.38f, 0.26f, 0.16f), new Color(0.27f, 0.18f, 0.11f), (float)v);
    private static Color CrownColor(System.Random rng)
    {
        double v = rng.NextDouble();
        Color dry = Color.Lerp(new Color(0.56f, 0.46f, 0.22f), new Color(0.40f, 0.35f, 0.19f), (float)v);
        if (rng.NextDouble() < 0.10) dry = new Color(0.58f, 0.38f, 0.16f);
        return dry * (float)RR(rng, 0.9, 1.1);
    }
    private static Color ConiferColor(System.Random rng) => new Color(0.34f, 0.35f, 0.19f) * (float)RR(rng, 0.85, 1.15);
    private static Color RockColor(System.Random rng) => new Color(0.46f, 0.44f, 0.41f) * (float)RR(rng, 0.8, 1.15);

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
            ProceduralMesh.TRS(new Vector3(-0.10f, 2.75f, -0.06f), Quaternion.Euler(-15f, 0f, 45f), Vector3.one), Color.white);
        return batch.Build("BroadleafTrunk");
    }

    /// <summary>Крона: кластер из 6 случайно деформированных сфер.</summary>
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

    /// <summary>Хвоя: четыре яруса конусов.</summary>
    private static Mesh MakeConiferFoliage()
    {
        var batch = new ProceduralMesh.Batch();
        batch.Add(ProceduralMesh.TaperedCylinder(9, 1.15f, 0.02f, 1.5f, 1), ProceduralMesh.TRS(new Vector3(0f, 1.1f, 0f), Quaternion.identity, Vector3.one), Color.white);
        batch.Add(ProceduralMesh.TaperedCylinder(9, 0.90f, 0.02f, 1.35f, 1), ProceduralMesh.TRS(new Vector3(0f, 2.2f, 0f), Quaternion.Euler(0f, 25f, 0f), Vector3.one), Color.white);
        batch.Add(ProceduralMesh.TaperedCylinder(9, 0.65f, 0.02f, 1.2f, 1), ProceduralMesh.TRS(new Vector3(0f, 3.2f, 0f), Quaternion.Euler(0f, 50f, 0f), Vector3.one), Color.white);
        batch.Add(ProceduralMesh.TaperedCylinder(9, 0.35f, 0.02f, 0.9f, 1), ProceduralMesh.TRS(new Vector3(0f, 4.1f, 0f), Quaternion.identity, Vector3.one), Color.white);
        return batch.Build("ConiferFoliage");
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