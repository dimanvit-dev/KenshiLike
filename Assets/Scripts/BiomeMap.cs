using UnityEngine;

/// <summary>
/// Биомы пустоши: выжженная пустыня, скалы, джунгли, болото и заброшенные руины.
/// Зоны задаются низкочастотными шумами Перлина — границы получаются
/// извилистыми и не зависят от чанков, поэтому переходы не рвут мир.
/// Руины — ещё и фиксированный «город-призрак» недалеко от старта: там гарантированно
/// живут роботы, иначе новый биом можно было бы искать очень долго.
/// Все параметры (высота, плотность растительности, палитра) — чистые функции координат.
/// </summary>
public enum Biome { Desert, Rocks, Jungle, Swamp, Ruins, Ash, Canyon, Salt, Valley }

public static class BiomeMap
{
    /// <summary>M33: остальные биомы в 4 раза крупнее (Долина новичка остаётся компактной обучающей зоной).</summary>
    public const float BiomeScale = 4f;

    /// <summary>Центр гарантированного «города-призрака» (заброшенные руины у старта).</summary>
    public static readonly Vector2 RuinsAnchor = new Vector2(-150f * BiomeScale, 120f * BiomeScale);

    /// <summary>Радиус ядра руин: здесь всегда руины, дальше — рваная кайма по шуму.</summary>
    public const float RuinsAnchorRadius = 62f * BiomeScale;

    /// <summary>M26: центр гарантированных «Пепельных земель» (к юго-востоку от старта).</summary>
    public static readonly Vector2 AshAnchor = new Vector2(170f * BiomeScale, 150f * BiomeScale);

    /// <summary>Радиус ядра пепельных земель: здесь всегда пепел, дальше — рваная кайма по шуму.</summary>
    public const float AshAnchorRadius = 64f * BiomeScale;

    /// <summary>M27: центр гарантированных «Красных каньонов» (юго-запад от старта).</summary>
    public static readonly Vector2 CanyonAnchor = new Vector2(-260f * BiomeScale, -60f * BiomeScale);

    /// <summary>Радиус ядра красных каньонов.</summary>
    public const float CanyonAnchorRadius = 70f * BiomeScale;

    /// <summary>M27: центр гарантированных «Соляных равнин» (восток от старта).</summary>
    public static readonly Vector2 SaltAnchor = new Vector2(250f * BiomeScale, 70f * BiomeScale);

    /// <summary>Радиус ядра соляных равнин.</summary>
    public const float SaltAnchorRadius = 60f * BiomeScale;

    /// <summary>M28: центр «Долины новичка» — стартовый обучающий биом вокруг точки появления (0,0).</summary>
    public static readonly Vector2 ValleyAnchor = new Vector2(0f, 0f);

    /// <summary>Радиус ядра долины: здесь всегда плодородный луг (он же безопасная зона).</summary>
    public const float ValleyCoreRadius = 145f;

    /// <summary>Внешний радиус рваной каймы долины (145–178 м).</summary>
    public const float ValleyOuterRadius = 178f;

    /// <summary>M28: безопасный радиус долины — внутри не появляются враги, лагеря и опасные POI.</summary>
    public const float ValleySafeRadius = 145f;

    /// <summary>M28: точка внутри безопасной зоны Долины новичка (pad — запас за границей)?</summary>
    public static bool InStarterValley(float x, float z, float pad = 0f)
    {
        float r = ValleySafeRadius + pad;
        return x * x + z * z < r * r;
    }

    /// <summary>Биом в точке карты.</summary>
    public static Biome At(float x, float z)
    {
        // M28: Долина новичка — стартовый обучающий биом с рваной каймой.
        // Ядро (до 145 м, безопасная зона) всегда долина, дальше — рваная кайма по шуму до 178 м.
        float dValley = Mathf.Sqrt(x * x + z * z);
        if (dValley < ValleyCoreRadius) return Biome.Valley;
        if (dValley < ValleyOuterRadius)
        {
            float fringeT = 1f - Mathf.Clamp01((dValley - ValleyCoreRadius) / (ValleyOuterRadius - ValleyCoreRadius));
            float valleyNoise = Mathf.PerlinNoise(x * 0.021f + 131f, z * 0.021f + 57f);
            if (valleyNoise + fringeT * 0.65f > 0.80f) return Biome.Valley;
        }

        // M33: остальные биомы в BiomeScale раз крупнее — поля считаются в масштабированных
        // координатах (x,z)/BiomeScale; якоря и радиусы пересчитаны в мировые метры.
        // Domain-warp + две октавы дают извилистые границы, вложенные области и «заливы».
        float sx = x / BiomeScale;
        float sz = z / BiomeScale;
        float wx = (Mathf.PerlinNoise(sx * 0.0017f + 31f, sz * 0.0017f + 71f) - 0.5f) * 190f;
        float wz = (Mathf.PerlinNoise(sx * 0.0017f + 53f, sz * 0.0017f + 97f) - 0.5f) * 190f;
        float qx = sx + wx;
        float qz = sz + wz;

        float jungle = JungleNoise(qx, qz);
        float rocks = RocksNoise(qx, qz);
        float swamp = SwampNoise(qx, qz);
        float ruins = RuinsNoise(qx, qz);

        // Руины — искусственный биом, приоритет выше природных (якоря в масштабированных координатах)
        float dRuins = Dist(sx, sz, -150f, 120f);
        if (dRuins < 62f) return Biome.Ruins;
        // Кайма города-призрака: чем ближе к ядру, тем легче шуму «дотянуть» до руин —
        // граница получается рваной, как у природных биомов
        float fringe = 1f - Mathf.Clamp01((dRuins - 62f) / 40f);
        if (ruins + fringe * 0.45f > 0.56f) return Biome.Ruins;

        // M26/M27: якоря гарантированных биомов — раньше глобальных полей
        float ash = AshNoise(qx, qz);
        float dAsh = Dist(sx, sz, 170f, 150f);
        if (dAsh < 64f) return Biome.Ash;
        float ashFringe = 1f - Mathf.Clamp01((dAsh - 64f) / 40f);
        float ashScore = ash + ashFringe * 0.40f;

        float canyon = CanyonNoise(qx, qz);
        float dCanyon = Dist(sx, sz, -260f, -60f);
        if (dCanyon < 70f) return Biome.Canyon;
        float canyonFringe = 1f - Mathf.Clamp01((dCanyon - 70f) / 40f);
        float canyonScore = canyon + canyonFringe * 0.40f;

        float salt = SaltNoise(qx, qz);
        float dSalt = Dist(sx, sz, 250f, 70f);
        if (dSalt < 60f) return Biome.Salt;
        float saltFringe = 1f - Mathf.Clamp01((dSalt - 60f) / 40f);
        float saltScore = salt + saltFringe * 0.40f;

        // Глобальные поля: побеждает самый сильный шум, и только выше порога
        // (пороги чуть ниже исходных — двухоктавный fbm имеет меньший разброс)
        float best = Mathf.Max(ashScore, Mathf.Max(canyonScore, saltScore));
        if (best > 0.575f)
        {
            if (best >= jungle && best >= rocks && best >= swamp)
            {
                if (best == ashScore) return Biome.Ash;
                if (best == canyonScore) return Biome.Canyon;
                return Biome.Salt;
            }
        }

        // Болото — самый «мокрый» биом: приоритет выше джунглей и скал
        if (swamp > 0.535f && swamp >= jungle && swamp >= rocks) return Biome.Swamp;
        if (jungle > 0.56f && jungle >= rocks) return Biome.Jungle;
        if (rocks > 0.575f) return Biome.Rocks;
        return Biome.Desert;
    }

    private static float Dist(float x, float z, float ax, float az)
    {
        float dx = x - ax, dz = z - az;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // M33: два октавных слоя — границы биомов становятся изрезаннее и сложнее
    private static float Fbm2(float x, float z, float freq, float ox, float oz) =>
        Mathf.PerlinNoise(x * freq + ox, z * freq + oz) * 0.68f
        + Mathf.PerlinNoise(x * freq * 2.13f + ox + 19.7f, z * freq * 2.13f + oz + 7.3f) * 0.32f;

    private static float RuinsNoise(float x, float z) =>
        Fbm2(x, z, 0.0027f, 611f, 47f);

    private static float SwampNoise(float x, float z) =>
        Fbm2(x, z, 0.0031f, 451f, 733f);

    private static float JungleNoise(float x, float z) =>
        Fbm2(x, z, 0.0032f, 812f, 311f);

    private static float RocksNoise(float x, float z) =>
        Fbm2(x, z, 0.0040f, 137f, 907f);

    private static float AshNoise(float x, float z) =>
        Fbm2(x, z, 0.0029f, 907f, 271f);

    private static float CanyonNoise(float x, float z) =>
        Fbm2(x, z, 0.0033f, 331f, 877f);

    private static float SaltNoise(float x, float z) =>
        Fbm2(x, z, 0.0027f, 587f, 129f);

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
            case Biome.Canyon: return 1.8f;   // M27: красные каньоны — высокие месы
            case Biome.Salt: return -1.2f;    // M27: соляные равнины — плоская низина
            case Biome.Valley: return 0f;      // M28: долина сглаживается в WorldGenerator.GetHeight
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
            case Biome.Canyon: return 0.62f;  // M27: рваные красные месы
            case Biome.Salt: return 0.05f;    // M27: соль — почти идеальная плоскость
            case Biome.Valley: return 0.08f;  // M28: долина — пологие волны луга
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
            case Biome.Canyon: return "Красные каньоны";
            case Biome.Salt: return "Соляные равнины";
            case Biome.Valley: return "Долина новичка";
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
            case Biome.Canyon:
                {
                    // красная глина и ржавая охра каньонов
                    Color rust = new Color(0.42f, 0.18f, 0.12f);
                    Color ochre = new Color(0.66f, 0.34f, 0.22f);
                    return Color.Lerp(rust, ochre, macro);
                }
            case Biome.Salt:
                {
                    // белая соляная корка с сероватыми трещинами
                    Color crust = new Color(0.78f, 0.78f, 0.76f);
                    Color white = new Color(0.92f, 0.91f, 0.87f);
                    return Color.Lerp(crust, white, macro);
                }
            case Biome.Valley:
                {
                    // M28: сочный зелёный луг стартовой долины
                    Color grassDark = new Color(0.20f, 0.34f, 0.14f);
                    Color grassLight = new Color(0.42f, 0.56f, 0.24f);
                    return Color.Lerp(grassDark, grassLight, macro);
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
            case Biome.Canyon: return new Color(0.50f, 0.22f, 0.16f);  // M27: красный песчаник
            case Biome.Salt: return new Color(0.80f, 0.79f, 0.76f);    // M27: светлый соляной камень
            case Biome.Valley: return new Color(0.58f, 0.56f, 0.48f);  // M28: тёплый светлый камень долины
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
            case Biome.Canyon:
                {
                    // сухой можжевельник и ржавая листва каньонов
                    Color dry = new Color(0.38f, 0.30f, 0.18f);
                    Color sage = new Color(0.55f, 0.42f, 0.24f);
                    return Color.Lerp(dry, sage, t);
                }
            case Biome.Salt:
                {
                    // бледная солончаковая трава
                    Color pale = new Color(0.72f, 0.68f, 0.52f);
                    Color straw = new Color(0.82f, 0.78f, 0.62f);
                    return Color.Lerp(pale, straw, t);
                }
            case Biome.Valley:
                {
                    // M28: свежая зелень листвы долины
                    Color deep = new Color(0.14f, 0.36f, 0.13f);
                    Color bright = new Color(0.32f, 0.54f, 0.20f);
                    return Color.Lerp(deep, bright, t);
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
            case Biome.Canyon: return 0.25f;  // M27: сухие каньоны почти без зелени
            case Biome.Salt: return 0.18f;    // M27: соль — голая равнина
            case Biome.Valley: return 1.6f;   // M28: долина — цветущий луг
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
            case Biome.Canyon: return 2.2f;   // M27: каньоны — камни и глыбы
            case Biome.Salt: return 0.5f;     // M27: соль — ровно, камней мало
            case Biome.Valley: return 0.35f;  // M28: долина — редкие камни на лугу
            default: return 1f;
        }
    }
}
