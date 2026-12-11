using UnityEngine;

/// <summary>
/// Статы игрока в духе Kenshi: Сила, Ловкость, Стойкость и Навык меча.
/// Растут от действий, а не от покупки: удар обучает мечу и силе, полученный урон —
/// стойкости. Уровни 1..20 с растущими порогами опыта; производные множители
/// читает SwordCombat, поэтому формулы баланса собраны здесь.
/// </summary>
public static class Stats
{
    public enum Kind { Strength = 0, Dexterity = 1, Toughness = 2, SwordSkill = 3 }

    public const int MaxLevel = 20;

    private static readonly int[] Levels = { 1, 1, 1, 1 };
    private static readonly float[] Xp = new float[4];

    public static int Level(Kind k) => Levels[(int)k];
    public static float XpOf(Kind k) => Xp[(int)k];
    public static float XpToNext(Kind k) => XpNeeded(Levels[(int)k]);
    public static bool IsMaxed(Kind k) => Levels[(int)k] >= MaxLevel;

    /// <summary>Порог следующего уровня: 25 + 20*уровень (1-й уровень — 45 опыта).</summary>
    private static float XpNeeded(int level) => 25f + 20f * level;

    /// <summary>Начислить опыт; при переходе уровня — уведомление в HUD.</summary>
    public static void AddXp(Kind k, float amount)
    {
        int i = (int)k;
        if (amount <= 0f || Levels[i] >= MaxLevel) return;

        Xp[i] += amount;
        while (Levels[i] < MaxLevel && Xp[i] >= XpNeeded(Levels[i]))
        {
            Xp[i] -= XpNeeded(Levels[i]);
            Levels[i]++;
            ControlsHint.Notice($"{Name(k)}: уровень {Levels[i]}");
        }
        if (Levels[i] >= MaxLevel) Xp[i] = 0f; // на максимуме опыт больше не копится
    }

    public static string Name(Kind k)
    {
        switch (k)
        {
            case Kind.Strength: return "Сила";
            case Kind.Dexterity: return "Ловкость";
            case Kind.Toughness: return "Стойкость";
            default: return "Навык меча";
        }
    }

    // ----- Производные значения (их применяет бой) -----

    /// <summary>Сила: +6% урона за уровень.</summary>
    public static float DamageMultiplier => 1f + 0.06f * (Levels[(int)Kind.Strength] - 1);

    /// <summary>Ловкость: −2% задержки за уровень, но не быстрее 60% базовой.</summary>
    public static float CooldownMultiplier => Mathf.Max(0.60f, 1f - 0.02f * (Levels[(int)Kind.Dexterity] - 1));

    /// <summary>Стойкость: −2.5% входящего урона за уровень, но не меньше 50%.</summary>
    public static float DamageTakenMultiplier => Mathf.Max(0.50f, 1f - 0.025f * (Levels[(int)Kind.Toughness] - 1));

    /// <summary>Навык меча: +8% к шансу пробить врага выше уровнем за уровень.</summary>
    public static float BlockPierce => 0.08f * (Levels[(int)Kind.SwordSkill] - 1);

    /// <summary>Шанс критического удара: 3% + 1% за уровень меча, не больше 25%.</summary>
    public static float CritChance => Mathf.Min(0.25f, 0.03f + 0.01f * (Levels[(int)Kind.SwordSkill] - 1));

    // ----- Сохранение / новая игра -----

    public static void ResetForNewGame()
    {
        for (int i = 0; i < Levels.Length; i++) { Levels[i] = 1; Xp[i] = 0f; }
    }

    public static int[] LevelSnapshot() => (int[])Levels.Clone();
    public static float[] XpSnapshot() => (float[])Xp.Clone();

    /// <summary>Восстановление из сохранения: значения зажимаются в допустимый диапазон.</summary>
    public static void Restore(int[] levels, float[] xp)
    {
        for (int i = 0; i < Levels.Length; i++)
        {
            int lvl = 1;
            if (levels != null && i < levels.Length) lvl = levels[i];
            Levels[i] = Mathf.Clamp(lvl, 1, MaxLevel);
            Xp[i] = (xp != null && i < xp.Length) ? Mathf.Max(0f, xp[i]) : 0f;
            if (Levels[i] >= MaxLevel) Xp[i] = 0f;
        }
    }
}
