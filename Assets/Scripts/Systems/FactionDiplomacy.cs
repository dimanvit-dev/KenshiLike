using UnityEngine;

/// <summary>
/// T-260: Дипломатия и союзы фракций (Bannerlord). Послы, дары и переговоры позволяют
/// заключать союзы и торговые договоры между фракциями, влиять на войны и получать
/// привилегии. Упрощённо:
/// — FactionDiplomacy.Negotiate(): переговоры (шанс успеха 60%);
/// — счётчики: Negotiated, Alliances.
/// </summary>
public static class FactionDiplomacy
{
    private static int _negotiated;
    private static int _alliances;
    private static int _giftsGiven;

    /// <summary>Переговоров проведено.</summary>
    public static int Negotiated => _negotiated;
    /// <summary>Союзов заключено.</summary>
    public static int Alliances => _alliances;
    /// <summary>Даров сделано.</summary>
    public static int GiftsGiven => _giftsGiven;

    /// <summary>T-260: провести переговоры. Возвращает true, если союз заключён (60%).</summary>
    public static bool Negotiate()
    {
        _negotiated++;
        if (Random.value < 0.6f)
        {
            _alliances++;
            ControlsHint.Notice("🤝 Союз заключён!");
            Debug.Log($"[FactionDiplomacy] союз #{_alliances}");
            return true;
        }

        ControlsHint.Notice("❌ Переговоры провалились");
        Debug.Log("[FactionDiplomacy] переговоры провалены");
        return false;
    }

    /// <summary>T-260: сделать дар.</summary>
    public static void GiveGift()
    {
        _giftsGiven++;
        Debug.Log($"[FactionDiplomacy] дар #{_giftsGiven}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _negotiated = 0;
        _alliances = 0;
        _giftsGiven = 0;
    }
}