using UnityEngine;

/// <summary>T-311 (HB02): tier опасности зон T1–T5 по биому и удалённости от старта.</summary>
public static class ZoneDanger
{
    public const int MinTier = 1;
    public const int MaxTier = 5;

    public static int TierAt(float x, float z)
    {
        if (BiomeMap.InStarterValley(x, z, 30f)) return 1;
        Biome biome = BiomeMap.At(x, z);
        int biomeTier;
        switch (biome)
        {
            case Biome.Valley: biomeTier = 1; break;
            case Biome.Desert: biomeTier = 2; break;
            case Biome.Salt: biomeTier = 2; break;
            case Biome.Rocks: biomeTier = 3; break;
            case Biome.Jungle: biomeTier = 3; break;
            case Biome.Swamp: biomeTier = 3; break;
            case Biome.Ruins: biomeTier = 4; break;
            case Biome.Ash: biomeTier = 4; break;
            case Biome.Canyon: biomeTier = 4; break;
            default: biomeTier = 2; break;
        }
        float d = Mathf.Sqrt(x * x + z * z);
        int distTier = Mathf.Clamp(1 + Mathf.FloorToInt(d / 480f), 1, 5);   // M43: шаг под крупные биомы (BiomeScale 6)
        return Mathf.Clamp(Mathf.Max(biomeTier, distTier), MinTier, MaxTier);
    }

    public static int TierAt(Vector3 pos) => TierAt(pos.x, pos.z);

    public static string Name(int tier)
    {
        switch (tier)
        {
            case 1: return "T1 · тихая долина";
            case 2: return "T2 · приграничье";
            case 3: return "T3 · опасные земли";
            case 4: return "T4 · гиблые места";
            default: return "T5 · край беззакония";
        }
    }

    public static string ShortName(int tier) => "T" + Mathf.Clamp(tier, MinTier, MaxTier);

    public static Color ColorOf(int tier)
    {
        switch (tier)
        {
            case 1: return new Color(0.45f, 0.85f, 0.45f);
            case 2: return new Color(0.85f, 0.85f, 0.40f);
            case 3: return new Color(0.95f, 0.62f, 0.25f);
            case 4: return new Color(0.95f, 0.35f, 0.25f);
            default: return new Color(0.85f, 0.20f, 0.55f);
        }
    }

    public static float LootMultiplier(int tier) => 1f + 0.25f * (Mathf.Clamp(tier, MinTier, MaxTier) - 1);
    public static float EnemyHealthMul(int tier) => 1f + 0.12f * (Mathf.Clamp(tier, MinTier, MaxTier) - 1);
    public static float EnemyDamageMul(int tier) => 1f + 0.08f * (Mathf.Clamp(tier, MinTier, MaxTier) - 1);
}
