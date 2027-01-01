using UnityEngine;

/// <summary>T-324 (HB03): качество предметов — Обычный / Хороший / Отличный / Шедевр.</summary>
public static class ItemQuality
{
    public const int Max = 3;
    public static readonly string[] Names = { "Обычный", "Хороший", "Отличный", "Шедевр" };
    public static readonly Color[] Colors =
    {
        new Color(0.82f, 0.84f, 0.86f),
        new Color(0.45f, 0.85f, 0.45f),
        new Color(0.40f, 0.62f, 0.98f),
        new Color(0.95f, 0.62f, 0.25f)
    };

    public static string Name(int q) => Names[Mathf.Clamp(q, 0, Max)];
    public static Color ColorOf(int q) => Colors[Mathf.Clamp(q, 0, Max)];
    public static float DamageMul(int q) => 1f + 0.06f * Mathf.Clamp(q, 0, Max);
    public static float ArmorMul(int q) => 1f + 0.05f * Mathf.Clamp(q, 0, Max);
    public static float PriceMul(int q) => 1f + 0.35f * Mathf.Clamp(q, 0, Max);
    public static float WearMul(int q) => 1f - 0.08f * Mathf.Clamp(q, 0, Max);

    /// <summary>Детерминированный бросок качества (без UnityEngine.Random — не сдвигает мир).</summary>
    public static int Roll(string id, float bonusChance = 0f)
    {
        int seed = ((id ?? "item").GetHashCode() * 397) ^ 0x5bd1e995;
        var rng = new System.Random(seed);
        double r = rng.NextDouble();
        double b = Mathf.Clamp(bonusChance, 0f, 0.55f);
        if (r < 0.04 + b * 0.25) return Max;
        if (r < 0.14 + b * 0.55) return 2;
        if (r < 0.38 + b) return 1;
        return 0;
    }
}
