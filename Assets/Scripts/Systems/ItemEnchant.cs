using UnityEngine;

/// <summary>T-325 (HB03): уровни зачарования .1/.2/.3 для оружия и брони.</summary>
public static class ItemEnchant
{
    public const int Max = 3;
    public static int Clamp(int lvl) => Mathf.Clamp(lvl, 0, Max);
    public static string Suffix(int lvl) => lvl <= 0 ? "" : "." + Clamp(lvl);
    public static float DamageMul(int lvl) => 1f + 0.08f * Clamp(lvl);
    public static float ArmorMul(int lvl) => 1f + 0.05f * Clamp(lvl);
    public static float PriceMul(int lvl) => 1f + 0.5f * Clamp(lvl);

    /// <summary>Зачарование из качества и хэша предмета (редко).</summary>
    public static int Roll(string id, int quality)
    {
        if (quality <= 0) return 0;
        int seed = ((id ?? "item").GetHashCode() * 491) ^ (quality * 0x45d9f3b);
        var rng = new System.Random(seed);
        int max = Mathf.Min(Max, quality);
        return rng.Next(0, max + 1);
    }
}
