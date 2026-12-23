using UnityEngine;

/// <summary>
/// T-228: Пивоварня и напитки (Kenshi/Bannerlord). Из зерна и ягод варят пиво и
/// настойки; напитки продаются, повышают мораль спутников и служат валютой в поселениях.
/// Упрощённо:
/// — Brewery.Brew(): сварить напиток (тратит зерно/ягоды);
/// — счётчики: Brewed, Morale.
/// </summary>
public static class Brewery
{
    private static int _brewed;
    private static int _morale;
    private static int _grainUsed;
    private static int _berriesUsed;

    /// <summary>Напитков сварено.</summary>
    public static int Brewed => _brewed;
    /// <summary>Мораль повышена.</summary>
    public static int Morale => _morale;
    /// <summary>Зерна использовано.</summary>
    public static int GrainUsed => _grainUsed;
    /// <summary>Ягод использовано.</summary>
    public static int BerriesUsed => _berriesUsed;

    /// <summary>T-228: сварить напиток. Возвращает true, если сварено.</summary>
    public static bool Brew()
    {
        // Требуется зерно ×1 и ягоды ×1
        if (Inventory.Get("зерно") < 1) { ControlsHint.Notice("🍺 Пивоварня: нужно зерно"); return false; }
        if (Inventory.Get("ягоды") < 1) { ControlsHint.Notice("🍺 Пивоварня: нужны ягоды"); return false; }

        Inventory.Remove("зерно", 1);
        Inventory.Remove("ягоды", 1);
        _brewed++;
        _grainUsed++;
        _berriesUsed++;
        _morale++;
        ControlsHint.Notice("🍺 Напиток сварен");
        Debug.Log($"[Brewery] напиток #{_brewed}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _brewed = 0;
        _morale = 0;
        _grainUsed = 0;
        _berriesUsed = 0;
    }
}