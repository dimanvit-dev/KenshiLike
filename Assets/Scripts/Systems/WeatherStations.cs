using UnityEngine;

/// <summary>
/// T-298: Заброшенные метеостанции (Kenshi/Bannerlord). На старых вышках и
/// метеостанциях ищут журналы наблюдений, прогнозы, радиосигналы и припасы;
/// некоторые записи указывают на тайники. Упрощённо:
/// — WeatherStations.Explore(): исследовать станцию;
/// — счётчики: Explored, LogsFound, Supplies.
/// </summary>
public static class WeatherStations
{
    private static int _explored;
    private static int _logsFound;
    private static int _supplies;

    /// <summary>Станций исследовано.</summary>
    public static int Explored => _explored;
    /// <summary>Журналов найдено.</summary>
    public static int LogsFound => _logsFound;
    /// <summary>Припасов найдено.</summary>
    public static int Supplies => _supplies;

    /// <summary>T-298: исследовать метеостанцию. Возвращает true, если найдено что-то (60%).</summary>
    public static bool Explore()
    {
        _explored++;
        if (Random.value < 0.6f)
        {
            _logsFound++;
            Inventory.Add("еда", 2, false);
            _supplies += 2;
            ControlsHint.Notice("📡 Метеостанция: журнал и припасы найдены");
            Debug.Log($"[WeatherStations] находка #{_logsFound}");
            return true;
        }
        Debug.Log("[WeatherStations] пусто");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _explored = 0;
        _logsFound = 0;
        _supplies = 0;
    }
}