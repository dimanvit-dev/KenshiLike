using UnityEngine;

/// <summary>
/// T-184: Подпольные бои в лагерях (Red Dead Redemption 2). Бандиты устраивают бои на
/// выживание со ставками; участие приносит золото, славу и слухи, но проигрыш грозит
/// травмами и потерей снаряжения. Упрощённо:
/// — UndergroundFights.Bet(): сделать ставку (золото; шанс победы 40%);
/// — счётчики: Bets, Won.
/// </summary>
public static class UndergroundFights
{
    private static int _bets;
    private static int _won;
    private static int _lost;

    /// <summary>Ставок сделано.</summary>
    public static int Bets => _bets;
    /// <summary>Выиграно боёв.</summary>
    public static int Won => _won;
    /// <summary>Проиграно боёв.</summary>
    public static int Lost => _lost;

    /// <summary>T-184: сделать ставку. Возвращает true, если выигран бой (40%).</summary>
    public static bool Bet()
    {
        if (Inventory.Get("золото") < 30) { ControlsHint.Notice("💰 Бои: нужно 30 золота"); return false; }

        Inventory.Remove("золото", 30);
        _bets++;

        if (Random.value < 0.4f)
        {
            _won++;
            int gold = Random.Range(50, 150);
            Inventory.Add("золото", gold, false);
            ControlsHint.Notice($"🏆 Бой выигран: +{gold} золота!");
            Debug.Log($"[UndergroundFights] победа #{_won}: +{gold}");
            return true;
        }

        _lost++;
        ControlsHint.Notice("💀 Бой проигран: потеря золота");
        Debug.Log($"[UndergroundFights] поражение #{_lost}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _bets = 0;
        _won = 0;
        _lost = 0;
    }
}