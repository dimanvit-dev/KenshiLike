using UnityEngine;

/// <summary>
/// T-227: Механизмы, рычаги и люки (Kenshi/Bannerlord). Шестерни, рычаги и тяги
/// открывают двери, опускают мосты и приводят в действие ловушки; механизмы требуют
/// деталей и обслуживания. Упрощённо:
/// — Mechanisms.Activate(): активировать механизм (тратит детали);
/// — счётчики: Activated.
/// </summary>
public static class Mechanisms
{
    private static int _activated;
    private static int _partsUsed;

    /// <summary>Механизмов активировано.</summary>
    public static int Activated => _activated;
    /// <summary>Деталей использовано.</summary>
    public static int PartsUsed => _partsUsed;

    /// <summary>T-227: активировать механизм. Возвращает true, если активирован.</summary>
    public static bool Activate()
    {
        // Требуется металл ×1 (детали)
        if (Inventory.Get("металл") < 1) { ControlsHint.Notice("⚙️ Механизм: нужен металл"); return false; }

        Inventory.Remove("металл", 1);
        _activated++;
        _partsUsed++;
        ControlsHint.Notice("⚙️ Механизм активирован");
        Debug.Log($"[Mechanisms] механизм #{_activated}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _activated = 0;
        _partsUsed = 0;
    }
}