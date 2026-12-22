using UnityEngine;

/// <summary>
/// Прогресс игрока (M30): классический подъём уровня через набор очков опыта.
///  - убийства дают очки опыта: волк 20 (вожак 30), бандит 40 + 10 × уровень
///    (главарь/босс ×1.5), робот 50 + 12 × уровень (Страж руин ×2);
///  - опыт копится в Xp; при достижении XpToNextLevel(level) = 50 + 30 × (level − 1)
///    уровень растёт (+1 за каждые полные очки), остаток переносится на следующий;
///  - при подъёме уровня герой лечится на +15 HP за уровень (SwordCombat.NotifyLevelUp);
///  - HUD показывает «Уровень N (опыт X/Y)» и полоску опыта; Xp сохраняется в save.json.
/// Бандит выше уровня игрока бьётся с шансом, который считает SwordCombat.
/// </summary>
public static class GameProgress
{
    public static int PlayerLevel = 1;

    /// <summary>M30: текущие очки опыта в пределах уровня (0 .. XpForNext−1).</summary>
    public static int Xp;

    public static int BanditsKilled;

    /// <summary>Сколько роботов уничтожено всего (переживает сохранение).</summary>
    public static int RobotsKilled;

    /// <summary>Страж руин уже побеждён — босс не возвращается после загрузки.</summary>
    public static bool BossKilled;

    /// <summary>B-33: сколько главарей лагерей 3-го тира убито (для квестов chief).</summary>
    public static int ChieftainsKilled;

    /// <summary>B-34: сколько пленников освобождено (для квестов prisoner).</summary>
    public static int PrisonersFreed;

    /// <summary>B-29: сколько раз игрок зачистил дозорную башню (для квестов poi).</summary>
    public static int WatchtowerCleared;

    /// <summary>B-29: сколько раз игрок воспользовался оазисом (для квестов poi).</summary>
    public static int OasisUsed;

    /// <summary>M30: сколько очков опыта нужно для перехода с уровня level на следующий.</summary>
    public static int XpToNextLevel(int level) => 50 + 30 * Mathf.Max(0, level - 1);

    /// <summary>M30: сколько опыта нужно набрать на текущем уровне.</summary>
    public static int XpForNext => XpToNextLevel(PlayerLevel);

    /// <summary>M30: прогресс текущего уровня 0..1 (для полоски опыта в HUD).</summary>
    public static float XpProgress => Mathf.Clamp01(Xp / (float)Mathf.Max(1, XpForNext));

    /// <summary>M30: сколько очков опыта осталось до следующего уровня.</summary>
    public static int XpLeft => Mathf.Max(0, XpForNext - Xp);

    /// <summary>
    /// M30: начислить очки опыта и поднять уровень, если накопилось достаточно.
    /// Возвращает число полученных уровней (0, если уровень не вырос).
    /// </summary>
    public static int AddXp(int amount)
    {
        if (amount <= 0) return 0;

        Xp += Mathf.RoundToInt(amount * FactionMembership.XpMul); // T-059: стража +10% опыта
        int levels = 0;
        while (Xp >= XpToNextLevel(PlayerLevel))
        {
            Xp -= XpToNextLevel(PlayerLevel);
            PlayerLevel++;
            levels++;
        }

        if (levels > 0)
        {
            var player = GameObject.Find("Player");
            var combat = player != null ? player.GetComponent<SwordCombat>() : null;
            if (combat != null)
                combat.NotifyLevelUp(levels);
            else
                Debug.Log($"[Level] игрок {PlayerLevel} ур. (+{levels})");
        }

        Debug.Log($"[Xp] +{amount} опыта: {Xp}/{XpForNext}, уровень {PlayerLevel}" + (levels > 0 ? $" (+{levels})" : ""));
        return levels;
    }

    /// <summary>Опыт за убийство бандита: 40 + 10 × уровень, главарь/босс ×1.5.</summary>
    public static int BanditXp(int level, bool elite = false)
    {
        float xp = 40f + 10f * Mathf.Max(1, level);
        if (elite) xp *= 1.5f;
        return Mathf.RoundToInt(xp);
    }

    /// <summary>Опыт за убийство робота: 50 + 12 × уровень, Страж руин ×2.</summary>
    public static int RobotXp(int level, bool boss = false)
    {
        float xp = 50f + 12f * Mathf.Max(1, level);
        if (boss) xp *= 2f;
        return Mathf.RoundToInt(xp);
    }

    /// <summary>Опыт за волка: 20, вожак стаи — 30.</summary>
    public static int WolfXp(bool leader = false) => leader ? 30 : 20;

    /// <summary>Совместимость: бандит 1-го уровня.</summary>
    public static void OnBanditKilled() => OnBanditKilled(1, false);

    /// <summary>Вызывается при смерти враждебного бандита от игрока: счётчик + опыт.</summary>
    public static void OnBanditKilled(int level, bool elite = false)
    {
        BanditsKilled++;
        AddXp(BanditXp(level, elite));
    }

    /// <summary>Совместимость: робот 1-го уровня.</summary>
    public static void OnRobotKilled() => OnRobotKilled(1, false);

    /// <summary>Вызывается при уничтожении робота игроком: опыт по уровню (босс ×2).</summary>
    public static void OnRobotKilled(int level, bool boss = false)
    {
        AddXp(RobotXp(level, boss));
    }

    /// <summary>Совместимость: обычный волк.</summary>
    public static void OnWolfKilled() => OnWolfKilled(false);

    /// <summary>Вызывается при смерти волка: 20 опыта, вожак стаи — 30.</summary>
    public static void OnWolfKilled(bool leader)
    {
        AddXp(WolfXp(leader));
    }

    /// <summary>M30: сброс прогресса (новая игра; вызывается из GameBootstrap).</summary>
    public static void ResetForNewGame()
    {
        PlayerLevel = 1;
        Xp = 0;
        BanditsKilled = 0;
        RobotsKilled = 0;
        BossKilled = false;
        ChieftainsKilled = 0;
        PrisonersFreed = 0;
        WatchtowerCleared = 0;
        OasisUsed = 0;
    }
}
