using UnityEngine;

/// <summary>
/// T-051: Дождь, туман и обзор (Project Zomboid). Погода влияет на видимость, шум, следы
/// и шанс обнаружения; костёр полезен, но заметен. Упрощённо: циклы погоды (ясно/дождь/туман)
/// раз в 3–8 минут; дождь: обнаружение ×0.8, шум ×1.2; туман: обнаружение ×0.6.
/// Множители применяются в Stealth.DetectRange и NoiseSystem.Emit.
/// </summary>
public static class Weather
{
    public enum Kind { Clear, Rain, Fog }

    private static Kind _current = Kind.Clear;
    private static float _nextChangeTime;
    private const float MinInterval = 180f, MaxInterval = 480f; // 3–8 минут

    /// <summary>Текущая погода.</summary>
    public static Kind Current => _current;

    /// <summary>Множитель обнаружения от погоды: ясно 1.0, дождь 0.8, туман 0.6.</summary>
    public static float DetectMultiplier
    {
        get
        {
            switch (_current)
            {
                case Kind.Rain: return 0.8f;
                case Kind.Fog: return 0.6f;
                default: return 1f;
            }
        }
    }

    /// <summary>Множитель шума от погоды: ясно 1.0, дождь 1.2, туман 1.0.</summary>
    public static float NoiseMultiplier
    {
        get
        {
            switch (_current)
            {
                case Kind.Rain: return 1.2f;
                default: return 1f;
            }
        }
    }

    /// <summary>Русское название погоды.</summary>
    public static string RussianName
    {
        get
        {
            switch (_current)
            {
                case Kind.Rain: return "дождь";
                case Kind.Fog: return "туман";
                default: return "ясно";
            }
        }
    }

    /// <summary>Вызывается каждый кадр из WeatherDriver.</summary>
    public static void Tick()
    {
        if (_nextChangeTime < 0f) _nextChangeTime = Time.time + Random.Range(MinInterval, MaxInterval);

        if (Time.time >= _nextChangeTime)
        {
            // Смена погоды: случайно (ясно/дождь/туман)
            Kind[] kinds = { Kind.Clear, Kind.Rain, Kind.Fog };
            _current = kinds[Random.Range(0, kinds.Length)];
            _nextChangeTime = Time.time + Random.Range(MinInterval, MaxInterval);

            Debug.Log($"[Weather] погода изменилась: {RussianName}");
            WorldEventFeed.Report($"Погода: {RussianName}", 0);
        }
    }

    /// <summary>T-051: форсировать погоду (для теста -weathertest).</summary>
    public static void ForceSet(Kind kind)
    {
        _current = kind;
        Debug.Log($"[Weather] погода форсирована: {RussianName}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _current = Kind.Clear;
        _nextChangeTime = -1f;
    }
}

/// <summary>Драйвер погоды.</summary>
public class WeatherDriver : MonoBehaviour
{
    private void Update() => Weather.Tick();
}