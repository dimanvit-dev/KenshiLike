using UnityEngine;

/// <summary>
/// T-195: Износ и ремонт инструментов и факелов (The Long Dark). Факелы, топоры и ножи
/// изнашиваются и ломаются; их можно чинить подручными материалами или заменять, а плохой
/// инструмент работает медленнее. Упрощённо:
/// — ToolWear.Use(): использовать инструмент (износ);
/// — ToolWear.Repair(): починить (тратит ресурсы);
/// — счётчики: Used, Repaired.
/// </summary>
public static class ToolWear
{
    private static int _used;
    private static int _repaired;
    private static int _broken;

    /// <summary>Использований.</summary>
    public static int Used => _used;
    /// <summary>Починено.</summary>
    public static int Repaired => _repaired;
    /// <summary>Сломано.</summary>
    public static int Broken => _broken;

    /// <summary>T-195: использовать инструмент. Возвращает true, если не сломался.</summary>
    public static bool Use()
    {
        _used++;
        // Шанс 10%: поломка
        if (Random.value < 0.1f)
        {
            _broken++;
            ControlsHint.Notice("🔧 Инструмент сломался!");
            Debug.Log($"[ToolWear] поломка #{_broken}");
            return false;
        }
        return true;
    }

    /// <summary>T-195: починить инструмент. Возвращает true, если есть ресурсы.</summary>
    public static bool Repair()
    {
        if (Inventory.Get("дерево") < 1 && Inventory.Get("камень") < 1)
        {
            ControlsHint.Notice("🔧 Ремонт: нужны ресурсы");
            return false;
        }

        if (Inventory.Get("дерево") >= 1) Inventory.Remove("дерево", 1);
        else Inventory.Remove("камень", 1);

        _repaired++;
        ControlsHint.Notice($"🔧 Инструмент починен (всего {_repaired})");
        Debug.Log($"[ToolWear] ремонт #{_repaired}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _used = 0;
        _repaired = 0;
        _broken = 0;
    }
}