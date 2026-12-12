using UnityEngine;

/// <summary>
/// Биомы пустоши: выжженная пустыня, скалы и джунгли.
/// Зоны задаются двумя низкочастотными шумами Перлина — границы получаются
/// извилистыми и не зависят от чанков, поэтому переходы не рвут мир.
/// Все параметры (высота, плотность растительности, палитра) — чистые функции координат.
/// </summary>
public enum Biome { Desert, Rocks, Jungle }

public static class BiomeMap
{
    /// <summary>Биом в точке карты.</summary>
    public static Biome At(float x, float z)
    {
        float jungle = JungleNoise(x, z);
        float rocks = RocksNoise(x, z);

        if (jungle > 0.58f && jungle >= rocks) return Biome.Jungle;
        if (rocks > 0.60f) return Biome.Rocks;
        return Biome.Desert;
    }

    private static float JungleNoise(float x, float z) =>
        Mathf.PerlinNoise(x * 0.0032f + 812f, z * 0.0032f + 311f);

    private static float RocksNoise(float x, float z) =>
        Mathf.PerlinNoise(x * 0.0040f + 137f, z * 0.0040f + 907f);

    /// <summary>Смещение высоты: джунгли в низинах (там вода), скалы — приподнятый камень.</summary>
    public static float HeightBias(Biome b)
    {
        switch (b)
        {
            case Biome.Jungle: return -2.6f;
            case Biome.Rocks: return 1.4f;
            default: return 0f;
        }
    }

    /// <summary>Дополнительная изрезанность рельефа (скалы — рваные, джунгли — пологие).</summary>
    public static float Ruggedness(Biome b)
    {
        switch (b)
        {
            case Biome.Jungle: return 0.18f;
            case Biome.Rocks: return 0.55f;
            default: return 0.22f;
        }
    }

    public static string Russian(Biome b)
    {
        switch (b)
        {
            case Biome.Rocks: return "Скалы";
            case Biome.Jungle: return "Джунгли";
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
            case Biome.Rocks:
                {
                    Color dry = new Color(0.42f, 0.38f, 0.24f);
                    Color grey = new Color(0.34f, 0.34f, 0.28f);
                    return Color.Lerp(dry, grey, t);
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
            case Biome.Rocks: return 0.35f;
            default: return 1f;
        }
    }

    /// <summary>Плотность камней: в скалах много, в джунглях мало.</summary>
    public static float Stone(Biome b)
    {
        switch (b)
        {
            case Biome.Jungle: return 0.35f;
            case Biome.Rocks: return 2.4f;
            default: return 1f;
        }
    }
}
