using UnityEngine;

/// <summary>
/// T-151: Генератор и электричество (The Long Dark). Найденный генератор с топливом
/// запитывает убежище или мастерскую: свет, станок и подзарядка. Упрощённо:
/// — Generator.Activate(): генератор запущен (тратит топливо);
/// — эффект: свет (+освещённость), станок (крафт быстрее), подзарядка (энергия);
/// — счётчики: Activated, FuelUsed, HoursRun.
/// </summary>
public static class Generator
{
    private static bool _active;
    private static int _activations;
    private static int _fuelUsed;
    private static float _hoursRun;

    /// <summary>Генератор активен?</summary>
    public static bool IsActive => _active;
    /// <summary>Запусков.</summary>
    public static int Activations => _activations;
    /// <summary>Топлива использовано.</summary>
    public static int FuelUsed => _fuelUsed;
    /// <summary>Часов работы.</summary>
    public static float HoursRun => _hoursRun;

    /// <summary>T-151: активировать генератор. Возвращает true, если запущен.</summary>
    public static bool Activate()
    {
        // Требуется топливо ×1
        if (Inventory.Get("топливо") < 1) { ControlsHint.Notice("⛽ Генератор: нужно топливо"); return false; }

        Inventory.Remove("топливо", 1);
        _active = true;
        _activations++;
        _fuelUsed++;
        _hoursRun += 1f;

        ControlsHint.Notice("⚡ Генератор запущен: свет, станок, подзарядка");
        Debug.Log($"[Generator] запуск #{_activations}: часов работы {_hoursRun:0}");
        return true;
    }

    /// <summary>T-151: выключить генератор.</summary>
    public static void Deactivate()
    {
        _active = false;
        Debug.Log("[Generator] выключен");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _active = false;
        _activations = 0;
        _fuelUsed = 0;
        _hoursRun = 0f;
    }
}