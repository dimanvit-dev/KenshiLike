using UnityEngine;

/// <summary>
/// T-235: Кислотный дождь и радиационный туман (Kenshi/S.T.A.L.K.E.R.). Погодные
/// аномалии разъедают броню и здоровье; нужны укрытия, фильтры и защитные плащи,
/// а видимость и поиск сильно падают. Упрощённо:
/// — AcidRain.Start(): запустить кислотный дождь/туман;
/// — счётчики: Events, Sheltered.
/// </summary>
public static class AcidRain
{
    private static int _events;
    private static int _sheltered;

    /// <summary>Погодных аномалий.</summary>
    public static int Events => _events;
    /// <summary>Укрытий использовано.</summary>
    public static int Sheltered => _sheltered;

    /// <summary>T-235: запустить погодную аномалию.</summary>
    public static void Start()
    {
        _events++;
        ControlsHint.Notice("☢️ Кислотный дождь: броня разъедается, ищите укрытие!");
        Debug.Log($"[AcidRain] событие #{_events}");
    }

    /// <summary>T-235: укрывание от аномалии.</summary>
    public static void NoteShelter()
    {
        _sheltered++;
        Debug.Log($"[AcidRain] укрытие #{_sheltered}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _events = 0;
        _sheltered = 0;
    }
}