using UnityEngine;

/// <summary>
/// T-259: Улучшение караванных повозок (Bannerlord). Фургоны и повозки бронируют,
/// расширяют и чинят: растёт вместимость и защита груза, но падает скорость и дорожает
/// ремонт. Упрощённо:
/// — WagonUpgrade.Upgrade(): улучшить повозку (тратит дерево/металл);
/// — счётчики: Upgraded.
/// </summary>
public static class WagonUpgrade
{
    private static int _upgraded;
    private static int _woodUsed;
    private static int _metalUsed;

    /// <summary>Повозок улучшено.</summary>
    public static int Upgraded => _upgraded;
    /// <summary>Дерева использовано.</summary>
    public static int WoodUsed => _woodUsed;
    /// <summary>Металла использовано.</summary>
    public static int MetalUsed => _metalUsed;

    /// <summary>T-259: улучшить повозку. Возвращает true, если улучшено.</summary>
    public static bool Upgrade()
    {
        // Требуется дерево ×2 и металл ×1
        if (Inventory.Get("дерево") < 2) { ControlsHint.Notice("🛻 Повозка: нужно 2 дерева"); return false; }
        if (Inventory.Get("металл") < 1) { ControlsHint.Notice("🛻 Повозка: нужен металл"); return false; }

        Inventory.Remove("дерево", 2);
        Inventory.Remove("металл", 1);
        _upgraded++;
        _woodUsed += 2;
        _metalUsed++;
        ControlsHint.Notice("🛻 Повозка улучшена: вместимость и защита +");
        Debug.Log($"[WagonUpgrade] улучшение #{_upgraded}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _upgraded = 0;
        _woodUsed = 0;
        _metalUsed = 0;
    }
}