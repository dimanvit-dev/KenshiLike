using UnityEngine;

/// <summary>
/// T-277: Проклятые клинки (Kenshi/Bannerlord). Тёмные клинки дают мощные эффекты,
/// но берут плату здоровьем или рассудком; их сила растёт с убийствами, а риск —
/// с каждым ударом. Упрощённо:
/// — CursedBlades.Strike(): удар проклятым клинком (риск 15%: плата здоровьем);
/// — счётчики: Strikes, Kills, Price.
/// </summary>
public static class CursedBlades
{
    private static int _strikes;
    private static int _kills;
    private static int _price;

    /// <summary>Ударов нанесено.</summary>
    public static int Strikes => _strikes;
    /// <summary>Убийств.</summary>
    public static int Kills => _kills;
    /// <summary>Платы.take.</summary>
    public static int Price => _price;

    /// <summary>T-277: удар проклятым клинком. Возвращает true, если убийство (риск платы 15%).</summary>
    public static bool Strike()
    {
        _strikes++;
        // Плата: 15%
        if (Random.value < 0.15f)
        {
            _price++;
            ControlsHint.Notice("🩸 Проклятый клинок берёт плату здоровьем...");
            Debug.Log($"[CursedBlades] плата #{_price}");
        }
        // Убийство: 50%
        if (Random.value < 0.5f)
        {
            _kills++;
            Debug.Log($"[CursedBlades] убийство #{_kills}");
            return true;
        }
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _strikes = 0;
        _kills = 0;
        _price = 0;
    }
}