using UnityEngine;

/// <summary>
/// T-233: Стеклодувное дело (Kenshi/Bannerlord). Песок плавится в стекло для бутылок,
/// окон, линз и фонарей; линзы и стеклянные товары ценятся торговцами и мастерами.
/// Упрощённо:
/// — Glassblowing.Blow(): выдуть стеклянное изделие (тратит песок и топливо);
/// — счётчики: Blown.
/// </summary>
public static class Glassblowing
{
    private static int _blown;
    private static int _sandUsed;
    private static int _fuelUsed;

    /// <summary>Изделий выдуто.</summary>
    public static int Blown => _blown;
    /// <summary>Песка использовано.</summary>
    public static int SandUsed => _sandUsed;
    /// <summary>Топлива использовано.</summary>
    public static int FuelUsed => _fuelUsed;

    /// <summary>T-233: выдуть стеклянное изделие. Возвращает true, если выдуто.</summary>
    public static bool Blow()
    {
        // Требуется песок ×1 и топливо ×1
        if (Inventory.Get("песок") < 1) { ControlsHint.Notice("🔮 Стекло: нужен песок"); return false; }
        if (Inventory.Get("топливо") < 1) { ControlsHint.Notice("🔮 Стекло: нужно топливо"); return false; }

        Inventory.Remove("песок", 1);
        Inventory.Remove("топливо", 1);
        _blown++;
        _sandUsed++;
        _fuelUsed++;
        ControlsHint.Notice("🔮 Стеклянное изделие готово");
        Debug.Log($"[Glassblowing] изделие #{_blown}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _blown = 0;
        _sandUsed = 0;
        _fuelUsed = 0;
    }
}