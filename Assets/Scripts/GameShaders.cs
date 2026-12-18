using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Загружает шейдеры из папки Resources.
///
/// WHY: в билдах Unity вырезает неиспользуемые шейдеры (shader stripping),
/// поэтому Shader.Find("Standard") в собранной игре возвращает null, и все
/// материалы получаются невалидными -> чёрный/пустой экран. Ассеты из Resources
/// не вырезаются никогда, поэтому путь через Resources.Load надёжнее.
/// </summary>
public static class GameShaders
{
    private static Shader _diffuse;
    private static Shader _unlit;
    private static Shader _water;
    private static Shader _sky;
    private static Shader _cloudShadow;

    /// <summary>Основной шейдер прототипа (Lambert + вершинные цвета + туман).</summary>
    public static Shader Diffuse
    {
        get
        {
            if (_diffuse == null)
            {
                _diffuse = Resources.Load<Shader>("Shaders/SimpleDiffuse");
                if (_diffuse == null)
                {
                    Debug.LogError("[GameShaders] Шейдер Shaders/SimpleDiffuse не найден в Resources! Проверьте Assets/Resources/Shaders/SimpleDiffuse.shader");
                    _diffuse = Shader.Find("Standard"); // запасной вариант (в редакторе сработает)
                }
            }
            return _diffuse;
        }
    }

    /// <summary>Неосвещаемый шейдер (свечение/эмиссия): вершинный цвет без света.</summary>
    public static Shader Unlit
    {
        get
        {
            if (_unlit == null)
            {
                _unlit = Resources.Load<Shader>("Shaders/Unlit");
                if (_unlit == null) _unlit = Diffuse;
            }
            return _unlit;
        }
    }

    /// <summary>Полупрозрачная вода без освещения.</summary>
    public static Shader Water
    {
        get
        {
            if (_water == null)
            {
                _water = Resources.Load<Shader>("Shaders/Water");
                if (_water == null) _water = Diffuse;
            }
            return _water;
        }
    }

    /// <summary>Создаёт материал основным шейдером прототипа с указанным цветом.</summary>
    public static Material CreateMaterial(Color color)
    {
        var mat = new Material(Diffuse) { color = color };
        BindTerrainTextures(mat);
        return mat;
    }

    // ----- растровые текстуры земли -----

    private static Texture2D[] _terrainTex;
    private static Texture2D[] _terrainNormals;
    private static readonly string[] TerrainNames = { "sand", "rock", "grass", "mud", "ruins" };

    private static Texture2D[] _propTex;
    private static readonly string[] PropNames = { "wood", "stone", "roof", "plaster" };

    /// <summary>Сколько карт нормалей земли загружено (для [DIAG]).</summary>
    public static int TerrainNormalCount
    {
        get
        {
            if (_terrainNormals == null) return 0;
            int n = 0;
            foreach (var t in _terrainNormals) if (t != null) n++;
            return n;
        }
    }

    /// <summary>Сколько текстур земли загружено (для [DIAG]).</summary>
    public static int TerrainTextureCount
    {
        get
        {
            if (_terrainTex == null) return 0;
            int n = 0;
            foreach (var t in _terrainTex) if (t != null) n++;
            return n;
        }
    }

    /// <summary>Сколько текстур построек загружено (для [DIAG]).</summary>
    public static int PropTextureCount
    {
        get
        {
            if (_propTex == null) return 0;
            int n = 0;
            foreach (var t in _propTex) if (t != null) n++;
            return n;
        }
    }

    /// <summary>Навесить 5 PNG-текстур биомов на мировой материал.</summary>
    private static void BindTerrainTextures(Material m)
    {
        if (_terrainTex == null)
        {
            _terrainTex = new Texture2D[TerrainNames.Length];
            for (int i = 0; i < TerrainNames.Length; i++)
            {
                _terrainTex[i] = Resources.Load<Texture2D>("Textures/Terrain/" + TerrainNames[i]);
                if (_terrainTex[i] == null)
                    Debug.LogWarning($"[GameShaders] нет текстуры земли: {TerrainNames[i]} (ожидалась Assets/Resources/Textures/Terrain/{TerrainNames[i]}.png)");
            }
        }

        if (_propTex == null)
        {
            _propTex = new Texture2D[PropNames.Length];
            for (int i = 0; i < PropNames.Length; i++)
            {
                _propTex[i] = Resources.Load<Texture2D>("Textures/Props/" + PropNames[i]);
                if (_propTex[i] == null)
                    Debug.LogWarning($"[GameShaders] нет текстуры постройки: {PropNames[i]} (ожидалась Assets/Resources/Textures/Props/{PropNames[i]}.png)");
            }
        }

        if (_terrainNormals == null)
        {
            _terrainNormals = new Texture2D[TerrainNames.Length];
            for (int i = 0; i < TerrainNames.Length; i++)
                _terrainNormals[i] = Resources.Load<Texture2D>("Textures/Terrain/" + TerrainNames[i] + "_n");
        }

        if (m.HasProperty("_SandTex")) m.SetTexture("_SandTex", _terrainTex[0]);
        if (m.HasProperty("_RockTex")) m.SetTexture("_RockTex", _terrainTex[1]);
        if (m.HasProperty("_GrassTex")) m.SetTexture("_GrassTex", _terrainTex[2]);
        if (m.HasProperty("_MudTex")) m.SetTexture("_MudTex", _terrainTex[3]);
        if (m.HasProperty("_RuinsTex")) m.SetTexture("_RuinsTex", _terrainTex[4]);
        if (m.HasProperty("_TexScale")) m.SetFloat("_TexScale", 0.08f);

        if (m.HasProperty("_WoodTex")) m.SetTexture("_WoodTex", _propTex[0]);
        if (m.HasProperty("_StoneTex")) m.SetTexture("_StoneTex", _propTex[1]);
        if (m.HasProperty("_RoofTex")) m.SetTexture("_RoofTex", _propTex[2]);
        if (m.HasProperty("_PlasterTex")) m.SetTexture("_PlasterTex", _propTex[3]);
        if (m.HasProperty("_PropScale")) m.SetFloat("_PropScale", 0.45f);

        if (m.HasProperty("_SandN")) m.SetTexture("_SandN", _terrainNormals[0]);
        if (m.HasProperty("_RockN")) m.SetTexture("_RockN", _terrainNormals[1]);
        if (m.HasProperty("_GrassN")) m.SetTexture("_GrassN", _terrainNormals[2]);
        if (m.HasProperty("_MudN")) m.SetTexture("_MudN", _terrainNormals[3]);
        if (m.HasProperty("_RuinsN")) m.SetTexture("_RuinsN", _terrainNormals[4]);
        if (m.HasProperty("_TerrainBump")) m.SetFloat("_TerrainBump", 1.1f);
    }

    // ----- персонаж: процедурная «текстура» ткани и металла -----

    private static Shader _character;

    /// <summary>Шейдер персонажа (одежда/броня/кожа) из Resources.</summary>
    public static Shader Character
    {
        get
        {
            if (_character == null)
            {
                _character = Resources.Load<Shader>("Shaders/Character");
                if (_character == null) _character = Diffuse;
            }
            return _character;
        }
    }

    /// <summary>Материал персонажа: detail 0 — ткань, 0.25 — кожа, 0.5 — кожа лица,
    /// 0.75 — дерево, 1 — металл. Текстура — растровый PNG из Resources.</summary>
    public static Material CreateCharacterMaterial(Color color, float detail)
    {
        var mat = new Material(Character) { color = color };
        string texName = detail >= 0.9f ? "metal"
                       : detail >= 0.65f ? "wood"
                       : detail >= 0.4f ? "skin"
                       : detail >= 0.15f ? "leather"
                       : "cloth";
        var tex = CharacterTexture(texName);
        if (tex != null) mat.mainTexture = tex;

        // Карта нормалей той же поверхности (cloth_n, metal_n, ...)
        var ntex = CharacterTexture(texName + "_n");
        if (ntex != null && mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", ntex);
        if (mat.HasProperty("_BumpScale"))
            mat.SetFloat("_BumpScale", detail >= 0.9f ? 0.90f
                                      : detail >= 0.65f ? 0.90f
                                      : detail >= 0.4f ? 0.60f
                                      : detail >= 0.15f ? 1.20f
                                      : 1.40f);

        if (mat.HasProperty("_Spec"))
            mat.SetFloat("_Spec", detail >= 0.9f ? 0.65f : detail >= 0.65f ? 0.08f : 0.03f);
        return mat;
    }

    /// <summary>Материал меха (волки): растровая текстура fur и её карта нормалей.</summary>
    public static Material CreateFurMaterial(Color color)
    {
        var mat = new Material(Character) { color = color };
        var tex = CharacterTexture("fur");
        if (tex != null) mat.mainTexture = tex;
        var ntex = CharacterTexture("fur_n");
        if (ntex != null && mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", ntex);
        if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.0f);
        if (mat.HasProperty("_Spec")) mat.SetFloat("_Spec", 0.02f);
        return mat;
    }

    private static readonly Dictionary<string, Texture2D> _charTextures = new Dictionary<string, Texture2D>();

    /// <summary>Сколько альбедо-текстур персонажа загружено (для [DIAG]; карты нормалей не считаются).</summary>
    public static int CharacterTextureCount
    {
        get
        {
            int n = 0;
            foreach (var kv in _charTextures)
                if (kv.Value != null && !kv.Key.EndsWith("_n")) n++;
            return n;
        }
    }

    private static Texture2D CharacterTexture(string name)
    {
        Texture2D tex;
        if (_charTextures.TryGetValue(name, out tex) && tex != null) return tex;
        tex = Resources.Load<Texture2D>("Textures/Character/" + name);
        if (tex == null)
            Debug.LogWarning($"[GameShaders] нет текстуры персонажа: {name} (ожидалась Assets/Resources/Textures/Character/{name}.png)");
        _charTextures[name] = tex;
        return tex;
    }

    /// <summary>Материал без освещения (светящиеся цифры уровня).</summary>
    public static Material CreateUnlitMaterial(Color color)
    {
        return new Material(Unlit) { color = color };
    }

    /// <summary>Шейдер неба/облаков (без тумана).</summary>
    public static Shader Sky
    {
        get
        {
            if (_sky == null)
            {
                _sky = Resources.Load<Shader>("Shaders/Sky");
                if (_sky == null) _sky = Diffuse;
            }
            return _sky;
        }
    }

    /// <summary>Материал воды (M31: явная сине-бирюзовая палитра; рисуется после мира).</summary>
    public static Material CreateWaterMaterial()
    {
        var mat = new Material(Water);
        mat.SetColor("_Color", new Color(0.10f, 0.42f, 0.58f, 0.74f));
        mat.SetColor("_ShallowColor", new Color(0.22f, 0.66f, 0.76f, 1f));
        mat.renderQueue = 3010;
        return mat;
    }

    /// <summary>Мягкие тени от облаков (процедурный fbm-шум, прозрачный).</summary>
    public static Shader CloudShadow
    {
        get
        {
            if (_cloudShadow == null)
            {
                _cloudShadow = Resources.Load<Shader>("Shaders/CloudShadow");
                if (_cloudShadow == null) _cloudShadow = Diffuse;
            }
            return _cloudShadow;
        }
    }

    /// <summary>Материал теней от облаков.</summary>
    public static Material CreateCloudShadowMaterial()
    {
        return new Material(CloudShadow);
    }

    /// <summary>Материал неба/облаков.</summary>
    public static Material CreateSkyMaterial(Color color)
    {
        return new Material(Sky) { color = color };
    }

    /// <summary>
    /// Гарантирует, что у меша есть вершинный цветовой канал (белый).
    /// Шейдер умножает итоговый цвет на COLOR; если канала нет, может выйти
    /// чёрный или мусорный результат. У процедурных мешов (terrain) канал уже есть.
    /// </summary>
    public static void EnsureWhiteVertexColors(Mesh mesh)
    {
        if (mesh == null) return;

        var existing = mesh.colors;
        if (existing != null && existing.Length > 0) return; // канал уже есть — не трогаем

        int count = mesh.vertexCount;
        var white = new Color[count];
        for (int i = 0; i < count; i++) white[i] = Color.white;
        mesh.colors = white;
    }
    // ----- Частицы (пыль, кровь, буря) -----

    private static Shader _particles;
    private static Material _softParticleMat;

    /// <summary>Шейдер частиц из Resources (в билде не вырезается).</summary>
    public static Shader Particles
    {
        get
        {
            if (_particles == null)
            {
                _particles = Resources.Load<Shader>("Shaders/Particles");
                if (_particles == null) _particles = Unlit; // запасной вариант
            }
            return _particles;
        }
    }

    /// <summary>
    /// Общий материал частиц с мягким круглым пятном: в билде стандартный
    /// материал частиц может быть вырезан — тогда частицы рисуются розовыми квадратами.
    /// </summary>
    public static Material SoftParticleMaterial()
    {
        if (_softParticleMat == null)
        {
            _softParticleMat = new Material(Particles) { color = Color.white };
            _softParticleMat.mainTexture = SoftCircle(64);
        }
        return _softParticleMat;
    }

    /// <summary>Радиальное мягкое пятно (альфа от центра к краю).</summary>
    private static Texture2D SoftCircle(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        var px = new Color32[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a; // мягкий край
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }

        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }
}
