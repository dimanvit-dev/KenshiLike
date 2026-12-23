using UnityEngine;

/// <summary>
/// T-201: Командные турниры (Mount & Blade). На арене проводятся бои отрядами:
/// герой со спутниками или наёмниками против команды соперников, ставки, травмы и слава.
/// Упрощённо:
/// — TeamTournaments.Enter(bet): участие в турнире (тратит золото, шанс победы 40%);
/// — победа: награда (золото + слава), поражение: потеря ставки;
/// — счётчики: Entered, Won.
/// </summary>
public static class TeamTournaments
{
    private static int _entered;
    private static int _won;
    private static int _lost;
    private static int _goldBet;
    private static int _goldWon;

    /// <summary>Турниров принято.</summary>
    public static int Entered => _entered;
    /// <summary>Побед одержано.</summary>
    public static int Won => _won;
    /// <summary>Поражений.</summary>
    public static int Lost => _lost;
    /// <summary>Ставок сделано.</summary>
    public static int GoldBet => _goldBet;
    /// <summary>Золота выиграно.</summary>
    public static int GoldWon => _goldWon;

    /// <summary>T-201: участие в турнире. Возвращает true, если победа (40%).</summary>
    public static bool Enter(int bet)
    {
        if (Inventory.Get("золото") < bet) { ControlsHint.Notice("🏆 Турниры: недостаточно золота"); return false; }

        Inventory.Remove("золото", bet);
        _entered++;
        _goldBet += bet;

        if (Random.value < 0.4f)
        {
            _won++;
            int win = bet * 2 + Random.Range(10, 50);
            Inventory.Add("золото", win, false);
            _goldWon += win;
            ControlsHint.Notice($"🏆 Турнир выигран: +{win} золота!");
            Debug.Log($"[TeamTournaments] победа #{_won}: +{win}");
            return true;
        }

        _lost++;
        ControlsHint.Notice("💀 Турнир проигран");
        Debug.Log($"[TeamTournaments] поражение #{_lost}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _entered = 0;
        _won = 0;
        _lost = 0;
        _goldBet = 0;
        _goldWon = 0;
    }
}