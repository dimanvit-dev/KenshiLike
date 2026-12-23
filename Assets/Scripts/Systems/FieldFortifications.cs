using UnityEngine;

/// <summary>
/// T-212: Полевые укрепления (Kenshi/Bannerlord). Перед боем или вокруг лагеря ставятся
/// колья, рогатки и ров: они замедляют врага и дают укрытие, но требуют времени и ресурсов.
/// Упрощённо:
/// — FieldFortifications.Build(): построить укрепления (тратит ресурсы);
/// — счётчики: Built.
/// </summary>
public static class FieldFortifications
{
    private static int _built;
    private static int _resourcesUsed;

    /// <summary>Укреплений построено.</summary>
    public static int Built => _built;
    /// <summary>Ресурсов использовано.</summary>
    public static int ResourcesUsed => _resourcesUsed;

    /// <summary>T-212: построить полевые укрепления. Возвращает true, если построено.</summary>
    public static bool Build()
    {
        // Требуется дерево ×2 и металл ×1
        if (Inventory.Get("дерево") < 2) { ControlsHint.Notice("🪵 Укрепления: нужно 2 дерева"); return false; }
        if (Inventory.Get("металл") < 1) { ControlsHint.Notice("🪵 Укрепления: нужен металл"); return false; }

        Inventory.Remove("дерево", 2);
        Inventory.Remove("металл", 1);
        _built++;
        _resourcesUsed += 3;
        ControlsHint.Notice("🪵 Полевые укрепления построены");
        Debug.Log($"[FieldFortifications] укрепление #{_built}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _built = 0;
        _resourcesUsed = 0;
    }
}