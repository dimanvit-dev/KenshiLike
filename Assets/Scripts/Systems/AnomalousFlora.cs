using UnityEngine;

/// <summary>
/// T-240: Аномальная флора (S.T.A.L.K.E.R./Kenshi). Редкие растения у аномалий служат
/// сырьём для антидотов и стимуляторов; их сбор опасен, а выращивание требует особых
/// условий. Упрощённо:
/// — AnomalousFlora.Harvest(): собрать аномальное растение;
/// — счётчики: Harvested, Grown.
/// </summary>
public static class AnomalousFlora
{
    private static int _harvested;
    private static int _grown;

    /// <summary>Растений собрано.</summary>
    public static int Harvested => _harvested;
    /// <summary>Выращено.</summary>
    public static int Grown => _grown;

    /// <summary>T-240: собрать аномальное растение.</summary>
    public static void Harvest()
    {
        _harvested++;
        ControlsHint.Notice("🌿 Аномальное растение собрано");
        Debug.Log($"[AnomalousFlora] сбор #{_harvested}");
    }

    /// <summary>T-240: вырастить растение.</summary>
    public static void Grow()
    {
        _grown++;
        Debug.Log($"[AnomalousFlora] выращивание #{_grown}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _harvested = 0;
        _grown = 0;
    }
}