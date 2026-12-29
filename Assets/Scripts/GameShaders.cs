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
    private static Texture2D[] _terrainTex2;
    private static Texture2D[] _terrainNormals2;
    private static Texture2D[] _terrainPacked;
    private static Texture2D[] _terrainPacked2;
    private static readonly string[] TerrainNames = { "sand", "rock", "grass", "mud", "ruins" };
    private static readonly string[] TerrainProps = { "Sand", "Rock", "Grass", "Mud", "Ruins" };

    private static Texture2D[] _propTex;
    private static Texture2D[] _propNormals;
    private static Texture2D[] _propTex2;
    private static Texture2D[] _propNormals2;
    private static Texture2D[] _propPacked;
    private static Texture2D[] _propPacked2;
    private static readonly string[] PropNames = { "wood", "stone", "roof", "plaster" };
    private static readonly string[] PropProps = { "Wood", "Stone", "Roof", "Plaster" };

    // M35: общие текстуры из Textures/Shared (detail/wear)
    private static Texture2D _detailTerrain, _detailProps, _detailNormal, _wearNoise;
    private static bool _sharedLoaded;
    private static Texture2D _neutralPacked;

    // M35: массивы текстур для шейдера мира (укладываются в лимит 16 сэмплеров D3D11)
    private static Texture2DArray _terrainAlbedoArr, _terrainNormalArr, _terrainPackedArr;
    private static Texture2DArray _propAlbedoArr, _propNormalArr, _propPackedArr;
    private static readonly Color32 WhitePx = new Color32(255, 255, 255, 255);
    // DXT5nm-совместимая плоская нормаль (x=0.5 в A, y=0.5 в G) — UnpackNormal даёт (0,0,1)
    private static readonly Color32 FlatNormalPx = new Color32(255, 128, 255, 128);
    private static readonly Color32 NeutralPackedPx = new Color32(255, 191, 0, 128);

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

    /// <summary>Сколько PBR-масок земли загружено (для [DIAG]).</summary>
    public static int TerrainPackedCount
    {
        get
        {
            int n = 0;
            if (_terrainPacked != null) foreach (var t in _terrainPacked) if (t != null && t != _neutralPacked) n++;
            return n;
        }
    }

    /// <summary>Сколько вариантов _v2 земли загружено (для [DIAG]).</summary>
    public static int TerrainVariantCount
    {
        get
        {
            int n = 0;
            if (_terrainTex2 != null)
                for (int i = 0; i < _terrainTex2.Length; i++)
                    if (_terrainTex2[i] != null && (_terrainTex == null || _terrainTex2[i] != _terrainTex[i])) n++;
            return n;
        }
    }

    /// <summary>Сколько карт нормалей построек загружено (для [DIAG]).</summary>
    public static int PropNormalCount
    {
        get
        {
            int n = 0;
            if (_propNormals != null) foreach (var t in _propNormals) if (t != null) n++;
            return n;
        }
    }

    /// <summary>Сколько PBR-масок построек загружено (для [DIAG]).</summary>
    public static int PropPackedCount
    {
        get
        {
            int n = 0;
            if (_propPacked != null) foreach (var t in _propPacked) if (t != null && t != _neutralPacked) n++;
            return n;
        }
    }

    /// <summary>Сколько вариантов _v2 построек загружено (для [DIAG]).</summary>
    public static int PropVariantCount
    {
        get
        {
            int n = 0;
            if (_propTex2 != null)
                for (int i = 0; i < _propTex2.Length; i++)
                    if (_propTex2[i] != null && (_propTex == null || _propTex2[i] != _propTex[i])) n++;
            return n;
        }
    }

    /// <summary>Сколько общих текстур Shared (detail/wear) загружено (для [DIAG]).</summary>
    public static int SharedTextureCount
    {
        get
        {
            EnsureSharedTextures();
            int n = 0;
            if (_detailTerrain != null) n++;
            if (_detailProps != null) n++;
            if (_detailNormal != null) n++;
            if (_wearNoise != null) n++;
            return n;
        }
    }

    /// <summary>Нейтральная packed-маска (AO=1, roughness=0.75, metallic=0, height=0.5)
    /// — fallback, пока новых *_p.png ещё нет.</summary>
    private static Texture2D NeutralPacked()
    {
        if (_neutralPacked != null) return _neutralPacked;
        _neutralPacked = new Texture2D(2, 2, TextureFormat.RGBA32, false)
        {
            name = "NeutralPackedPBR",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[4];
        var c = new Color32(255, 191, 0, 128);
        for (int i = 0; i < px.Length; i++) px[i] = c;
        _neutralPacked.SetPixels32(px);
        _neutralPacked.Apply();
        return _neutralPacked;
    }

    private static void EnsureSharedTextures()
    {
        if (_sharedLoaded) return;
        _sharedLoaded = true;
        _detailTerrain = Resources.Load<Texture2D>("Textures/Shared/detail_terrain");
        _detailProps = Resources.Load<Texture2D>("Textures/Shared/detail_props");
        _detailNormal = Resources.Load<Texture2D>("Textures/Shared/detail_normal");
        _wearNoise = Resources.Load<Texture2D>("Textures/Shared/wear_noise");
    }

    private static void BindSharedTextures(Material m)
    {
        EnsureSharedTextures();
        if (_detailTerrain != null && m.HasProperty("_DetailTerrain")) m.SetTexture("_DetailTerrain", _detailTerrain);
        if (_detailProps != null && m.HasProperty("_DetailProps")) m.SetTexture("_DetailProps", _detailProps);
        if (_detailNormal != null && m.HasProperty("_DetailNormal")) m.SetTexture("_DetailNormal", _detailNormal);
        if (_wearNoise != null && m.HasProperty("_WearNoise")) m.SetTexture("_WearNoise", _wearNoise);
    }

    /// <summary>Навесить PNG-текстуры земли/построек (базовые, _v2 и packed PBR-маски)
    /// и общие detail/wear-текстуры на мировой материал.</summary>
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

        // M35: вариант 2, нормали/маски построек и packed PBR-маски (fallback — базовая/нейтральная)
        Texture2D neutral = NeutralPacked();
        if (_terrainTex2 == null)
        {
            _terrainTex2 = new Texture2D[TerrainNames.Length];
            for (int i = 0; i < TerrainNames.Length; i++)
            {
                var v = Resources.Load<Texture2D>("Textures/Terrain/" + TerrainNames[i] + "_v2");
                _terrainTex2[i] = v != null ? v : _terrainTex[i];
            }
        }
        if (_terrainNormals2 == null)
        {
            _terrainNormals2 = new Texture2D[TerrainNames.Length];
            for (int i = 0; i < TerrainNames.Length; i++)
            {
                var v = Resources.Load<Texture2D>("Textures/Terrain/" + TerrainNames[i] + "_v2_n");
                _terrainNormals2[i] = v != null ? v : _terrainNormals[i];
            }
        }
        if (_terrainPacked == null)
        {
            _terrainPacked = new Texture2D[TerrainNames.Length];
            for (int i = 0; i < TerrainNames.Length; i++)
            {
                var v = Resources.Load<Texture2D>("Textures/Terrain/" + TerrainNames[i] + "_p");
                _terrainPacked[i] = v != null ? v : neutral;
            }
        }
        if (_terrainPacked2 == null)
        {
            _terrainPacked2 = new Texture2D[TerrainNames.Length];
            for (int i = 0; i < TerrainNames.Length; i++)
            {
                var v = Resources.Load<Texture2D>("Textures/Terrain/" + TerrainNames[i] + "_v2_p");
                _terrainPacked2[i] = v != null ? v : _terrainPacked[i];
            }
        }

        if (_propNormals == null)
        {
            _propNormals = new Texture2D[PropNames.Length];
            for (int i = 0; i < PropNames.Length; i++)
                _propNormals[i] = Resources.Load<Texture2D>("Textures/Props/" + PropNames[i] + "_n");
        }
        if (_propTex2 == null)
        {
            _propTex2 = new Texture2D[PropNames.Length];
            for (int i = 0; i < PropNames.Length; i++)
            {
                var v = Resources.Load<Texture2D>("Textures/Props/" + PropNames[i] + "_v2");
                _propTex2[i] = v != null ? v : _propTex[i];
            }
        }
        if (_propNormals2 == null)
        {
            _propNormals2 = new Texture2D[PropNames.Length];
            for (int i = 0; i < PropNames.Length; i++)
            {
                var v = Resources.Load<Texture2D>("Textures/Props/" + PropNames[i] + "_v2_n");
                _propNormals2[i] = v != null ? v : _propNormals[i];
            }
        }
        if (_propPacked == null)
        {
            _propPacked = new Texture2D[PropNames.Length];
            for (int i = 0; i < PropNames.Length; i++)
            {
                var v = Resources.Load<Texture2D>("Textures/Props/" + PropNames[i] + "_p");
                _propPacked[i] = v != null ? v : neutral;
            }
        }
        if (_propPacked2 == null)
        {
            _propPacked2 = new Texture2D[PropNames.Length];
            for (int i = 0; i < PropNames.Length; i++)
            {
                var v = Resources.Load<Texture2D>("Textures/Props/" + PropNames[i] + "_v2_p");
                _propPacked2[i] = v != null ? v : _propPacked[i];
            }
        }

        // M35: собрать Texture2DArray один раз (базовые срезы + _v2 срезы)
        if (_terrainAlbedoArr == null)
        {
            int sz = MaxTexSize(_terrainTex);
            _terrainAlbedoArr = BuildArray("TerrainAlbedoArray", _terrainTex, _terrainTex2, TerrainNames.Length, sz, WhitePx);
            _terrainNormalArr = BuildArray("TerrainNormalArray", _terrainNormals, _terrainNormals2, TerrainNames.Length, sz, FlatNormalPx);
            _terrainPackedArr = BuildArray("TerrainPackedArray", _terrainPacked, _terrainPacked2, TerrainNames.Length, sz, NeutralPackedPx);
        }
        if (_propAlbedoArr == null)
        {
            int sz = MaxTexSize(_propTex);
            _propAlbedoArr = BuildArray("PropAlbedoArray", _propTex, _propTex2, PropNames.Length, sz, WhitePx);
            _propNormalArr = BuildArray("PropNormalArray", _propNormals, _propNormals2, PropNames.Length, sz, FlatNormalPx);
            _propPackedArr = BuildArray("PropPackedArray", _propPacked, _propPacked2, PropNames.Length, sz, NeutralPackedPx);
        }

        if (_terrainAlbedoArr != null && m.HasProperty("_TerrainAlbedoArr")) m.SetTexture("_TerrainAlbedoArr", _terrainAlbedoArr);
        if (_terrainNormalArr != null && m.HasProperty("_TerrainNormalArr")) m.SetTexture("_TerrainNormalArr", _terrainNormalArr);
        if (_terrainPackedArr != null && m.HasProperty("_TerrainPackedArr")) m.SetTexture("_TerrainPackedArr", _terrainPackedArr);
        if (_propAlbedoArr != null && m.HasProperty("_PropAlbedoArr")) m.SetTexture("_PropAlbedoArr", _propAlbedoArr);
        if (_propNormalArr != null && m.HasProperty("_PropNormalArr")) m.SetTexture("_PropNormalArr", _propNormalArr);
        if (_propPackedArr != null && m.HasProperty("_PropPackedArr")) m.SetTexture("_PropPackedArr", _propPackedArr);

        if (m.HasProperty("_TexScale")) m.SetFloat("_TexScale", 0.08f);
        if (m.HasProperty("_TerrainBump")) m.SetFloat("_TerrainBump", 0.95f);
        if (m.HasProperty("_PropScale")) m.SetFloat("_PropScale", 0.45f);
        if (m.HasProperty("_PropBump")) m.SetFloat("_PropBump", 1.0f);
        if (m.HasProperty("_DetailStrength")) m.SetFloat("_DetailStrength", 0.6f);
        if (m.HasProperty("_MacroStrength")) m.SetFloat("_MacroStrength", 0.4f);
        if (m.HasProperty("_WearStrength")) m.SetFloat("_WearStrength", 0.6f);
        BindSharedTextures(m);
    }

    private static int MaxTexSize(Texture2D[] arr)
    {
        int sz = 0;
        if (arr != null)
            foreach (var t in arr)
                if (t != null) sz = Mathf.Max(sz, Mathf.Max(t.width, t.height));
        return sz > 0 ? sz : 256;
    }

    private static Color32[] SolidPixels(int size, Color32 c)
    {
        var px = new Color32[size * size];
        for (int i = 0; i < px.Length; i++) px[i] = c;
        return px;
    }

    /// <summary>Пиксели текстуры, приведённые к size×size (nearest); при отсутствии
    /// или нечитаемости — сплошной fallback. Нужны метаданные isReadable=1.</summary>
    private static Color32[] ReadPixels(Texture2D tex, int size, Color32 fallback)
    {
        if (tex == null) return SolidPixels(size, fallback);
        if (!tex.isReadable)
        {
            Debug.LogWarning($"[GameShaders] текстура {tex.name} нечитаема (isReadable=0) — используется fallback для массива");
            return SolidPixels(size, fallback);
        }
        Color32[] src;
        try { src = tex.GetPixels32(); }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[GameShaders] GetPixels32({tex.name}) ошибка: {e.Message}");
            return SolidPixels(size, fallback);
        }
        if (tex.width == size && tex.height == size) return src;
        var dst = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            int sy = Mathf.Min(tex.height - 1, y * tex.height / size);
            for (int x = 0; x < size; x++)
            {
                int sx = Mathf.Min(tex.width - 1, x * tex.width / size);
                dst[y * size + x] = src[sy * tex.width + sx];
            }
        }
        return dst;
    }

    private static Texture2DArray BuildArray(string name, Texture2D[] baseTex, Texture2D[] v2Tex,
        int count, int size, Color32 fallback)
    {
        int depth = count * 2;
        var arr = new Texture2DArray(size, size, depth, TextureFormat.RGBA32, true, false)
        {
            name = name,
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear,
            anisoLevel = 4
        };
        for (int i = 0; i < count; i++)
        {
            Texture2D b = baseTex != null && i < baseTex.Length ? baseTex[i] : null;
            Color32[] basePx = ReadPixels(b, size, fallback);
            arr.SetPixels32(basePx, i, 0);
            Texture2D v = v2Tex != null && i < v2Tex.Length ? v2Tex[i] : null;
            Color32[] v2Px = (v != null && v != b) ? ReadPixels(v, size, fallback) : basePx;
            arr.SetPixels32(v2Px, i + count, 0);
        }
        arr.Apply(true, true);
        return arr;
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
        BindCharacterTextures(mat, texName);

        // M35: новые карты нормалей (улучшенный Sobel) чуть мягче по BumpScale
        if (mat.HasProperty("_BumpScale"))
            mat.SetFloat("_BumpScale", detail >= 0.9f ? 0.80f
                                      : detail >= 0.65f ? 0.80f
                                      : detail >= 0.4f ? 0.55f
                                      : detail >= 0.15f ? 1.00f
                                      : 1.15f);

        if (mat.HasProperty("_Spec"))
            mat.SetFloat("_Spec", detail >= 0.9f ? 0.65f : detail >= 0.65f ? 0.08f : 0.03f);
        if (mat.HasProperty("_DetailStrength")) mat.SetFloat("_DetailStrength", 0.5f);
        if (mat.HasProperty("_WearStrength")) mat.SetFloat("_WearStrength", 0.55f);
        BindSharedTextures(mat);
        return mat;
    }

    /// <summary>Материал меха (волки): растровая текстура fur и её карта нормалей.</summary>
    public static Material CreateFurMaterial(Color color)
    {
        var mat = new Material(Character) { color = color };
        BindCharacterTextures(mat, "fur");
        if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.1f);
        if (mat.HasProperty("_Spec")) mat.SetFloat("_Spec", 0.02f);
        if (mat.HasProperty("_DetailStrength")) mat.SetFloat("_DetailStrength", 0.55f);
        if (mat.HasProperty("_WearStrength")) mat.SetFloat("_WearStrength", 0.5f);
        BindSharedTextures(mat);
        return mat;
    }

    /// <summary>M35: базовый комплект персонажа + вариант _v2 + packed PBR-маска.
    /// Отсутствующие новые текстуры безопасно заменяются базовыми/нейтральными.</summary>
    private static void BindCharacterTextures(Material mat, string texName)
    {
        var tex = CharacterTexture(texName);
        if (tex != null) mat.mainTexture = tex;

        var tex2 = CharacterTextureOptional(texName + "_v2");
        if (mat.HasProperty("_MainTex2")) mat.SetTexture("_MainTex2", tex2 != null ? tex2 : tex);

        // Карта нормалей той же поверхности (cloth_n, metal_n, ...)
        var ntex = CharacterTexture(texName + "_n");
        if (ntex != null && mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", ntex);
        var ntex2 = CharacterTextureOptional(texName + "_v2_n");
        if (mat.HasProperty("_BumpMap2")) mat.SetTexture("_BumpMap2", ntex2 != null ? ntex2 : ntex);

        var ptex = CharacterTextureOptional(texName + "_p");
        Texture2D pFallback = ptex != null ? ptex : NeutralPacked();
        if (mat.HasProperty("_MainP")) mat.SetTexture("_MainP", pFallback);
        var ptex2 = CharacterTextureOptional(texName + "_v2_p");
        if (mat.HasProperty("_MainP2")) mat.SetTexture("_MainP2", ptex2 != null ? ptex2 : pFallback);
    }

    private static readonly Dictionary<string, Texture2D> _charTextures = new Dictionary<string, Texture2D>();

    /// <summary>Сколько альбедо-текстур персонажа загружено (для [DIAG]; нормали/маски/варианты не считаются).</summary>
    public static int CharacterTextureCount
    {
        get
        {
            int n = 0;
            foreach (var kv in _charTextures)
            {
                if (kv.Value == null) continue;
                string k = kv.Key;
                if (k.EndsWith("_n") || k.EndsWith("_p") || k.Contains("_v2")) continue;
                n++;
            }
            return n;
        }
    }

    /// <summary>Сколько packed PBR-масок персонажа загружено (для [DIAG]).</summary>
    public static int CharacterPackedCount
    {
        get
        {
            int n = 0;
            foreach (var kv in _charTextures)
                if (kv.Value != null && kv.Key.EndsWith("_p") && !kv.Key.Contains("_v2")) n++;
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

    /// <summary>Необязательная текстура персонажа (_p, _v2): без предупреждений в лог.</summary>
    private static Texture2D CharacterTextureOptional(string name)
    {
        Texture2D tex;
        if (_charTextures.TryGetValue(name, out tex)) return tex;
        tex = Resources.Load<Texture2D>("Textures/Character/" + name);
        _charTextures[name] = tex;
        return tex;
    }

    /// <summary>Материал без освещения (светящиеся цифры уровня).</summary>
    public static Material CreateUnlitMaterial(Color color)
    {
        return new Material(Unlit) { color = color };
    }

    private static Shader _emissive;

    /// <summary>M38: эмиссивный шейдер (день/ночь + HDR-свечение для bloom).</summary>
    public static Shader Emissive
    {
        get
        {
            if (_emissive == null)
            {
                _emissive = Resources.Load<Shader>("Shaders/Emissive");
                if (_emissive == null) _emissive = Unlit;
            }
            return _emissive;
        }
    }

    /// <summary>M38: материал с дневным цветом и ночным HDR-свечением.
    /// flicker — мерцание огня (0..1), alwaysOn — гореть и днём (пламя).</summary>
    public static Material CreateEmissiveMaterial(Color dayColor, Color emissionColor, float flicker = 0f, float alwaysOn = 0f)
    {
        var mat = new Material(Emissive);
        mat.SetColor("_Color", dayColor);
        mat.SetColor("_EmissionColor", emissionColor);
        mat.SetFloat("_Flicker", flicker);
        mat.SetFloat("_AlwaysOn", alwaysOn);
        return mat;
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

    /// <summary>Материал воды (M31/M37: сине-бирюзовая палитра, глубина, пена, отражение неба;
    /// рисуется после мира).</summary>
    public static Material CreateWaterMaterial()
    {
        var mat = new Material(Water);
        mat.SetColor("_Color", new Color(0.10f, 0.42f, 0.58f, 0.74f));
        mat.SetColor("_ShallowColor", new Color(0.22f, 0.66f, 0.76f, 1f));
        mat.SetColor("_SkyColor", new Color(0.64f, 0.76f, 0.88f, 1f));
        mat.SetColor("_FoamColor", new Color(0.92f, 0.96f, 0.98f, 1f));
        mat.SetFloat("_FoamWidth", 0.75f);
        mat.SetFloat("_FoamStrength", 0.95f);
        mat.SetFloat("_DepthFade", 2.4f);
        mat.SetFloat("_Reflectivity", 0.44f);
        mat.renderQueue = 3010;
        return mat;
    }

    private static Shader _grass;

    /// <summary>M37: шейдер травы (ветер в вершинном шейдере) из Resources.</summary>
    public static Shader Grass
    {
        get
        {
            if (_grass == null)
            {
                _grass = Resources.Load<Shader>("Shaders/Grass");
                if (_grass == null) _grass = Diffuse;
            }
            return _grass;
        }
    }

    /// <summary>M37: материал травы с ветром и мягким освещением.</summary>
    public static Material CreateGrassMaterial(Color color)
    {
        var mat = new Material(Grass) { color = color };
        if (mat.HasProperty("_WindStrength")) mat.SetFloat("_WindStrength", 0.16f);
        if (mat.HasProperty("_WindSpeed")) mat.SetFloat("_WindSpeed", 1.8f);
        if (mat.HasProperty("_Translucency")) mat.SetFloat("_Translucency", 0.35f);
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
