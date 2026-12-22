using UnityEngine;

/// <summary>
/// T-174: Городские трущобы и банды (Gothic / Elex). В бедных кварталах правят банды:
/// они торгуют краденым, нанимают бойцов и конфликтуют со стражей; можно дружить,
/// крышевать или сдавать их. Упрощённо:
/// — Gangs.Relate(action): отношение к банде (дружба/крышевание/сдача);
/// — счётчики: Friends, Racketeered, Betrayed.
/// </summary>
public static class Gangs
{
    public enum GangAction { Friend, Racketeer, Betray }

    private static int _friends;
    private static int _racketeered;
    private static int _betrayed;

    /// <summary>Дружбы с бандами.</summary>
    public static int Friends => _friends;
    /// <summary>Крышевания.</summary>
    public static int Racketeered => _racketeered;
    /// <summary>Сдано банд.</summary>
    public static int Betrayed => _betrayed;

    /// <summary>T-174: отношение к банде. Возвращает true, если действие состоялось.</summary>
    public static bool Relate(GangAction action)
    {
        switch (action)
        {
            case GangAction.Friend:
                _friends++;
                ControlsHint.Notice("🤝 Дружба с бандой: скидки и помощь");
                break;
            case GangAction.Racketeer:
                _racketeered++;
                ControlsHint.Notice("💰 Крышевание: доход с банды");
                break;
            case GangAction.Betray:
                _betrayed++;
                ControlsHint.Notice("🚨 Сдача банды страже: награда");
                break;
        }

        Debug.Log($"[Gangs] отношение: {action}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _friends = 0;
        _racketeered = 0;
        _betrayed = 0;
    }
}