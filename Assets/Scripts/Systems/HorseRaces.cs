using UnityEngine;

/// <summary>
/// T-190: Скачки и конные состязания (Red Dead Redemption 2). В городах и на стоянках
/// устраивают скачки с призом; нужна выносливая лошадь и знание маршрута, а победитель
/// получает золото и известность. Упрощённо:
/// — HorseRaces.Enter(): участие в скачках (шанс победы 30%);
/// — счётчики: Entered, Won.
/// </summary>
public static class HorseRaces
{
    private static int _entered;
    private static int _won;
    private static int _goldWon;

    /// <summary>Скачек принято.</summary>
    public static int Entered => _entered;
    /// <summary>Побед одержано.</summary>
    public static int Won => _won;
    /// <summary>Золота выиграно.</summary>
    public static int GoldWon => _goldWon;

    /// <summary>T-190: участие в скачках. Возвращает true, если победа (30%).</summary>
    public static bool Enter()
    {
        _entered++;

        if (Random.value < 0.3f)
        {
            _won++;
            int gold = Random.Range(50, 200);
            Inventory.Add("золото", gold, false);
            _goldWon += gold;
            ControlsHint.Notice($"🏆 Скачка выиграна: +{gold} золота!");
            Debug.Log($"[HorseRaces] победа #{_won}: +{gold}");
            return true;
        }

        Debug.Log($"[HorseRaces] поражение #{_entered}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _entered = 0;
        _won = 0;
        _goldWon = 0;
    }
}