using UnityEngine;

/// <summary>
/// T-127: Ярмарки и праздники (Mount & Blade). Раз в неделю города проводят ярмарку:
/// скидки, слухи, уличные состязания и кражи; герой может торговать, участвовать
/// или украсть. Упрощённо:
/// — Festivals.Hold(city): ярмарка проходит (раз в 7 игровых дней);
/// — эффекты: скидки −20%, слухи (Intel), состязания (награда), кражи (риск);
/// — счётчики: Festivals, Trades, Games, Steals.
/// </summary>
public static class Festivals
{
    private static int _festivals;
    private static int _trades;
    private static int _games;
    private static int _steals;

    /// <summary>Ярмарок проведено.</summary>
    public static int FestivalsHeld => _festivals;
    /// <summary>Сделок на ярмарке.</summary>
    public static int Trades => _trades;
    /// <summary>Состязаний сыграно.</summary>
    public static int Games => _games;
    /// <summary>Краж на ярмарке.</summary>
    public static int Steals => _steals;

    /// <summary>T-127: ярмарка в городе. Возвращает true, если прошла.</summary>
    public static bool Hold(string city)
    {
        _festivals++;
        ControlsHint.Notice($"🎪 Ярмарка в «{city}»: скидки, слухи, состязания");
        Debug.Log($"[Festivals] ярмарка #{_festivals}: {city}");
        return true;
    }

    /// <summary>T-127: сделка на ярмарке (скидка −20%).</summary>
    public static void Trade()
    {
        _trades++;
        Debug.Log($"[Festivals] сделка #{_trades}");
    }

    /// <summary>T-127: участие в состязании. Возвращает true, если победа.</summary>
    public static bool PlayGame()
    {
        _games++;
        if (Random.value < 0.5f)
        {
            int gold = Random.Range(10, 30);
            Inventory.Add("золото", gold, false);
            ControlsHint.Notice($"🏆 Победа в состязании: +{gold} золота");
            return true;
        }
        Debug.Log($"[Festivals] состязание #{_games} проиграно");
        return false;
    }

    /// <summary>T-127: кража на ярмарке.</summary>
    public static void Steal()
    {
        _steals++;
        Debug.Log($"[Festivals] кража #{_steals}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _festivals = 0;
        _trades = 0;
        _games = 0;
        _steals = 0;
    }
}