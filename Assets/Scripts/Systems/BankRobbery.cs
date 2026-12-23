using UnityEngine;

/// <summary>
/// T-284: Ограбление банка (Bannerlord). Многоэтапный налёт на банк: разведка, план,
/// охрана, тревога и погоня; добыча велика, но розыск и репутация могут рухнуть.
/// Упрощённо:
/// — BankRobbery.Recon(): разведка;
/// — BankRobbery.Raid(): налёт (шанс успеха 40%; розыск 60%);
/// — счётчики: Reconed, Raided, Wanted.
/// </summary>
public static class BankRobbery
{
    private static int _reconed;
    private static int _raided;
    private static int _wanted;
    private static int _lootTaken;

    /// <summary>Разведок проведено.</summary>
    public static int Reconed => _reconed;
    /// <summary>Налётов совершено.</summary>
    public static int Raided => _raided;
    /// <summary>Уровней розыска.</summary>
    public static int Wanted => _wanted;
    /// <summary>Добычи получено.</summary>
    public static int LootTaken => _lootTaken;

    /// <summary>T-284: разведать банк.</summary>
    public static void Recon()
    {
        _reconed++;
        Debug.Log($"[BankRobbery] разведка #{_reconed}");
    }

    /// <summary>T-284: налёт на банк. Возвращает true, если налёт удался (40%).</summary>
    public static bool Raid()
    {
        if (Random.value < 0.4f)
        {
            _raided++;
            int gold = Random.Range(100, 400);
            Inventory.Add("золото", gold, false);
            _lootTaken += gold;
            ControlsHint.Notice($"💰 Банк ограблен: +{gold} золота!");
            Debug.Log($"[BankRobbery] налёт #{_raided}: +{gold}");
            // Розыск: 60%
            if (Random.value < 0.6f)
            {
                _wanted++;
                ControlsHint.Notice("🚨 Розыск объявлен!");
                Debug.Log($"[BankRobbery] розыск #{_wanted}");
            }
            return true;
        }
        ControlsHint.Notice("❌ Налёт провален");
        Debug.Log("[BankRobbery] налёт провален");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _reconed = 0;
        _raided = 0;
        _wanted = 0;
        _lootTaken = 0;
    }
}