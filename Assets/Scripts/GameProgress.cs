/// <summary>
/// Прогресс игрока: уровень начинается с 1 и растёт на +1 за каждого убитого бандита.
/// Бандит выше уровня игрока убить нельзя — урон блокируется в SwordCombat.
/// </summary>
public static class GameProgress
{
    public static int PlayerLevel = 1;
    public static int BanditsKilled;

    /// <summary>Вызывается при смерти бандита: уровень игрока +1.</summary>
    public static void OnBanditKilled()
    {
        PlayerLevel++;
        BanditsKilled++;
    }
}