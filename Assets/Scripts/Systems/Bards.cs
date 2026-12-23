using UnityEngine;

/// <summary>
/// T-269: Барды и новости в тавернах (Kenshi/Bannerlord). Барды в тавернах поют песни
/// и рассказывают свежие новости; можно заказать песню, подкупить слух или услышать
/// о редких событиях. Упрощённо:
/// — Bards.Listen(): послушать барда (бесплатно);
/// — счётчики: Heard, Rare.
/// </summary>
public static class Bards
{
    private static int _heard;
    private static int _rare;

    /// <summary>Песней услышано.</summary>
    public static int Heard => _heard;
    /// <summary>Редких событий услышано.</summary>
    public static int Rare => _rare;

    /// <summary>T-269: послушать барда. Возвращает true, если редкое событие (20%).</summary>
    public static bool Listen()
    {
        _heard++;
        if (Random.value < 0.2f)
        {
            _rare++;
            ControlsHint.Notice("🎵 Бард поёт о редком событии...");
            Debug.Log($"[Bards] редкое событие #{_rare}");
            return true;
        }
        Debug.Log("[Bards] обычная песня");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _heard = 0;
        _rare = 0;
    }
}