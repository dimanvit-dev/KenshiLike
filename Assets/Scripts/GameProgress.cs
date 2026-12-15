/// <summary>
/// Прогресс игрока: уровень начинается с 1 и растёт от убийств.
/// Бандит даёт +1 уровень сразу, волки — по «очереди»: чем выше уровень, тем больше
/// волков нужно на следующий (1–2 ур.: 1 волк, 3–4: 10, 5–6: 25, 7–8: 50, дальше 100).
/// Бандит выше уровня игрока бьётся с шансом, который считает SwordCombat.
/// </summary>
public static class GameProgress
{
    public static int PlayerLevel = 1;
    public static int BanditsKilled;

    /// <summary>Сколько роботов уничтожено всего (переживает сохранение).</summary>
    public static int RobotsKilled;

    /// <summary>Страж руин уже побеждён — босс не возвращается после загрузки.</summary>
    public static bool BossKilled;

    /// <summary>B-33: сколько главарей лагерей 3-го тира убито (для квестов chief).</summary>
    public static int ChieftainsKilled;

    /// <summary>B-34: сколько пленников освобождено (для квестов prisoner).</summary>
    public static int PrisonersFreed;

    /// <summary>Сколько волков уже убито в счёт следующего уровня.</summary>
    public static int WolfProgress;

    /// <summary>B-29: сколько раз игрок зачистил дозорную башню (для квестов poi).</summary>
    public static int WatchtowerCleared;

    /// <summary>B-29: сколько раз игрок воспользовался оазисом (для квестов poi).</summary>
    public static int OasisUsed;

    /// <summary>Вызывается при смерти бандита: уровень игрока +1.</summary>
    public static void OnBanditKilled()
    {
        PlayerLevel++;
        BanditsKilled++;
    }

    /// <summary>Вызывается при уничтожении робота: машина даёт целый уровень.</summary>
    public static void OnRobotKilled()
    {
        PlayerLevel++;
    }

    /// <summary>Вызывается при смерти волка: копим прогресс, при норме — уровень +1.</summary>
    public static void OnWolfKilled()
    {
        WolfProgress++;
        int need = WolvesPerLevel(PlayerLevel);
        while (WolfProgress >= need)
        {
            WolfProgress -= need;
            PlayerLevel++;
            need = WolvesPerLevel(PlayerLevel);
        }
    }

    /// <summary>Сколько волков нужно на +1 уровень при текущем уровне игрока.</summary>
    public static int WolvesPerLevel(int level)
    {
        if (level <= 2) return 1;
        if (level <= 4) return 10;
        if (level <= 6) return 25;
        if (level <= 8) return 50;
        return 100;
    }

    /// <summary>Сколько волков осталось до следующего уровня.</summary>
    public static int WolvesLeft => UnityEngine.Mathf.Max(0, WolvesPerLevel(PlayerLevel) - WolfProgress);
}
