using UnityEngine;

/// <summary>
/// Биомы пустоши: выжженная пустыня, скалы, джунгли, болото и заброшенные руины.
/// Зоны задаются низкочастотными шумами Перлина — границы получаются
/// извилистыми и не зависят от чанков, поэтому переходы не рвут мир.
/// Руины — ещё и фиксированный «город-призрак» недалеко от старта: там гарантированно
/// живут роботы, иначе новый биом можно было бы искать очень долго.
/// Все параметры (высота, плотность растительности, палитра) — чистые функции координат.
/// </summary>
public enum Biome { Desert, Rocks, Jungle, Swamp, Ruins, Ash }

public static class BiomeMap
{
    /// <summary>Центр гарантированного «города-призрака» (заброшенные руины у старта).</summary>
    public static readonly Vector2 RuinsAnchor = new Vector2(-150f, 120f);

    /// <summary>Радиус ядра руин: здесь всегда руины, дальше — рваная кайма по шуму.</summary>
    public const float RuinsAnchorRadius = 62f;

    /// <summary>M26: центр гарантированных «Пепельных земель» (к юго-востоку от старта).</summary>
    public static readonly Vector2 AshAnchor = new Vector2(170f, 150f);

    /// <summary>Радиус ядра пепельных земель: здесь всегда пепел, дальше — рваная кайма по шуму.</summary>
    public const float AshAnchorRadius = 64f;

    /// <summary>Биом в точке карты.</summary>
    public static Biome At(float x, float z)
    {
        float jungle = JungleNoise(x, z);
        float rocks = RocksNoise(x, z);
        float swamp = SwampNoise(x, z);
        float ruins = RuinsNoise(x, z);

        // Руины — искусственный биом, приоритет выше природных
        if (Vector2.Distance(new Vector2(x, z), RuinsAnchor) < RuinsAnchorRadius) return Biome.Ruins;
        // Кайма города-призрака: чем ближе к ядру, тем легче шуму «дотянуть» до руин —
        // граница получается рваной, как у природных биомов
        float fringe = 1f - Mathf.Clamp01((Vector2.Distance(new Vector2(x, z), RuinsAnchor) - RuinsAnchorRadius) / 40f);
        if (ruins + fringe * 0.45f > 0.60f) return Biome.Ruins;

        // M26: Пепельные земли — ядро вокруг якоря с рваной каймой + редкие поля по шуму
        float ash = AshNoise(x, z);
        float dAsh = Vector2.Distance(new Vector2(x, z), AshAnchor);
        if (dAsh < AshAnchorRadius) return Biome.Ash;
        float ashFringe = 1f - Mathf.Clamp01((dAsh - AshAnchorRadius) / 40f);
        float ashScore = ash + ashFringe * 0.40f;
        if (ashScore > 0.62f && ashScore >= jungle && ashScore >= rocks && ash >= swamp) return Biome.Ash;
        if (ash > 0.66f && ash >= jungle && ash >= rocks && ash >= swamp) return Biome.Ash;

        // Болото — самый «мокрый» биом: приоритет выше джунглей и скал
        if (swamp > 0.545f && swamp >= jungle && swamp >= rocks) return Biome.Swamp;
        if (jungle > 0.58f && jungle >= rocks) return Biome.Jungle;
        if (rocks > 0.60f) return Biome.Rocks;
        return Biome.Desert;
    }

    private static float RuinsNoise(float x, float z) =>
        Mathf.PerlinNoise(x * 0.0027f + 611f, z * 0.0027f + 47f);

    private static float SwampNoise(float x, float z) =>
        Mathf.PerlinNoise(x * 0.0031f + 451f, z * 0.0031f + 733f);

    private static float JungleNoise(float x, float z) =>
        Mathf.PerlinNoise(x * 0.0032f + 812f, z * 0.0032f + 311f);

    private static float RocksNoise(float x, float z) =>
        Mathf.PerlinNoise(x * 0.0040f + 137f, z * 0.0040f + 907f);

    private static float AshNoise(float x, float z) =>
        Mathf.PerlinNoise(x * 0.0029f + 907f, z * 0.0029f + 271f);

    /// <summary>Смещение высоты: джунгли в низинах (там вода), скалы — приподнятый камень.</summary>
    public static float HeightBias(Biome b)
    {
        switch (b)
        {
            case Biome.Jungle: return -2.6f;
            case Biome.Swamp: return -3.4f;
            case Biome.Rocks: return 1.4f;
            case Biome.Ruins: return 0.35f;   // каменный фундамент города чуть приподнят
            case Biome.Ash: return 0.9f;      // M26: пепельное плато приподнято
            default: return 0f;
        }
    }

    /// <summary>Дополнительная изрезанность рельефа (скалы — рваные, джунгли — пологие).</summary>
    public static float Ruggedness(Biome b)
    {
        switch (b)
        {
            case Biome.Jungle: return 0.18f;
            case Biome.Swamp: return 0.10f;
            case Biome.Rocks: return 0.55f;
            case Biome.Ruins: return 0.28f;   // развалины: бугры щебня, но проходимо
            case Biome.Ash: return 0.40f;     // M26: пепельные гряды и барханы золы
            default: return 0.22f;
        }
    }

    public static string Russian(Biome b)
    {
        switch (b)
        {
            case Biome.Rocks: return "Скалы";
            case Biome.Jungle: return "Джунгли";
            case Biome.Swamp: return "Болото";
            case Biome.Ruins: return "Заброшенные руины";
            case Biome.Ash: return "Пепельные земли";
            default: return "Пустошь";
        }
    }

    // ----- палитры -----

    /// <summary>Цвет земли биома (без учёта высоты/склона).</summary>
    public static Color Ground(Biome b, float macro)
    {
        switch (b)
        {
            case Biome.Rocks:
                {
                    Color dark = new Color(0.30f, 0.29f, 0.28f);
                    Color light = new Color(0.50f, 0.48f, 0.45f);
                    return Color.Lerp(dark, light, macro);
                }
            case Biome.Jungle:
                {
                    Color soil = new Color(0.26f, 0.24f, 0.16f);
                    Color moss = new Color(0.28f, 0.36f, 0.18f);
                    return Color.Lerp(soil, moss, macro);
                }
            case Biome.Swamp:
                {
                    Color mud = new Color(0.20f, 0.20f, 0.13f);
                    Color reed = new Color(0.27f, 0.31f, 0.17f);
                    return Color.Lerp(mud, reed, macro);
                }
            case Biome.Ruins:
                {
                    // выгоревшая земля и каменная пыль мёртвого города
                    Color ash = new Color(0.28f, 0.27f, 0.26f);
                    Color dust = new Color(0.42f, 0.40f, 0.36f);
                    return Color.Lerp(ash, dust, macro);
                }
            case Biome.Ash:
                {
                    // чёрная зола с ржаво-пепельными пятнами
                    Color cinder = new Color(0.17f, 0.16f, 0.16f);
                    Color emberAsh = new Color(0.36f, 0.29f, 0.26f);
                    return Color.Lerp(cinder, emberAsh, macro);
                }
            default:
                {
                    Color dustA = new Color(0.52f, 0.42f, 0.27f);
                    Color dustB = new Color(0.64f, 0.54f, 0.37f);
                    return Color.Lerp(dustA, dustB, macro);
                }
        }
    }

    /// <summary>Цвет скалы биома: гранит в скалах, мокрый камень в джунглях.</summary>
    public static Color Rock(Biome b)
    {
        switch (b)
        {
            case Biome.Rocks: return new Color(0.46f, 0.44f, 0.42f);
            case Biome.Jungle: return new Color(0.34f, 0.36f, 0.28f);
            case Biome.Swamp: return new Color(0.26f, 0.28f, 0.22f);
            case Biome.Ruins: return new Color(0.50f, 0.49f, 0.46f);   // бетон и плиты
            case Biome.Ash: return new Color(0.30f, 0.29f, 0.28f);     // M26: угольный базальт
            default: return new Color(0.47f, 0.43f, 0.39f);
        }
    }

    /// <summary>Крона/листва: в джунглях сочная зелень, в пустоши солома, в скалах — сушняк.</summary>
    public static Color Foliage(Biome b, float t)
    {
        switch (b)
        {
            case Biome.Jungle:
                {
                    Color deep = new Color(0.13f, 0.30f, 0.12f);
                    Color bright = new Color(0.24f, 0.42f, 0.16f);
                    return Color.Lerp(deep, bright, t);
                }
            case Biome.Swamp:
                {
                    Color reed = new Color(0.22f, 0.30f, 0.14f);
                    Color dry = new Color(0.34f, 0.34f, 0.18f);
                    return Color.Lerp(reed, dry, t);
                }
            case Biome.Rocks:
                {
                    Color dry = new Color(0.42f, 0.38f, 0.24f);
                    Color grey = new Color(0.34f, 0.34f, 0.28f);
                    return Color.Lerp(dry, grey, t);
                }
            case Biome.Ruins:
                {
                    // сухие серо-зелёные сорняки, пробившиеся сквозь плиты
                    Color dry = new Color(0.30f, 0.30f, 0.22f);
                    Color grey = new Color(0.42f, 0.40f, 0.30f);
                    return Color.Lerp(dry, grey, t);
                }
            case Biome.Ash:
                {
                    // обугленные деревья: сажа и жжёная умбра
                    Color soot = new Color(0.15f, 0.14f, 0.14f);
                    Color burnt = new Color(0.35f, 0.26f, 0.22f);
                    return Color.Lerp(soot, burnt, t);
                }
            default:
                {
                    Color straw = new Color(0.55f, 0.45f, 0.24f);
                    Color rust = new Color(0.62f, 0.48f, 0.26f);
                    return Color.Lerp(straw, rust, t);
                }
        }
    }

    /// <summary>Плотность растительности: джунгли густые, скалы почти голые.</summary>
    public static float Vegetation(Biome b)
    {
        switch (b)
        {
            case Biome.Jungle: return 1.9f;
            case Biome.Swamp: return 1.5f;
            case Biome.Ruins: return 0.3f;    // жизни почти нет: щебень и плиты
            case Biome.Rocks: return 0.35f;
            case Biome.Ash: return 0.45f;     // M26: редкие обугленные деревья и кусты
            default: return 1f;
        }
    }

    /// <summary>Плотность камней: в скалах много, в джунглях мало.</summary>
    public static float Stone(Biome b)
    {
        switch (b)
        {
            case Biome.Jungle: return 0.35f;
            case Biome.Swamp: return 0.6f;
            case Biome.Ruins: return 2.0f;    // обломки стен и плит
            case Biome.Rocks: return 2.4f;
            case Biome.Ash: return 1.7f;      // M26: много угольных валунов
            default: return 1f;
        }
    }
}
