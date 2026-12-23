using UnityEngine;

/// <summary>
/// T-242: Консервирование и маринады (Kenshi/Bannerlord). Овощи и мясо закатываются
/// в банки с солью и специями для долгого хранения; нужны банки, крышки, соль и костёр.
/// Упрощённо:
/// — Canning.Can(): законсервировать продукт (тратит банки/соль);
/// — счётчики: Canned.
/// </summary>
public static class Canning
{
    private static int _canned;
    private static int _jarsUsed;
    private static int _saltUsed;

    /// <summary>Продуктов законсервировано.</summary>
    public static int Canned => _canned;
    /// <summary>Банок использовано.</summary>
    public static int JarsUsed => _jarsUsed;
    /// <summary>Соли использовано.</summary>
    public static int SaltUsed => _saltUsed;

    /// <summary>T-242: законсервировать. Возвращает true, если законтсервировано.</summary>
    public static bool Can()
    {
        // Требуется банка ×1 и соль ×1
        if (Inventory.Get("банка") < 1) { ControlsHint.Notice("🥫 Консервация: нужна банка"); return false; }
        if (Inventory.Get("соль") < 1) { ControlsHint.Notice("🥫 Консервация: нужна соль"); return false; }

        Inventory.Remove("банка", 1);
        Inventory.Remove("соль", 1);
        _canned++;
        _jarsUsed++;
        _saltUsed++;
        ControlsHint.Notice("🥫 Продукт законсервирован");
        Debug.Log($"[Canning] консерва #{_canned}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _canned = 0;
        _jarsUsed = 0;
        _saltUsed = 0;
    }
}