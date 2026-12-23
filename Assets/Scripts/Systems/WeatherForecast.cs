using UnityEngine;

/// <summary>
/// T-199: Прогноз погоды по облакам и ветру (The Long Dark). Наблюдая за небом и ветром,
/// можно предсказать буран или похолодание; прогноз помогает планировать переходы и вовремя
/// искать укрытие. Упрощённо:
/// — WeatherForecast.Predict(): прогноз (шанс точности 70%);
/// — счётчики: Predicted, Accurate.
/// </summary>
public static class WeatherForecast
{
    private static int _predicted;
    private static int _accurate;
    private static int _wrong;

    /// <summary>Прогнозов сделано.</summary>
    public static int Predicted => _predicted;
    /// <summary>Точных.</summary>
    public static int Accurate => _accurate;
    /// <summary>Ошибочных.</summary>
    public static int Wrong => _wrong;

    /// <summary>T-199: предсказать погоду. Возвращает true, если точен (70%).</summary>
    public static bool Predict()
    {
        _predicted++;

        if (Random.value < 0.7f)
        {
            _accurate++;
            Debug.Log($"[WeatherForecast] точный прогноз #{_accurate}");
            return true;
        }

        _wrong++;
        Debug.Log($"[WeatherForecast] ошибочный прогноз #{_wrong}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _predicted = 0;
        _accurate = 0;
        _wrong = 0;
    }
}