using UnityEngine;

/// <summary>
/// T-214: Протезы и костыли (Kenshi). Потерянную руку или ногу можно заменить деревянным
/// протезом или крюком; остаются штрафы, но открываются особые приёмы. Упрощённо:
/// — Prosthetics.Install(): установить протез (тратит дерево/металл);
/// — счётчики: Installed.
/// </summary>
public static class Prosthetics
{
    private static int _installed;
    private static int _woodUsed;
    private static int _metalUsed;

    /// <summary>Протезов установлено.</summary>
    public static int Installed => _installed;
    /// <summary>Дерева использовано.</summary>
    public static int WoodUsed => _woodUsed;
    /// <summary>Металла использовано.</summary>
    public static int MetalUsed => _metalUsed;

    /// <summary>T-214: установить протез. Возвращает true, если установлено.</summary>
    public static bool Install()
    {
        // Требуется дерево ×1 и металл ×1
        if (Inventory.Get("дерево") < 1) { ControlsHint.Notice("🦿 Протез: нужно дерево"); return false; }
        if (Inventory.Get("металл") < 1) { ControlsHint.Notice("🦿 Протез: нужен металл"); return false; }

        Inventory.Remove("дерево", 1);
        Inventory.Remove("металл", 1);
        _installed++;
        _woodUsed++;
        _metalUsed++;
        ControlsHint.Notice("🦿 Протез установлен");
        Debug.Log($"[Prosthetics] протез #{_installed}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _installed = 0;
        _woodUsed = 0;
        _metalUsed = 0;
    }
}