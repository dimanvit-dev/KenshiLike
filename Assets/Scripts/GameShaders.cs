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
        return new Material(Diffuse) { color = color };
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

    /// <summary>Материал воды.</summary>
    public static Material CreateWaterMaterial()
    {
        return new Material(Water);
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
}